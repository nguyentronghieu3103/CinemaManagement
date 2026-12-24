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

    private void WireShiftEvents()
    {
        shiftManagementView.OpenShiftRequested += async terminal => await OpenShiftAsync(terminal);
        shiftManagementView.HandoverRequested += async id => await ShowShiftHandoverAsync(id);
        shiftManagementView.ReloadRequested += async () => await ShowShiftOverviewAsync();
        shiftHandoverView.BackRequested += async (_, _) => await ShowShiftOverviewAsync();
        shiftHandoverView.HandoverSubmitted += async (id, input) => await SubmitShiftHandoverAsync(id, input);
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
                        // Bàn giao đã xong; Admin đã tắt quyền ca nên không còn được xem lịch sử.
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
                MessageBox.Show(this, ex.Message + "\nChưa xác định được đơn trên máy này. Kiểm tra máy đã giữ ghế hoặc chờ hết hạn.",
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
