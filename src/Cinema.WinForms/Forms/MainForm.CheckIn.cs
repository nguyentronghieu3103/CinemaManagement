using System.Net;
using System.Text.Json;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Forms;

public partial class MainForm
{
    private CancellationTokenSource? checkInRequest;
    private Control? checkInPageBeforeHistory;
    private PosCheckInSession? selectedCheckInSession;
    private long? checkInVerificationId;
    private DateTimeOffset nextCheckInRefresh;

    private void WireCheckInEvents()
    {
        checkInSessionView.ScannerRequested += ShowTicketScanner;
        checkInSessionView.RefreshRequested += async (_, _) => await LoadCheckInSessionsAsync();
        ticketScannerView.ChangeSessionRequested += async (_, _) => await ShowCheckInSessionsAsync();
        ticketScannerView.CheckRequested += async code => await CheckTicketAsync(code);
        ticketScannerView.HistoryRequested += async (_, _) => await ShowCheckInHistoryAsync(ticketScannerView);
        ticketScanResultView.ChangeSessionRequested += async (_, _) => await ShowCheckInSessionsAsync();
        ticketScanResultView.BackRequested += (_, _) =>
        {
            if (selectedCheckInSession is { } session)
                ShowTicketScanner(session);
        };
        ticketScanResultView.ConfirmRequested += async (_, _) => await ConfirmTicketAsync();
        ticketScanResultView.HistoryRequested += async (_, _) => await ShowCheckInHistoryAsync(ticketScanResultView);
        checkInHistoryView.PageRequested += async (page, filter, search, debounce) =>
            await LoadCheckInHistoryAsync(page, filter, search, debounce);
        checkInHistoryView.BackRequested += (_, _) => CloseCheckInHistory();
    }

    private async void NavTicketCheck_Click(object? sender, EventArgs e) => await ShowCheckInSessionsAsync();

    private Task ShowCheckInSessionsAsync()
    {
        posLoad?.Cancel();
        activeTicketSalesView.Hide();
        HideOrderViews();
        HideMemberViews();
        shiftHandoverView.Hide();
        shiftManagementView.Hide();
        HideCheckInViews();
        checkInSessionView.Show();
        lblOperator.Text = operatorDisplayName ?? PreviewOperator;
        SelectNavigationItem(navTicketCheck);
        return LoadCheckInSessionsAsync();
    }

    private Task LoadCheckInSessionsAsync(bool background = false)
    {
        if (posApi is null)
        {
            checkInSessionView.ShowLoadMessage("Đăng nhập để xem suất chiếu.");
            return Task.CompletedTask;
        }

        nextCheckInRefresh = DateTimeOffset.UtcNow.AddSeconds(30);
        if (!background)
            checkInSessionView.ShowLoadMessage("Đang tải suất chiếu…");

        return RunCheckInAsync(async ct =>
        {
            var sessions = await posApi.GetCheckInSessionsAsync(ct);
            ct.ThrowIfCancellationRequested();
            checkInSessionView.SetSessions(sessions);
        }, message => checkInSessionView.ShowLoadMessage(message, canRetry: true),
            "Không tải được suất chiếu.");
    }

    private Task RefreshCheckInSessionsIfDueAsync()
    {
        if (!checkInSessionView.Visible)
            return Task.CompletedTask;
        checkInSessionView.UpdateGateTimes();
        return posApi is not null && checkInRequest is null && DateTimeOffset.UtcNow >= nextCheckInRefresh
            ? LoadCheckInSessionsAsync(background: true) : Task.CompletedTask;
    }

    private void ShowTicketScanner(PosCheckInSession session)
    {
        checkInRequest?.Cancel();
        selectedCheckInSession = session;
        checkInVerificationId = null;
        checkInSessionView.Hide();
        ticketScanResultView.Hide();
        ticketScannerView.ShowFor(session);
        ticketScannerView.Show();
        ticketScannerView.FocusInput();
    }

    private async Task CheckTicketAsync(string code)
    {
        if (posApi is null || selectedCheckInSession is not { } session || !ticketScannerView.Visible)
            return;

        ticketScannerView.SetBusy(true);
        await RunCheckInAsync(async ct =>
        {
            var result = await posApi.CheckTicketAsync(session.ShowtimeId, code, ct);
            ct.ThrowIfCancellationRequested();
            ShowTicketScanResult(result);
        }, message =>
        {
            ticketScannerView.SetBusy(false);
            ticketScannerView.ShowError(message);
            ticketScannerView.FocusInput();
        }, "Chưa kiểm tra được vé. Vui lòng thử lại.");
    }

    private async Task ConfirmTicketAsync()
    {
        if (posApi is null || selectedCheckInSession is not { } session ||
            checkInVerificationId is not long verificationId || !ticketScanResultView.Visible)
            return;

        ticketScanResultView.SetBusy(true);
        await RunCheckInAsync(async ct =>
        {
            var result = await posApi.ConfirmTicketAsync(session.ShowtimeId, verificationId, ct);
            ct.ThrowIfCancellationRequested();
            ShowTicketScanResult(result);
        }, message =>
        {
            ticketScanResultView.SetBusy(false);
            ticketScanResultView.ShowError(message);
        }, "Chưa xác nhận được vé. Vui lòng thử lại.");
    }

    private void ShowTicketScanResult(PosTicketScanResult result)
    {
        selectedCheckInSession = result.Session;
        checkInVerificationId = result.VerificationId;
        ticketScannerView.Hide();
        ticketScanResultView.ShowResult(result);
        ticketScanResultView.Show();
        ticketScanResultView.FocusAction();
    }

    private Task ShowCheckInHistoryAsync(Control sourceView)
    {
        if (selectedCheckInSession is not { } session)
            return Task.CompletedTask;
        checkInPageBeforeHistory = sourceView;
        checkInHistoryView.ShowFrom(sourceView == ticketScanResultView, session);
        sourceView.Hide();
        checkInHistoryView.Show();
        return LoadCheckInHistoryAsync(1, PosScanHistoryFilter.All, string.Empty, debounce: false);
    }

    private Task LoadCheckInHistoryAsync(int page, PosScanHistoryFilter filter, string search, bool debounce)
    {
        if (posApi is null || selectedCheckInSession is not { } session || !checkInHistoryView.Visible)
            return Task.CompletedTask;

        checkInHistoryView.ShowMessage("Đang tải nhật ký soát vé…");
        return RunCheckInAsync(async ct =>
        {
            if (debounce)
                await Task.Delay(250, ct);
            var history = await posApi.GetCheckInHistoryAsync(session.ShowtimeId, page, filter, search, ct);
            ct.ThrowIfCancellationRequested();
            selectedCheckInSession = history.Session;
            checkInHistoryView.ShowPage(history);
        }, checkInHistoryView.ShowMessage, "Không tải được nhật ký. Quay lại và mở nhật ký để thử lại.");
    }

    private void CloseCheckInHistory()
    {
        checkInRequest?.Cancel();
        checkInHistoryView.Hide();
        checkInPageBeforeHistory?.Show();
        if (checkInPageBeforeHistory == ticketScannerView)
        {
            ticketScannerView.SetBusy(false);
            ticketScannerView.FocusInput();
        }
        if (checkInPageBeforeHistory == ticketScanResultView)
        {
            ticketScanResultView.SetBusy(false);
            ticketScanResultView.FocusAction();
        }
        checkInPageBeforeHistory = null;
    }

    private void HideCheckInViews()
    {
        checkInRequest?.Cancel();
        checkInSessionView.Hide();
        ticketScannerView.Hide();
        ticketScanResultView.Hide();
        checkInHistoryView.Hide();
        checkInPageBeforeHistory = null;
        selectedCheckInSession = null;
        checkInVerificationId = null;
    }

    private async Task RunCheckInAsync(Func<CancellationToken, Task> load, Action<string> showError, string fallback)
    {
        checkInRequest?.Cancel();
        using var request = new CancellationTokenSource();
        checkInRequest = request;
        try
        {
            await load(request.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            if (!request.IsCancellationRequested)
            {
                showError((ex as HttpRequestException)?.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.",
                    HttpStatusCode.Forbidden => "Tài khoản chưa được Admin cấp quyền cho chức năng này.",
                    HttpStatusCode.NotFound => "Không tìm thấy suất hoặc lượt kiểm tra. Vui lòng chọn lại suất.",
                    _ => fallback
                });
            }
        }
        finally
        {
            if (ReferenceEquals(checkInRequest, request))
                checkInRequest = null;
        }
    }
}
