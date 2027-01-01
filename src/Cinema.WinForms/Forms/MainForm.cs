using System.Net;
using System.Text.Json;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.Orders;
using Cinema.WinForms.Features.TicketSales;

namespace Cinema.WinForms.Forms;

public partial class MainForm : Form
{
    private const string PreviewOperator = "Nguyễn Văn A · POS-01";
    private readonly InternalPosApiClient? posApi;
    private CancellationTokenSource? posLoad;
    private Guid? replacementKey;
    private SeatSelectionContext? holdAttempt;
    private SeatSelectionContext? concessionSelection;
    private IReadOnlyList<PosConcessionChoice> holdProducts = [];
    private bool holdBusy;
    private bool closeRequested;
    private bool closeAfterRelease;
    private string? operatorDisplayName;

    private Control activeTicketSalesView;

    public MainForm()
    {
        InitializeComponent();
        activeTicketSalesView = showtimeSelectionView;
        menuNavigation.Renderer = new PosNavigationRenderer();
        menuNavigation.ShowItemToolTips = false;
        navInvoices.ToolTipText = "Hóa đơn & Hủy vé";
        SelectNavigationItem(navTicketSales);
        showtimeSelectionView.DateChanged += async (_, _) => await LoadShowtimesAsync();
        showtimeSelectionView.ShowtimeSelected += ShowtimeSelectionView_ShowtimeSelected;
        showtimeSelectionView.CounterSaleRequested += async () => await StartCounterSaleAsync();
        seatSelectionView.BackRequested += async (_, _) => await ShowShowtimeSelectionAsync();
        seatSelectionView.ContinueRequested += ValidateAndShowConcessions;
        concessionSelectionView.BackRequested += async (_, _) => await ReturnToSeatSelectionAsync();
        concessionSelectionView.ContinueRequested += HoldSeatsAndContinue;
        paymentView.BackRequested += async (_, _) => await ReturnToConcessionsAsync();
        paymentView.PaymentConfirmed += ShowSaleCompletion;
        saleCompletionView.NewSaleRequested += async (_, _) => await ShowShowtimeSelectionAsync();
        WireShiftEvents();
        WireMemberEvents();
        WireOrderEvents();
        WireCheckInEvents();
        WireAiEvents();
    }

    internal MainForm(InternalUser user, InternalPosApiClient posApi, Action<Form> requestLogout) : this()
    {
        this.posApi = posApi;
        CinemaBranding.RefreshNameOnActivation(this, lblBrand, "Cinema POS", posApi);
        CinemaBranding.RefreshLogoOnActivation(this, picBrand, posApi.GetLogoAsync);
        operatorDisplayName = user.DisplayName;
        lblOperator.Text = operatorDisplayName;
        btnLogout.Enabled = true;
        btnLogout.Click += async (_, _) =>
        {
            if (paymentView.IsBusy || !await ConfirmLeaveAsync())
                return;
            leaveConfirmed = true;
            requestLogout(this);
        };
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await Task.WhenAll(LoadShowtimesAsync(), CheckOpenShiftAsync());
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        posLoad?.Cancel();
        aiRequest?.Cancel();
        aiChatRequest?.Cancel();
        memberLoad?.Cancel();
        checkInRequest?.Cancel();
        orderLoad?.Cancel();
        shiftRequest?.Cancel();
        base.OnFormClosed(e);
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (paymentView.IsBusy && e.CloseReason != CloseReason.WindowsShutDown)
        {
            e.Cancel = true;
            leaveConfirmed = false;
            return;
        }
        if (!e.Cancel && !leaveConfirmed && posApi is not null && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            if (await ConfirmLeaveAsync())
            {
                leaveConfirmed = true;
                BeginInvoke(Close);
            }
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
        LoadStorylineLogo();
        MenuNavigation_SizeChanged(menuNavigation, EventArgs.Empty);
        if (!DesignMode && System.ComponentModel.LicenseManager.UsageMode != System.ComponentModel.LicenseUsageMode.Designtime)
        {
            ClockTimer_Tick(this, EventArgs.Empty);
            clockTimer.Start();
        }
    }

    private void LoadStorylineLogo()
    {
        try
        {
            string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "storyline_logo.png");
            if (File.Exists(logoPath))
            {
                using (var temp = Image.FromFile(logoPath))
                {
                    picBrand.Image = new Bitmap(temp);
                    picBrand.SizeMode = PictureBoxSizeMode.Zoom;
                }
            }
        }
        catch { }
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
        // Tự tải lại lúc không ai thao tác thì không gia hạn phiên đăng nhập.
        await SessionHandler.InBackgroundAsync(RefreshCheckInSessionsIfDueAsync);
        if (holdBusy)
            return;
        if (paymentView.IsWaitingForQr)
            await SessionHandler.InBackgroundAsync(paymentView.PollPaymentAsync);
        else
            await paymentView.PollPaymentAsync();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        return HandleAiShortcut(keyData) ||
            saleCompletionView.HandleShortcut(keyData) || paymentView.HandleShortcut(keyData) ||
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

    private async void ShowtimeSelectionView_ShowtimeSelected(object? sender, ShowtimeSelectedEventArgs e)
    {
        ClearPendingAiConcessions();
        await LoadSeatSelectionAsync(e);
    }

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
                    HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.",
                    HttpStatusCode.Forbidden => "Tài khoản chưa được Quản lý cấp quyền cho chức năng này.",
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

    private async Task StartCounterSaleAsync()
    {
        if (posApi is null || holdBusy)
            return;
        ClearPendingAiConcessions();
        concessionSelection = SeatSelectionContext.CounterSale;
        concessionSelectionView.ShowFor(concessionSelection);
        ShowTicketSalesView(concessionSelectionView);
        await LoadConcessionsAsync();
    }

    /// <summary>Tải lại danh sách món nhưng giữ giỏ hàng, và báo món nào trong giỏ vừa đổi.</summary>
    private Task ReloadConcessionsAsync(string notice) => LoadConcessionsAsync(notice, keepCatalog: true);

    private Task LoadConcessionsAsync(string? notice = null, bool keepCatalog = false)
    {
        if (posApi is null)
            return Task.CompletedTask;

        return LoadPosDataAsync(async ct =>
        {
            var products = await posApi.GetConcessionsAsync(holdAttempt?.Hold?.OrderId, ct);
            ct.ThrowIfCancellationRequested();
            var changes = concessionSelectionView.SetCatalog(products.Where(item => Enum.TryParse<ConcessionCategory>(item.Category, out _))
                .Select(item => new ConcessionProduct(item.ProductId, item.Name, item.Description ?? string.Empty,
                    item.Price, Enum.Parse<ConcessionCategory>(item.Category), (int)Math.Clamp(item.AvailableQuantity, 0, int.MaxValue),
                    posApi.ResolvePosterUri(item.ImageUrl))).ToArray());
            if (changes.Count > 0)
                notice = $"{string.Join("; ", changes)}. Kiểm tra lại giỏ hàng rồi bấm Tiếp tục.";
            if (!keepCatalog)
                notice = ConsumePendingAiConcessions(notice);
            string text = string.Join("\n", new[] { notice, HeldUntil() }.OfType<string>());
            if (text.Length > 0)
                concessionSelectionView.ShowHoldNotice(text);
        }, keepCatalog ? concessionSelectionView.ShowHoldNotice : concessionSelectionView.ShowCatalogError, keepCatalog
            ? "Chưa tải lại được danh sách món. Bấm Tiếp tục để thử lại."
            : "Không tải được danh mục. Quay lại rồi mở lại bước này.");
    }

    private string? HeldUntil() => holdAttempt is { Hold: { } hold } selection && hold.ExpiresAtUtc > DateTimeOffset.UtcNow
        ? $"{(selection.IsCounterSale ? "Giữ món" : "Vẫn giữ ghế")} đến {hold.ExpiresAtUtc.ToLocalTime():HH:mm:ss}" : null;

    private static PosSeatHoldRequest SeatRequest(SeatSelectionContext selection,
        IReadOnlyList<PosConcessionChoice>? products = null) =>
        new(selection.Seats.Select(seat => new PosSeatChoice(seat.Id, seat.Price, seat.Type switch
        {
            SeatType.Couple => "Sweetbox",
            SeatType.Vip => "VIP",
            _ => "Standard"
        })).ToArray(), products);

    private Task RefreshSeatSelectionAsync(SeatSelectionContext selection, PosSeatHoldProblem problem)
    {
        string message = problem.Detail ?? "Vui lòng kiểm tra lại ghế đã chọn.";
        if (problem is { Code: "seats_unavailable", SeatIds: { Count: > 0 } unavailable })
        {
            string codes = string.Join(", ", selection.Seats.Where(seat => unavailable.Contains(seat.Id)).Select(seat => seat.Code));
            message = $"Ghế {codes} vừa không còn trống. Vui lòng chọn lại.";
        }

        var selectedIds = problem.Code == "seat_layout_changed" ? null :
            selection.Seats.Select(seat => seat.Id).ToHashSet();
        return LoadSeatSelectionAsync(selection.Showtime, selectedIds, message);
    }

    private async void HoldSeatsAndContinue(SeatSelectionContext selection, IReadOnlyList<PosConcessionChoice> products)
    {
        if (posApi is null || holdBusy)
            return;

        SetHoldBusy(true);
        concessionSelectionView.ShowHoldNotice("Đang kiểm tra giỏ hàng…");
        try
        {
            if (holdAttempt is { Hold: null } && !holdProducts.SequenceEqual(products) && !await ReleaseSeatHoldAsync())
            {
                SeatHoldReleaseFailed();
                return;
            }

            holdAttempt ??= selection with { SelectionId = Guid.NewGuid() };
            holdProducts = products;
            var request = SeatRequest(selection, products);
            var key = holdAttempt.SelectionId;
            if (holdAttempt.Hold is not null)
            {
                request = request with { PreviousDraftKey = key };
                key = replacementKey ??= Guid.NewGuid();
            }
            var (hold, problem) = await posApi.HoldSeatsAsync(selection.ShowtimeId,
                key, request, CancellationToken.None);
            if (hold is not null)
            {
                replacementKey = null;
                holdAttempt = holdAttempt with { Hold = hold, SelectionId = key };
                ShowHeldPayment(holdAttempt, hold);
                return;
            }

            string message = problem?.Detail ?? "Chưa tạo được đơn. Vui lòng thử lại.";
            if (problem?.Code == "no_open_shift")
                SetShiftOpen(false);
            concessionSelectionView.ShowHoldNotice(message);
            if (problem?.Code is "product_unavailable" or "product_price_changed")
            {
                // Đơn cũ vẫn giữ ghế ở máy chủ, chỉ cần tải lại danh sách món để nhân viên chọn lại.
                if (holdAttempt.Hold is not null || await ReleaseSeatHoldAsync())
                    await ReloadConcessionsAsync(message);
                else
                    SeatHoldReleaseFailed();
            }
            else if (selection.IsCounterSale && problem?.Code is "hold_expired" or "draft_unavailable")
            {
                if (await ReleaseSeatHoldAsync())
                    await ReloadConcessionsAsync("Đơn trước đã hết hạn. Kiểm tra lại giỏ hàng rồi bấm Tiếp tục.");
                else
                    SeatHoldReleaseFailed();
            }
            else if (problem?.Code is "seats_unavailable" or "price_changed" or "price_missing" or "hold_expired" or
                "showtime_closed" or "draft_unavailable" or "seat_gap" or "seat_layout_changed")
            {
                if (await ReleaseSeatHoldAsync())
                    await RefreshSeatSelectionAsync(selection, problem);
                else
                    SeatHoldReleaseFailed();
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            concessionSelectionView.ShowHoldNotice((ex as HttpRequestException)?.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.",
                HttpStatusCode.Forbidden => "Tài khoản chưa được Quản lý cấp quyền cho chức năng này.",
                _ => "Chưa xác nhận được đơn. Bấm Tiếp tục để thử lại."
            });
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
        if (selection.IsCounterSale)
        {
            await ShowShowtimeSelectionAsync();
            return;
        }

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
            if (holdAttempt?.Hold is { } hold && hold.ExpiresAtUtc > DateTimeOffset.UtcNow)
            {
                paymentView.ClearDraft();
                ShowTicketSalesView(concessionSelectionView);
                concessionSelectionView.ShowHoldNotice(HeldUntil() ?? string.Empty);
                await LoadConcessionsAsync(keepCatalog: true);
                return;
            }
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
            if (replacementKey is Guid pendingKey &&
                !await posApi.ReleaseSeatsAsync(selection.ShowtimeId, pendingKey, timeout.Token))
                return false;
            replacementKey = null;
            bool released = await posApi.ReleaseSeatsAsync(selection.ShowtimeId, selection.SelectionId, timeout.Token);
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
        string message = holdAttempt?.IsCounterSale == true
            ? "Chưa hủy được đơn. Vui lòng thử lại. Món sẽ tự trả về kho bán khi hết hạn giữ."
            : "Chưa nhả được ghế. Vui lòng thử lại. Ghế sẽ tự mở khi hết hạn giữ.";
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
        await Task.WhenAll(LoadShowtimesAsync(), CheckOpenShiftAsync());
    }

    private void ShowHeldPayment(SeatSelectionContext selection, PosSeatHold hold)
    {
        var lines = (hold.Concessions ?? []).Select(line => new PaymentOrderLine(line.Name, line.Quantity, line.UnitPrice));
        ShowPayment(new PaymentOrder(selection, lines));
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

        DisplayTicketSales();
        await Task.WhenAll(CheckOpenShiftAsync(),
            activeTicketSalesView == showtimeSelectionView ? LoadShowtimesAsync() : Task.CompletedTask);
    }

    private void DisplayTicketSales()
    {
        HideCheckInViews();
        HideOrderViews();
        HideMemberViews();
        shiftHandoverView.Hide();
        shiftManagementView.Hide();
        activeTicketSalesView.Show();
        lblOperator.Text = operatorDisplayName ?? string.Empty;
        SelectNavigationItem(navTicketSales);
    }

    private void SelectNavigationItem(ToolStripButton selectedItem)
    {
        foreach (ToolStripItem item in menuNavigation.Items)
        {
            bool isActive = item == selectedItem;
            item.BackColor = isActive ? UiTheme.SidebarActive : UiTheme.SidebarBg;
            item.ForeColor = isActive ? UiTheme.CardBg : UiTheme.SidebarText;
            item.Font = isActive ? UiTheme.H3 : menuNavigation.Font;
        }

        pnlNavStripe.SetBounds(0, selectedItem.Bounds.Top, pnlRail.Width, selectedItem.Bounds.Height);
    }

    private void lblOperator_Click(object sender, EventArgs e)
    {

    }

    private void pnlNavigation_Paint(object sender, PaintEventArgs e)
    {

    }

    private void MainForm_Load(object sender, EventArgs e)
    {

    }
}

internal sealed class PosNavigationRenderer : ToolStripProfessionalRenderer
{
    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e) =>
        PaintNavigationItem(e);

    protected override void OnRenderItemBackground(ToolStripItemRenderEventArgs e) =>
        PaintNavigationItem(e);

    private static void PaintNavigationItem(ToolStripItemRenderEventArgs e)
    {
        bool isActive = e.Item.BackColor.ToArgb() == UiTheme.SidebarActive.ToArgb();
        Color background = isActive ? UiTheme.SidebarActive : UiTheme.SidebarBg;
        if (e.Item.Enabled && !isActive)
        {
            if (e.Item.Pressed)
                background = UiTheme.SidebarActive;
            else if (e.Item.Selected)
                background = UiTheme.SidebarHover;
        }

        using var brush = new SolidBrush(background);
        e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        // The navigation and its rail share one continuous background.
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        Color color = e.Item.Enabled ? e.Item.ForeColor : Color.FromArgb(148, 163, 184);
        TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, color, e.TextFormat);
    }
}
