using System.Text.Json;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.ShiftManagement;

namespace Cinema.WinForms.Forms;

public partial class MainForm
{
    private CancellationTokenSource? shiftRequest;
    private int? shownClosedOnBehalf;
    private readonly Panel shiftNotice = new()
    {
        Dock = DockStyle.Top, Height = 52, Padding = new Padding(20, 8, 20, 8), BackColor = Color.FromArgb(254, 243, 199), Visible = false
    };
    private bool? shiftOpen;
    private int shiftOpenVersion;
    private string? lastTerminal;
    private bool leaveConfirmed;
    private bool confirmingLeave;

    private void WireShiftEvents()
    {
        shiftManagementView.OpenShiftRequested += async terminal => await OpenShiftAsync(terminal);
        shiftManagementView.HandoverRequested += async id => await ShowShiftHandoverAsync(id);
        shiftManagementView.OpeningCashEditRequested += async shift => await EditOpeningCashAsync(shift);
        shiftManagementView.ReloadRequested += async () => await ShowShiftOverviewAsync();
        shiftHandoverView.BackRequested += async (_, _) => await ShowShiftOverviewAsync();
        shiftHandoverView.HandoverSubmitted += async (id, input) => await SubmitShiftHandoverAsync(id, input);

        var openShift = UiTheme.PrimaryButton("Mở ca");
        openShift.Dock = DockStyle.Right;
        openShift.Width = 110;
        openShift.Click += async (_, _) => await OpenShiftAsync(lastTerminal);
        shiftNotice.Controls.Add(new Label
        {
            Text = "Bạn chưa mở ca nên chưa bán vé được.", Dock = DockStyle.Fill, Font = UiTheme.H3,
            ForeColor = Color.FromArgb(146, 64, 14), TextAlign = ContentAlignment.MiddleLeft
        });
        shiftNotice.Controls.Add(openShift);
        pnlWorkspace.Controls.Add(shiftNotice);
        foreach (Control view in new Control[]
            { showtimeSelectionView, seatSelectionView, concessionSelectionView, paymentView, saleCompletionView })
            view.VisibleChanged += (_, _) => UpdateShiftNotice();
    }

    private void SetShiftOpen(bool open)
    {
        shiftOpen = open;
        shiftOpenVersion++;
        UpdateShiftNotice();
    }

    private void UpdateShiftNotice()
    {
        if (!IsDisposed && !Disposing)
            shiftNotice.Visible = shiftOpen == false && activeTicketSalesView.Visible;
    }

    /// <summary>Hỏi máy chủ nhân viên có ca đang mở không. Không hỏi được thì giữ kết quả lần trước.</summary>
    private async Task CheckOpenShiftAsync()
    {
        if (posApi is null)
            return;
        int version = shiftOpenVersion;
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        try
        {
            var overview = await posApi.GetShiftOverviewAsync(timeout.Token);
            if (IsDisposed || version != shiftOpenVersion)
                return;
            lastTerminal = overview.History.FirstOrDefault()?.Terminal ?? lastTerminal;
            SetShiftOpen(overview.Current is not null);
        }
        catch (Exception ex) when (ex is PosPaymentApiException or HttpRequestException or JsonException or OperationCanceledException)
        {
        }
    }

    /// <summary>Phiên đã hết và nhân viên chọn Đăng xuất: không bàn giao được nữa nên không hỏi.</summary>
    internal void LeaveWithoutShiftQuestion() => leaveConfirmed = true;

    /// <summary>Trước khi đăng xuất hoặc tắt app: ca còn mở thì hỏi bàn giao hay vẫn thoát.</summary>
    private async Task<bool> ConfirmLeaveAsync()
    {
        if (confirmingLeave)
            return false;
        confirmingLeave = true;
        try
        {
            // Chạy ngầm để phiên đã hết thì không bật ô đăng nhập lại đúng lúc nhân viên muốn thoát.
            await SessionHandler.InBackgroundAsync(CheckOpenShiftAsync);
            if (IsDisposed)
                return false;
            if (shiftOpen != true)
                return true;

            var handover = new TaskDialogButton("Bàn giao ca");
            var leave = new TaskDialogButton("Vẫn thoát");
            var choice = TaskDialog.ShowDialog(this, new TaskDialogPage
            {
                Caption = "Ca còn đang mở",
                Heading = "Bạn chưa bàn giao ca",
                Text = "Nếu đã hết giờ làm, hãy đếm tiền và bàn giao ca trước khi thoát.\n" +
                    "Nếu chỉ nghỉ giữa ca, bạn có thể thoát và đăng nhập lại sau.",
                Icon = TaskDialogIcon.Warning,
                AllowCancel = true,
                Buttons = { handover, leave },
                DefaultButton = handover
            });
            if (choice == leave)
                return true;
            if (choice == handover)
            {
                while (holdBusy)
                    await Task.Delay(100);
                await ShowShiftOverviewAsync();
                if (shiftManagementView is { Visible: true, CurrentShiftId: int id })
                    await ShowShiftHandoverAsync(id);
            }
            return false;
        }
        finally
        {
            confirmingLeave = false;
        }
    }

    private async Task EditOpeningCashAsync(PosShiftDetail shift)
    {
        if (shiftRequest is not null)
            return;
        using var dialog = new EditOpeningCashDialog(shift.OpeningCash);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Amount == shift.OpeningCash)
            return;
        await RunShiftAsync(async (api, ct) =>
        {
            try
            {
                await api.UpdateOpeningCashAsync(shift.Shift.Id, dialog.Amount, ct);
            }
            catch (PosPaymentApiException ex) when (ex.Code is "opening_cash_locked" or "shift_not_editable")
            {
                MessageBox.Show(this, ex.Message, "Sửa quỹ đầu ca", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            await LoadShiftOverviewAsync(api, ct);
        });
    }

    private async void NavShifts_Click(object? sender, EventArgs e) => await ShowShiftOverviewAsync();

    private void DisplayShiftOverview()
    {
        activeTicketSalesView.Hide();
        HideCheckInViews();
        HideOrderViews();
        HideMemberViews();
        shiftHandoverView.Hide();
        shiftManagementView.Show();
        lblOperator.Text = operatorDisplayName ?? PreviewOperator;
        SelectNavigationItem(navShifts);
    }

    private async Task ShowShiftOverviewAsync()
    {
        if (shiftRequest is not null)
            return;
        DisplayShiftOverview();
        string employee = operatorDisplayName ?? "";
        if (posApi is null)
        {
            shiftManagementView.ShowOverview(null, employee, "Đăng nhập để quản lý ca");
            return;
        }

        shiftManagementView.ShowOverview(null, employee, "Đang tải ca…", loading: true);
        await RunShiftAsync(LoadShiftOverviewAsync,
            message => shiftManagementView.ShowOverview(null, employee, message));
    }

    private async Task LoadShiftOverviewAsync(InternalPosApiClient api, CancellationToken ct)
    {
        var overview = await api.GetShiftOverviewAsync(ct);
        ct.ThrowIfCancellationRequested();
        shiftManagementView.ShowOverview(overview, operatorDisplayName ?? "");
        lastTerminal = overview.History.FirstOrDefault()?.Terminal ?? lastTerminal;
        SetShiftOpen(overview.Current is not null);

        // Báo một lần cho tới khi nhân viên mở ca mới: ca trước đã được đóng hộ.
        if (overview.Current is null && overview.History.MaxBy(shift => shift.ClosedAt) is { ClosedOnBehalfBy: not null } last &&
            shownClosedOnBehalf != last.Id)
        {
            shownClosedOnBehalf = last.Id;
            ShowClosedOnBehalf(await api.GetShiftHandoverAsync(last.Id, ct));
        }
    }

    private void ShowClosedOnBehalf(PosShiftDetail detail)
    {
        if (IsDisposed)
            return;
        decimal difference = detail.Shift.Difference ?? 0;
        MessageBox.Show(this, $"{detail.Shift.ClosedOnBehalfBy} đã đóng hộ ca {detail.Shift.Label} · {detail.Shift.Terminal} của bạn" +
            $" lúc {detail.ReviewedAt?.ToOffset(CinemaLocalTime.Offset):HH:mm dd/MM/yyyy}.\n\n" +
            $"Tiền phải có: {AuditoriumSeat.FormatPrice(detail.ExpectedCash)}\n" +
            $"Đếm được: {AuditoriumSeat.FormatPrice(detail.CountedCash ?? 0)}\n" +
            $"Chênh lệch: {(difference == 0 ? "không có" : (difference < 0 ? "thiếu " : "thừa ") + AuditoriumSeat.FormatPrice(Math.Abs(difference)))}\n" +
            $"Lý do: {detail.Shift.ReviewNote}", "Ca đã được đóng hộ", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task OpenShiftAsync(string? terminal)
    {
        if (shiftRequest is not null || posApi is null)
            return;
        Cinema.Shared.DTOs.PosShiftOptions? options = null;
        try
        {
            options = await posApi.GetShiftOptionsAsync(CancellationToken.None);
        }
        catch (Exception ex) when (ex is HttpRequestException or PosPaymentApiException or System.Text.Json.JsonException)
        {
            // Không tải được danh mục thì vẫn cho nhập tay như trước.
        }
        using var dialog = new OpenShiftDialog(terminal, options);
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        await RunShiftAsync(async (api, ct) =>
        {
            await api.OpenShiftAsync(dialog.Input, ct);
            await LoadShiftOverviewAsync(api, ct);
        });
    }

    private Task ShowShiftHandoverAsync(int id) => RunShiftAsync(async (api, ct) =>
    {
        var detail = await api.GetShiftHandoverAsync(id, ct);
        ct.ThrowIfCancellationRequested();
        if (!shiftManagementView.Visible)
            return;
        if (detail.Shift.Status != "Open" && !detail.Shift.NeedsRecount)
        {
            if (detail.Shift.ClosedOnBehalfBy is not null)
            {
                shownClosedOnBehalf = detail.Shift.Id;
                ShowClosedOnBehalf(detail);
            }
            await LoadShiftOverviewAsync(api, ct);
            return;
        }
        shiftHandoverView.ShowFor(detail);
        shiftManagementView.Hide();
        shiftHandoverView.Show();
    });

    private async Task SubmitShiftHandoverAsync(int id, PosShiftHandover input)
    {
        if (shiftRequest is not null)
            return;
        shiftHandoverView.SetBusy(true);
        try
        {
            await RunShiftAsync(async (api, ct) =>
            {
                await api.SubmitShiftHandoverAsync(id, input, ct);
                ct.ThrowIfCancellationRequested();
                if (shiftHandoverView.Visible)
                {
                    DisplayShiftOverview();
                    try
                    {
                        await LoadShiftOverviewAsync(api, ct);
                    }
                    catch (PosPaymentApiException ex) when (ex.Code == "permission_denied")
                    {
                        SetShiftOpen(false);
                        // Bàn giao đã xong; Quản lý đã tắt quyền ca nên không còn được xem lịch sử.
                        shiftManagementView.ShowOverview(null, operatorDisplayName ?? "", "Đã gửi bàn giao ca");
                    }
                }
            });
        }
        finally
        {
            if (!IsDisposed)
                shiftHandoverView.SetBusy(false);
        }
    }

    private async Task RunShiftAsync(Func<InternalPosApiClient, CancellationToken, Task> action,
        Action<string>? showError = null)
    {
        if (posApi is not { } api || shiftRequest is not null)
            return;
        using var request = new CancellationTokenSource();
        shiftRequest = request;
        try
        {
            await action(api, request.Token);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
        }
        catch (PosPaymentApiException ex) when (ex.Code == "shift_payment_pending" && !IsDisposed)
        {
            if (!shiftHandoverView.Visible)
                return;

            if (holdAttempt is { Hold: { } hold } selection && hold.ExpiresAtUtc > DateTimeOffset.UtcNow &&
                replacementKey is null && !holdBusy)
            {
                // Keep the existing payment screen, including any pending VNPAY transaction.
                if (activeTicketSalesView != paymentView)
                    ShowHeldPayment(selection, hold);
                DisplayTicketSales();
                paymentView.UpdateHoldCountdown();
                paymentView.ShowHoldNotice("Hoàn tất hoặc hủy đơn trước khi kết ca.");
                await paymentView.PollPaymentAsync();
            }
            else
            {
                MessageBox.Show(this, ex.Message + "\nChưa xác định được đơn trên máy này. Kiểm tra máy đã tạo đơn hoặc chờ đơn hết hạn.",
                    "Quản lý ca", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex) when (ex is PosPaymentApiException or HttpRequestException or JsonException or OperationCanceledException)
        {
            string message = ex is PosPaymentApiException problem ? problem.Message :
                "Chưa kết nối được máy chủ quản lý ca. Hãy thử lại.";
            if (showError is not null)
                showError(message);
            else if (!IsDisposed)
                MessageBox.Show(this, message, "Quản lý ca", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            shiftRequest = null;
        }
    }
}
