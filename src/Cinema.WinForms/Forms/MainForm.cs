using System.Net;
using System.Text.Json;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Features.Members;
using Cinema.WinForms.Features.Orders;
using Cinema.WinForms.Features.TicketSales;

namespace Cinema.WinForms.Forms;

public partial class MainForm : Form
{
    private const string PreviewOperator = "Nguyễn Văn A · POS-01";
    private readonly InternalPosApiClient? posApi;
    private CancellationTokenSource? posLoad;
    private SeatSelectionContext? holdAttempt;
    private SeatSelectionContext? concessionSelection;
    private IReadOnlyList<PosConcessionChoice> holdProducts = [];
    private bool holdBusy;
    private bool closeRequested;
    private bool closeAfterRelease;
    private string? operatorDisplayName;

    private Control? memberPageBeforeEdit;
    private Control? checkInPageBeforeHistory;
    private Control activeTicketSalesView;

    public MainForm()
    {
        InitializeComponent();
        activeTicketSalesView = showtimeSelectionView;
        menuNavigation.Renderer = new PosNavigationRenderer();
        showtimeSelectionView.DateChanged += async (_, _) => await LoadShowtimesAsync();
        showtimeSelectionView.ShowtimeSelected += ShowtimeSelectionView_ShowtimeSelected;
        seatSelectionView.BackRequested += async (_, _) => await ShowShowtimeSelectionAsync();
        seatSelectionView.ContinueRequested += ValidateAndShowConcessions;
        concessionSelectionView.BackRequested += async (_, _) => await ReturnToSeatSelectionAsync();
        concessionSelectionView.ContinueRequested += HoldSeatsAndContinue;
        paymentView.BackRequested += async (_, _) => await ReturnToConcessionsAsync();
        paymentView.PaymentConfirmed += ShowSaleCompletion;
        saleCompletionView.NewSaleRequested += async (_, _) => await ShowShowtimeSelectionAsync();
        shiftManagementView.CloseShiftRequested += (_, _) => ShowShiftHandover();
        shiftHandoverView.BackRequested += (_, _) => ShowShiftOverview();
        memberListView.DetailsRequested += ShowMemberDetails;
        memberListView.EditRequested += member => ShowMemberEdit(member, memberListView);
        memberListView.RegistrationRequested += (_, _) => ShowMemberRegistration();
        memberDetailsView.BackRequested += (_, _) => ShowMemberList();
        memberDetailsView.EditRequested += member => ShowMemberEdit(member, memberDetailsView);
        memberEditView.CancelRequested += (_, _) => CloseMemberEdit();
        memberRegistrationView.BackRequested += (_, _) => ShowMemberList();
        orderListView.DetailsRequested += ShowOrderDetails;
        orderDetailsView.BackRequested += (_, _) => ShowOrderList();
        orderDetailsView.RefundRequested += ShowRefundRequest;
        refundRequestView.BackRequested += (_, _) => ReturnToOrderDetails();
        checkInSessionView.ScannerRequested += (_, _) => ShowTicketScanner();
        ticketScannerView.ChangeSessionRequested += (_, _) => ShowCheckInSessions();
        ticketScannerView.CheckRequested += (_, _) => ShowTicketScanResult();
        ticketScannerView.HistoryRequested += (_, _) => ShowCheckInHistory(ticketScannerView);
        ticketScanResultView.ChangeSessionRequested += (_, _) => ShowCheckInSessions();
        ticketScanResultView.BackRequested += (_, _) => ShowTicketScanner();
        ticketScanResultView.HistoryRequested += (_, _) => ShowCheckInHistory(ticketScanResultView);
        checkInHistoryView.BackRequested += (_, _) => CloseCheckInHistory();
    }

    internal MainForm(InternalUser user, InternalPosApiClient posApi, Action<Form> requestLogout) : this()
    {
        this.posApi = posApi;
        operatorDisplayName = user.DisplayName;
        lblOperator.Text = operatorDisplayName;
        btnLogout.Enabled = true;
        btnLogout.Click += (_, _) => requestLogout(this);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await LoadShowtimesAsync();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        posLoad?.Cancel();
        base.OnFormClosed(e);
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (paymentView.IsBusy && e.CloseReason != CloseReason.WindowsShutDown)
        {
            e.Cancel = true;
            return;
        }
        if (e.Cancel || closeAfterRelease || e.CloseReason == CloseReason.WindowsShutDown ||
            (!holdBusy && holdAttempt is null))
        {
            return;
        }

        e.Cancel = true;
        closeRequested = true;
        if (holdBusy)
            return;

        SetHoldBusy(true);
        await ReleaseSeatHoldAsync();
        closeAfterRelease = true;
        FinishHoldOperation();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        MenuNavigation_SizeChanged(menuNavigation, EventArgs.Empty);
        if (!DesignMode && System.ComponentModel.LicenseManager.UsageMode != System.ComponentModel.LicenseUsageMode.Designtime)
        {
            ClockTimer_Tick(this, EventArgs.Empty);
            clockTimer.Start();
        }
    }

    private void MenuNavigation_SizeChanged(object? sender, EventArgs e)
    {
        if (sender is ToolStrip menu && menu.ClientSize.Width > 0 && menu.Items.Count > 0)
        {
            int itemHeight = menu.ClientSize.Height / menu.Items.Count;
            menu.SuspendLayout();
            foreach (ToolStripItem item in menu.Items)
            {
                item.Size = new Size(menu.ClientSize.Width, itemHeight);
            }

            menu.ResumeLayout();
            ToolStripButton selectedItem = checkInSessionView.Visible || ticketScannerView.Visible
                || ticketScanResultView.Visible || checkInHistoryView.Visible
                ? navTicketCheck
                : orderListView.Visible || orderDetailsView.Visible || refundRequestView.Visible
                ? navInvoices
                : memberListView.Visible || memberDetailsView.Visible
                || memberEditView.Visible || memberRegistrationView.Visible
                ? navMembers
                : shiftManagementView.Visible || shiftHandoverView.Visible ? navShifts
                : navTicketSales;
            pnlNavStripe.SetBounds(0, selectedItem.Bounds.Top, pnlRail.Width, itemHeight);
        }
    }

    private async void ClockTimer_Tick(object? sender, EventArgs e)
    {
        lblClock.Text = DateTime.Now.ToString("HH:mm");
        paymentView.UpdateHoldCountdown();
        if (!holdBusy)
            await paymentView.PollPaymentAsync();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        return saleCompletionView.HandleShortcut(keyData) || paymentView.HandleShortcut(keyData) ||
            (keyData == Keys.F2 && seatSelectionView.TryContinue()) ||
            memberListView.HandleShortcut(keyData) ||
            ticketScannerView.HandleHistoryShortcut(keyData) || ticketScanResultView.HandleHistoryShortcut(keyData) ||
            base.ProcessCmdKey(ref msg, keyData);
    }

    private Task LoadShowtimesAsync()
    {
        if (posApi is null)
            return Task.CompletedTask;

        var date = showtimeSelectionView.SelectedDate;
        showtimeSelectionView.ShowLoadMessage("Đang tải lịch chiếu…");
        return LoadPosDataAsync(async ct =>
        {
            var movies = await posApi.GetShowtimesAsync(date, ct);
            ct.ThrowIfCancellationRequested();
            var cards = movies.Select(movie => new ShowtimeMovie(movie.MovieId, movie.Title, movie.Genre,
                movie.DurationMinutes, movie.AgeRating, movie.Showtimes.Select(showtime => new ShowtimeOption(
                    showtime.ShowtimeId, showtime.StartsAt.DateTime, showtime.AuditoriumName,
                    showtime.FormatCode, showtime.SeatsRemaining, showtime.TotalSeats)).ToArray(),
                posApi.ResolvePosterUri(movie.PosterUrl))).ToArray();
            showtimeSelectionView.SetMovies(cards);
        }, showtimeSelectionView.ShowLoadMessage, "Không tải được lịch chiếu. Bấm lại ngày hoặc mục Bán vé để thử lại.");
    }

    private async void ShowtimeSelectionView_ShowtimeSelected(object? sender, ShowtimeSelectedEventArgs e) =>
        await LoadSeatSelectionAsync(e);

    private async Task LoadSeatSelectionAsync(ShowtimeSelectedEventArgs selection,
        IReadOnlySet<int>? restoreSeats = null, string? notice = null)
    {
        if (posApi is null)
            return;

        seatSelectionView.ShowFor(selection, null, "Đang tải sơ đồ ghế…");
        ShowTicketSalesView(seatSelectionView);
        await LoadPosDataAsync(async ct =>
        {
            var map = await posApi.GetSeatMapAsync(selection.Showtime.Id, ct);
            ct.ThrowIfCancellationRequested();
            seatSelectionView.ShowFor(selection, map, notice, restoreSeats);
        }, message => seatSelectionView.ShowFor(selection, null, message),
            "Không tải được sơ đồ ghế. Quay lại và chọn suất chiếu để thử lại.",
            "Suất chiếu không còn mở bán. Quay lại để tải lịch mới.");
    }

    private async Task LoadPosDataAsync(Func<CancellationToken, Task> load, Action<string> showError,
        string fallback, string? notFoundMessage = null)
    {
        posLoad?.Cancel();
        using var request = new CancellationTokenSource();
        posLoad = request;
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
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                        "Phiên đăng nhập cần được làm mới. Vui lòng đăng xuất và đăng nhập lại.",
                    HttpStatusCode.NotFound => notFoundMessage ?? fallback,
                    _ => fallback
                });
            }
        }
        finally
        {
            if (ReferenceEquals(posLoad, request))
                posLoad = null;
        }
    }

    private async void ValidateAndShowConcessions(SeatSelectionContext selection)
    {
        if (posApi is null || holdBusy)
            return;

        SetHoldBusy(true);
        try
        {
            seatSelectionView.ShowNotice("Đang kiểm tra ghế…");
            var problem = await posApi.ValidateSeatsAsync(selection.Showtime.Showtime.Id, SeatRequest(selection),
                CancellationToken.None);
            if (problem is not null)
            {
                await RefreshSeatSelectionAsync(selection, problem);
                return;
            }

            concessionSelection = selection;
            concessionSelectionView.ShowFor(selection);
            ShowTicketSalesView(concessionSelectionView);
            await LoadConcessionsAsync();
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            seatSelectionView.ShowNotice("Chưa kiểm tra được ghế. Vui lòng bấm Tiếp tục lại.");
        }
        finally
        {
            FinishHoldOperation();
        }
    }

    private Task LoadConcessionsAsync(string? notice = null)
    {
        if (posApi is null)
            return Task.CompletedTask;

        return LoadPosDataAsync(async ct =>
        {
            var products = await posApi.GetConcessionsAsync(ct);
            ct.ThrowIfCancellationRequested();
            concessionSelectionView.SetCatalog(products.Where(item => Enum.TryParse<ConcessionCategory>(item.Category, out _))
                .Select(item => new ConcessionProduct(item.ProductId, item.Name, item.Description ?? string.Empty,
                    item.Price, Enum.Parse<ConcessionCategory>(item.Category), (int)Math.Clamp(item.AvailableQuantity, 0, int.MaxValue),
                    posApi.ResolvePosterUri(item.ImageUrl))).ToArray());
            if (notice is not null)
                concessionSelectionView.ShowHoldNotice(notice);
        }, concessionSelectionView.ShowCatalogError, "Không tải được danh mục. Quay lại chọn ghế rồi mở lại bước này.");
    }

    private static PosSeatHoldRequest SeatRequest(SeatSelectionContext selection,
        IReadOnlyList<PosConcessionChoice>? products = null) =>
        new(selection.Seats.Select(seat => new PosSeatChoice(seat.Id, seat.Price)).ToArray(), products);

    private Task RefreshSeatSelectionAsync(SeatSelectionContext selection, PosSeatHoldProblem problem)
    {
        string message = problem.Detail ?? "Vui lòng kiểm tra lại ghế đã chọn.";
        if (problem is { Code: "seats_unavailable", SeatIds: { Count: > 0 } unavailable })
        {
            string codes = string.Join(", ", selection.Seats.Where(seat => unavailable.Contains(seat.Id)).Select(seat => seat.Code));
            message = $"Ghế {codes} vừa không còn trống. Vui lòng chọn lại.";
        }

        return LoadSeatSelectionAsync(selection.Showtime, selection.Seats.Select(seat => seat.Id).ToHashSet(), message);
    }

    private async void HoldSeatsAndContinue(SeatSelectionContext selection, IReadOnlyList<PosConcessionChoice> products)
    {
        if (posApi is null || holdBusy)
            return;

        SetHoldBusy(true);
        concessionSelectionView.ShowHoldNotice("Đang kiểm tra giỏ hàng và giữ ghế…");
        try
        {
            if (holdAttempt is not null && !holdProducts.SequenceEqual(products) && !await ReleaseSeatHoldAsync())
            {
                SeatHoldReleaseFailed();
                return;
            }

            holdAttempt ??= selection with { SelectionId = Guid.NewGuid() };
            holdProducts = products;
            var request = SeatRequest(selection, products);
            var (hold, problem) = await posApi.HoldSeatsAsync(selection.Showtime.Showtime.Id,
                holdAttempt.SelectionId, request, CancellationToken.None);
            if (hold is not null)
            {
                holdAttempt = holdAttempt with { Hold = hold };
                var lines = (hold.Concessions ?? []).Select(line => new PaymentOrderLine(line.Name, line.Quantity, line.UnitPrice));
                ShowPayment(new PaymentOrder(holdAttempt, lines));
                return;
            }

            string message = problem?.Detail ?? "Chưa giữ được ghế. Vui lòng thử lại.";
            concessionSelectionView.ShowHoldNotice(message);
            if (problem?.Code is "seats_unavailable" or "price_changed" or "price_missing" or "hold_expired" or
                "showtime_closed" or "draft_unavailable" or "seat_gap")
            {
                if (await ReleaseSeatHoldAsync())
                    await RefreshSeatSelectionAsync(selection, problem);
                else
                    SeatHoldReleaseFailed();
            }
            else if (problem?.Code is "product_unavailable" or "product_price_changed")
            {
                if (await ReleaseSeatHoldAsync())
                    await LoadConcessionsAsync(message);
                else
                    SeatHoldReleaseFailed();
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            concessionSelectionView.ShowHoldNotice((ex as HttpRequestException)?.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                ? "Phiên đăng nhập cần được làm mới. Vui lòng đăng xuất và đăng nhập lại."
                : "Chưa xác nhận được giữ ghế. Bấm Tiếp tục để thử lại.");
        }
        finally
        {
            FinishHoldOperation();
        }
    }

    private async Task ReturnToSeatSelectionAsync()
    {
        if (holdBusy || concessionSelection is not { } selection)
            return;

        SetHoldBusy(true);
        try
        {
            if (!await ReleaseSeatHoldAsync())
            {
                SeatHoldReleaseFailed();
                return;
            }

            await LoadSeatSelectionAsync(selection.Showtime, selection.Seats.Select(seat => seat.Id).ToHashSet());
        }
        finally
        {
            FinishHoldOperation();
        }
    }

    private async Task ReturnToConcessionsAsync()
    {
        if (holdBusy || paymentView.IsBusy)
            return;

        SetHoldBusy(true);
        try
        {
            if (!await ReleaseSeatHoldAsync())
            {
                SeatHoldReleaseFailed();
                return;
            }

            paymentView.ClearDraft();
            ShowTicketSalesView(concessionSelectionView);
            await LoadConcessionsAsync();
        }
        finally
        {
            FinishHoldOperation();
        }
    }

    private async Task<bool> ReleaseSeatHoldAsync()
    {
        if (posApi is null || holdAttempt is not { } selection)
            return true;

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try
        {
            bool released = await posApi.ReleaseSeatsAsync(selection.Showtime.Showtime.Id, selection.SelectionId, timeout.Token);
            if (!released && selection.Hold is { } hold)
            {
                var status = await posApi.GetPaymentStatusAsync(hold.OrderId, timeout.Token);
                if (status.Sale is { } sale)
                    paymentView.CompleteFromServer(sale);
                return false;
            }
            holdAttempt = null;
            holdProducts = [];
            return true;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or PosPaymentApiException)
        {
            return false;
        }
    }

    private void SeatHoldReleaseFailed()
    {
        if (activeTicketSalesView == saleCompletionView)
            return;
        const string message = "Chưa nhả được ghế. Vui lòng thử lại. Ghế sẽ tự mở khi hết hạn giữ.";
        if (concessionSelectionView.Visible)
            concessionSelectionView.ShowHoldNotice(message);
        else if (paymentView.Visible)
            paymentView.ShowHoldNotice(message);
        else
            seatSelectionView.ShowNotice(message);
    }

    private void SetHoldBusy(bool value)
    {
        holdBusy = value;
        menuNavigation.Enabled = concessionSelectionView.Enabled = paymentView.Enabled = !value;
        seatSelectionView.SetBusy(value);
    }

    private void FinishHoldOperation()
    {
        SetHoldBusy(false);
        if (closeRequested)
        {
            closeRequested = false;
            BeginInvoke(Close);
        }
    }

    private async Task ShowShowtimeSelectionAsync()
    {
        if (holdBusy || paymentView.IsBusy)
            return;

        if (holdAttempt is not null)
        {
            SetHoldBusy(true);
            try
            {
                if (!await ReleaseSeatHoldAsync())
                {
                    SeatHoldReleaseFailed();
                    return;
                }
            }
            finally
            {
                FinishHoldOperation();
            }
        }

        activeTicketSalesView.Hide();
        saleCompletionView.ClearSale();
        paymentView.ClearDraft();
        concessionSelectionView.ClearDraft();
        concessionSelection = null;
        seatSelectionView.ClearDraft();
        showtimeSelectionView.ClearSelection();
        ShowTicketSalesView(showtimeSelectionView);
        await LoadShowtimesAsync();
    }

    private void ShowPayment(PaymentOrder order)
    {
        paymentView.ShowFor(order, posApi, operatorDisplayName);
        ShowTicketSalesView(paymentView);
    }

    private void ShowSaleCompletion(CompletedSale sale)
    {
        holdAttempt = null;
        holdProducts = [];
        saleCompletionView.ShowFor(sale);
        ShowTicketSalesView(saleCompletionView);
        saleCompletionView.FocusNewSale();
    }

    private void ShowTicketSalesView(Control view)
    {
        if (activeTicketSalesView != view)
        {
            activeTicketSalesView.Hide();
            activeTicketSalesView = view;
        }

        view.Show();
        view.Select();
    }

    private async void NavTicketSales_Click(object? sender, EventArgs e)
    {
        if (activeTicketSalesView.Visible)
        {
            await ShowShowtimeSelectionAsync();
            return;
        }

        HideCheckInViews();
        HideOrderViews();
        HideMemberViews();
        shiftHandoverView.Hide();
        shiftManagementView.Hide();
        activeTicketSalesView.Show();
        lblOperator.Text = operatorDisplayName ?? string.Empty;
        SelectNavigationItem(navTicketSales);
        if (activeTicketSalesView == showtimeSelectionView)
            await LoadShowtimesAsync();
    }

    private void NavTicketCheck_Click(object? sender, EventArgs e) => ShowCheckInSessions();

    private void ShowCheckInSessions()
    {
        activeTicketSalesView.Hide();
        HideOrderViews();
        HideMemberViews();
        shiftHandoverView.Hide();
        shiftManagementView.Hide();
        ticketScannerView.Hide();
        ticketScanResultView.Hide();
        checkInHistoryView.Hide();
        checkInPageBeforeHistory = null;
        checkInSessionView.Show();
        lblOperator.Text = operatorDisplayName ?? PreviewOperator;
        SelectNavigationItem(navTicketCheck);
    }

    private void ShowTicketScanner()
    {
        checkInSessionView.Hide();
        ticketScanResultView.Hide();
        ticketScannerView.ResetInput();
        ticketScannerView.Show();
    }

    private void ShowTicketScanResult()
    {
        ticketScannerView.Hide();
        ticketScanResultView.ShowResult();
        ticketScanResultView.Show();
    }

    private void ShowCheckInHistory(Control sourceView)
    {
        checkInPageBeforeHistory = sourceView;
        checkInHistoryView.ShowFrom(sourceView == ticketScanResultView);
        sourceView.Hide();
        checkInHistoryView.Show();
    }

    private void CloseCheckInHistory()
    {
        checkInHistoryView.Hide();
        checkInPageBeforeHistory?.Show();
        checkInPageBeforeHistory = null;
    }

    private void HideCheckInViews()
    {
        checkInSessionView.Hide();
        ticketScannerView.Hide();
        ticketScanResultView.Hide();
        checkInHistoryView.Hide();
        checkInPageBeforeHistory = null;
    }

    private void NavMembers_Click(object? sender, EventArgs e) => ShowMemberList();

    private void ShowMemberList()
    {
        activeTicketSalesView.Hide();
        HideCheckInViews();
        HideOrderViews();
        shiftHandoverView.Hide();
        shiftManagementView.Hide();
        memberRegistrationView.Hide();
        memberEditView.Hide();
        memberDetailsView.Hide();
        memberListView.Show();
        lblOperator.Text = operatorDisplayName ?? PreviewOperator;
        SelectNavigationItem(navMembers);
    }

    private void ShowMemberRegistration()
    {
        memberRegistrationView.ResetDraft();
        memberListView.Hide();
        memberRegistrationView.Show();
    }

    private void ShowMemberDetails(MemberListEntry member)
    {
        memberDetailsView.ShowFor(member);
        memberListView.Hide();
        memberDetailsView.Show();
    }

    private void ShowMemberEdit(MemberListEntry member, Control sourceView)
    {
        memberPageBeforeEdit = sourceView;
        memberEditView.ShowFor(member);
        sourceView.Hide();
        memberEditView.Show();
        memberEditView.FocusName();
    }

    private void CloseMemberEdit()
    {
        memberEditView.Hide();
        memberPageBeforeEdit?.Show();
        memberPageBeforeEdit = null;
    }

    private void HideMemberViews()
    {
        memberRegistrationView.Hide();
        memberEditView.Hide();
        memberDetailsView.Hide();
        memberListView.Hide();
    }

    private void HideOrderViews()
    {
        refundRequestView.Hide();
        orderDetailsView.Hide();
        orderListView.Hide();
    }

    private void NavInvoices_Click(object? sender, EventArgs e) => ShowOrderList();

    private void ShowOrderList()
    {
        activeTicketSalesView.Hide();
        HideCheckInViews();
        shiftHandoverView.Hide();
        shiftManagementView.Hide();
        HideMemberViews();
        refundRequestView.Hide();
        orderDetailsView.Hide();
        orderListView.Show();
        lblOperator.Text = operatorDisplayName ?? PreviewOperator;
        SelectNavigationItem(navInvoices);
    }

    private void ShowOrderDetails(OrderListEntry order)
    {
        orderDetailsView.ShowFor(order);
        orderListView.Hide();
        orderDetailsView.Show();
    }

    private void ShowRefundRequest(OrderListEntry order)
    {
        refundRequestView.ShowFor(order.Code, order.Amount, order.Payment);
        orderDetailsView.Hide();
        refundRequestView.Show();
    }

    private void ReturnToOrderDetails()
    {
        refundRequestView.Hide();
        orderDetailsView.Show();
    }

    private void NavShifts_Click(object? sender, EventArgs e) => ShowShiftOverview();

    private void ShowShiftOverview()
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

    private void ShowShiftHandover()
    {
        shiftManagementView.Hide();
        shiftHandoverView.Show();
    }

    private void SelectNavigationItem(ToolStripButton selectedItem)
    {
        Color selectedColor = Color.FromArgb(51, 65, 85);
        navTicketSales.BackColor = selectedItem == navTicketSales ? selectedColor : Color.Empty;
        navTicketCheck.BackColor = selectedItem == navTicketCheck ? selectedColor : Color.Empty;
        navMembers.BackColor = selectedItem == navMembers ? selectedColor : Color.Empty;
        navInvoices.BackColor = selectedItem == navInvoices ? selectedColor : Color.Empty;
        navShifts.BackColor = selectedItem == navShifts ? selectedColor : Color.Empty;
        pnlNavStripe.SetBounds(0, selectedItem.Bounds.Top, pnlRail.Width, selectedItem.Bounds.Height);
    }

    private void lblOperator_Click(object sender, EventArgs e)
    {

    }
}

internal sealed class PosNavigationRenderer : ToolStripSystemRenderer
{
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        // The navigation and its rail share one continuous background.
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (!e.Item.Enabled)
        {
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle,
                Color.FromArgb(148, 163, 184), e.TextFormat);
            return;
        }

        base.OnRenderItemText(e);
    }
}
