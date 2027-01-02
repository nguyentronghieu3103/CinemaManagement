using System.Net;
using System.Text.Json;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;
using Cinema.WinForms.Features.PosAi;
using Cinema.WinForms.Features.TicketSales;

namespace Cinema.WinForms.Forms;

public partial class MainForm
{
    private CancellationTokenSource? aiRequest;
    private CancellationTokenSource? aiChatRequest;
    private IReadOnlyDictionary<int, int>? pendingAiProducts;
    private string? pendingAiProductsNote;
    private readonly PosAiChatPanel aiChatPanel = new();
    private readonly PosAiBubbleButton aiBubbleButton = new();
    private ToolTip? aiBubbleTip;

    private void WireAiEvents()
    {
        // #1 Quick-Order AI
        showtimeSelectionView.AiQuickOrderRequested += async prompt => await RunAiQuickOrderAsync(prompt);

        // #2 Shift Variance Copilot
        shiftHandoverView.AiVarianceRequested += async (shiftId, countedCash) =>
            await RunAiShiftVarianceAsync(shiftId, countedCash);

        // #4 Refund Reason AI Drafter
        refundRequestView.AiDraftNoteRequested += async req => await RunAiRefundDraftAsync(req);

        // Member Registration AI Quick-Fill
        memberRegistrationView.AiQuickFillRequested += async raw => await RunAiParseMemberAsync(raw);

        // #5 + #6 Chatbox Trợ lý AI Nội bộ (Bé Bắp POS) dạng bong bóng nổi góc dưới phải
        aiChatPanel.Dock = DockStyle.None;
        aiChatPanel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        aiChatPanel.Size = new Size(375, 520);
        aiChatPanel.MessageSubmitted += async (msg, hist) => await RunAiChatAsync(msg, hist);
        aiChatPanel.ActionClicked += async action => await ExecuteAiActionAsync(action);
        aiChatPanel.FeedbackHandler = SendAiFeedbackAsync;
        aiChatPanel.CloseRequested += (_, _) => ToggleAiChat(false);
        aiChatPanel.ExpandToggled += (_, expanded) => PositionAiOverlay(expanded);
        pnlWorkspace.Controls.Add(aiChatPanel);

        aiBubbleButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        aiBubbleButton.Click += (_, _) => ToggleAiChat();
        pnlWorkspace.Controls.Add(aiBubbleButton);

        aiBubbleTip = new ToolTip();
        aiBubbleTip.SetToolTip(aiBubbleButton, "🍿 Bé Bắp POS — Trợ lý AI quầy (F9)");

        pnlWorkspace.SizeChanged += (_, _) => PositionAiOverlay();
        foreach (Control view in pnlWorkspace.Controls)
        {
            if (view != aiChatPanel && view != aiBubbleButton)
                view.VisibleChanged += (_, _) => KeepAiBubbleOnTop();
        }
        PositionAiOverlay();
    }

    private void KeepAiBubbleOnTop()
    {
        if (IsDisposed || Disposing) return;
        aiBubbleButton.BringToFront();
        if (aiChatPanel.Visible)
            aiChatPanel.BringToFront();
    }

    private void PositionAiOverlay(bool? expanded = null)
    {
        if (pnlWorkspace.ClientSize.Width <= 0 || pnlWorkspace.ClientSize.Height <= 0)
            return;

        int marginRight = LogicalToDeviceUnits(22);
        int marginBottom = LogicalToDeviceUnits(78);
        int bubbleSize = LogicalToDeviceUnits(56);
        aiBubbleButton.Size = new Size(bubbleSize, bubbleSize);
        aiBubbleButton.Location = new Point(
            pnlWorkspace.ClientSize.Width - bubbleSize - marginRight,
            pnlWorkspace.ClientSize.Height - bubbleSize - marginBottom);

        int maxW = Math.Max(300, pnlWorkspace.ClientSize.Width - marginRight * 2);
        int maxH = Math.Max(320, pnlWorkspace.ClientSize.Height - bubbleSize - marginBottom * 2 - 12);

        int panelW;
        int panelH;
        if (aiChatPanel.HasCustomSize && expanded is null)
        {
            panelW = Math.Clamp(aiChatPanel.Width, 300, maxW);
            panelH = Math.Clamp(aiChatPanel.Height, 320, maxH);
        }
        else if (expanded == true)
        {
            panelW = Math.Min(LogicalToDeviceUnits(560), maxW);
            panelH = maxH;
        }
        else
        {
            panelW = Math.Min(LogicalToDeviceUnits(380), maxW);
            panelH = Math.Min(LogicalToDeviceUnits(520), maxH);
        }

        aiChatPanel.Size = new Size(panelW, panelH);
        if (aiChatPanel.HasCustomPosition && expanded is null)
        {
            int maxLeft = Math.Max(4, pnlWorkspace.ClientSize.Width - panelW - 4);
            int maxTop = Math.Max(4, pnlWorkspace.ClientSize.Height - panelH - 4);
            aiChatPanel.Location = new Point(
                Math.Clamp(aiChatPanel.Left, 4, maxLeft),
                Math.Clamp(aiChatPanel.Top, 4, maxTop));
        }
        else
        {
            aiChatPanel.Location = new Point(
                pnlWorkspace.ClientSize.Width - panelW - marginRight,
                Math.Max(8, aiBubbleButton.Top - panelH - LogicalToDeviceUnits(10)));
        }

        aiBubbleButton.BringToFront();
        if (aiChatPanel.Visible)
            aiChatPanel.BringToFront();
    }

    private bool HandleAiShortcut(Keys keyData)
    {
        if (keyData == Keys.F9 || keyData == (Keys.Control | Keys.K))
        {
            ToggleAiChat();
            return true;
        }
        return false;
    }

    private void ToggleAiChat(bool? show = null)
    {
        bool next = show ?? !aiChatPanel.Visible;
        aiChatPanel.Visible = next;
        aiBubbleButton.SetOpen(next);
        PositionAiOverlay();
        if (next)
        {
            aiChatPanel.BringToFront();
            aiBubbleButton.BringToFront();
            aiChatPanel.FocusInput();
        }
    }

    // =========================================================================
    // #1 QUICK-ORDER AI
    // =========================================================================
    private async Task RunAiQuickOrderAsync(string prompt)
    {
        if (posApi is null || holdBusy)
            return;

        aiRequest?.Cancel();
        using var cts = new CancellationTokenSource();
        aiRequest = cts;

        showtimeSelectionView.SetAiQuickOrderState(true, "AI đang phân tích yêu cầu và tìm cụm ghế đẹp nhất…");
        try
        {
            var result = await posApi.QuickOrderAiAsync(
                new PosAiQuickOrderRequest(prompt, showtimeSelectionView.SelectedDate),
                cts.Token);

            cts.Token.ThrowIfCancellationRequested();

            if (!result.Success || result.ShowtimeId is not int showtimeId || result.StartsAt is not DateTimeOffset startsAt)
            {
                showtimeSelectionView.SetAiQuickOrderState(false, result.Message, isError: true);
                return;
            }

            if (result.SuggestedProducts is { Count: > 0 } suggested)
            {
                pendingAiProducts = suggested.ToDictionary(p => p.ProductId, p => p.Quantity);
                pendingAiProductsNote = $"✨ AI đã tự chọn sẵn bắp nước: {string.Join(", ", suggested.Select(p => $"{p.Quantity}x {p.Name}"))}. Kiểm tra lại trước khi bấm Tiếp tục.";
            }
            else
            {
                pendingAiProducts = null;
                pendingAiProductsNote = null;
            }

            var selection = new ShowtimeSelectedEventArgs(
                result.MovieId.GetValueOrDefault(),
                result.MovieTitle ?? "Suất chiếu",
                new ShowtimeOption(
                    showtimeId,
                    startsAt.DateTime,
                    result.AuditoriumName ?? string.Empty,
                    result.FormatCode ?? "2D",
                    result.SeatsRemaining,
                    result.TotalSeats),
                posApi.ResolvePosterUri(result.PosterUrl));

            var seatIds = result.SelectedSeatIds is { Count: > 0 } ids
                ? ids.ToHashSet()
                : null;

            showtimeSelectionView.SetAiQuickOrderState(false, null);
            await LoadSeatSelectionAsync(
                selection,
                restoreSeats: seatIds,
                notice: $"✨ AI ({result.PoweredBy}): {result.Message}");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            if (!cts.IsCancellationRequested)
            {
                string message = (ex as HttpRequestException)?.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.",
                    HttpStatusCode.Forbidden => "Tài khoản chưa được cấp quyền dùng chức năng này.",
                    _ => "Không kết nối được AI Bán vé nhanh. Vui lòng thử lại hoặc chọn suất thủ công."
                };
                showtimeSelectionView.SetAiQuickOrderState(false, message, isError: true);
            }
        }
        finally
        {
            if (ReferenceEquals(aiRequest, cts))
                aiRequest = null;
        }
    }

    private string? ConsumePendingAiConcessions(string? existingNotice)
    {
        if (pendingAiProducts is not { Count: > 0 } products)
            return existingNotice;

        concessionSelectionView.ApplySuggestedProducts(products);
        string? note = pendingAiProductsNote;
        pendingAiProducts = null;
        pendingAiProductsNote = null;
        return string.IsNullOrWhiteSpace(existingNotice)
            ? note
            : $"{existingNotice}\n{note}";
    }

    private void ClearPendingAiConcessions()
    {
        pendingAiProducts = null;
        pendingAiProductsNote = null;
    }

    // =========================================================================
    // #2 SHIFT VARIANCE COPILOT
    // =========================================================================
    private async Task RunAiShiftVarianceAsync(int shiftId, decimal countedCash)
    {
        if (posApi is null)
            return;

        shiftHandoverView.SetAiVarianceBusy(true);
        try
        {
            var result = await posApi.AnalyzeShiftVarianceAiAsync(
                new PosAiShiftVarianceRequest(shiftId, countedCash),
                CancellationToken.None);

            if (IsDisposed)
                return;

            if (!result.Success)
            {
                MessageBox.Show(this, result.Analysis, "AI Kiểm tra lệch ca", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (result.Variance != 0 && !string.IsNullOrWhiteSpace(result.SuggestedNote))
                shiftHandoverView.ApplyAiVarianceNote(result.SuggestedNote);

            string suspectedLine = result.SuspectedOrderCodes.Count > 0
                ? $"\n\nHóa đơn cần rà lại: {string.Join(", ", result.SuspectedOrderCodes)}"
                : string.Empty;
            string noteLine = result.Variance != 0
                ? "\n\n✓ Đã tự điền sẵn mẫu giải trình vào ô Ghi chú bàn giao (bạn có thể chỉnh sửa trước khi gửi)."
                : string.Empty;

            MessageBox.Show(this,
                $"{result.Analysis}{suspectedLine}{noteLine}\n\n— {result.PoweredBy}",
                "✨ AI Kiểm tra lệch tiền mặt",
                MessageBoxButtons.OK,
                result.Variance == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            if (!IsDisposed)
                MessageBox.Show(this, "Không kết nối được AI Kiểm tra lệch ca. Vui lòng thử lại.", "AI Kiểm tra lệch ca", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (!IsDisposed)
                shiftHandoverView.SetAiVarianceBusy(false);
        }
    }

    // =========================================================================
    // #4 REFUND & UNDO CHECK-IN REASON AI DRAFTER
    // =========================================================================
    private async Task RunAiRefundDraftAsync(PosAiDraftNoteRequest request)
    {
        if (posApi is null)
            return;

        if (string.IsNullOrWhiteSpace(request.ShortInput))
        {
            MessageBox.Show(this, "Nhập vài từ mô tả ngắn (VD: \"khách sốt đổi ý\" hoặc \"bấm nhầm suất\") rồi bấm ✨ AI Soạn lý do.", "AI Soạn lý do");
            return;
        }

        refundRequestView.SetAiDraftBusy(true);
        try
        {
            var res = await posApi.DraftNoteAiAsync(request, CancellationToken.None);
            if (!IsDisposed && res.Success)
                refundRequestView.ApplyAiDraftedNote(res.DraftedNote);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            if (!IsDisposed)
                MessageBox.Show(this, "Không gọi được AI Soạn lý do. Bạn có thể tự nhập ghi chú.", "AI Soạn lý do", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (!IsDisposed)
                refundRequestView.SetAiDraftBusy(false);
        }
    }

    private async Task<string?> DraftUndoCheckInReasonAiAsync(string seats, string shortInput, CancellationToken ct)
    {
        if (posApi is null)
            return null;
        try
        {
            var res = await posApi.DraftNoteAiAsync(
                new PosAiDraftNoteRequest("UndoCheckIn", shortInput, null, seats),
                ct);
            return res.Success ? res.DraftedNote : null;
        }
        catch
        {
            return null;
        }
    }

    private async Task RunAiParseMemberAsync(string rawText)
    {
        if (posApi is null)
            return;

        memberRegistrationView.SetAiQuickFillState(true, "AI đang tách Họ tên, SĐT, Email, Ngày sinh…");
        try
        {
            var res = await posApi.ParseMemberAiAsync(new PosAiParseMemberRequest(rawText), CancellationToken.None);
            if (IsDisposed) return;

            if (res.Success)
                memberRegistrationView.ApplyAiParsedMember(res);
            else
                memberRegistrationView.SetAiQuickFillState(false, res.Message ?? "Không tách được thông tin.", isError: true);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            if (!IsDisposed)
                memberRegistrationView.SetAiQuickFillState(false, "Không kết nối được AI Điền nhanh. Vui lòng nhập thủ công.", isError: true);
        }
    }

    // =========================================================================
    // #5 + #6 CHATBOX BÉ BẮP POS & DIRECT ACTION BUTTONS
    // =========================================================================
    private async Task RunAiChatAsync(string message, IReadOnlyList<PosAiChatHistoryItem> history)
    {
        if (posApi is null)
        {
            aiChatPanel.AppendError("Chưa kết nối tới máy chủ POS.");
            return;
        }

        aiChatRequest?.Cancel();
        using var cts = new CancellationTokenSource();
        aiChatRequest = cts;

        try
        {
            var screenCtx = GetCurrentScreenContext();
            var result = await posApi.ChatAiAsync(new PosAiChatRequest(message, history.ToList(), screenCtx), cts.Token);
            cts.Token.ThrowIfCancellationRequested();
            if (!IsDisposed)
                aiChatPanel.AppendAssistantReply(result);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            if (!cts.IsCancellationRequested && !IsDisposed)
                aiChatPanel.AppendError("Chưa kết nối được Bé Bắp POS. Vui lòng thử lại sau giây lát.");
        }
        finally
        {
            if (ReferenceEquals(aiChatRequest, cts))
                aiChatRequest = null;
        }
    }

    private PosAiScreenContext GetCurrentScreenContext()
    {
        if (seatSelectionView.Visible && seatSelectionView.ActiveShowtime is { } st)
        {
            return new PosAiScreenContext(
                "Chọn ghế",
                ShowtimeId: st.Showtime.Id,
                ShowtimeLabel: $"{st.MovieTitle} · {st.Showtime.Room} · {st.Showtime.StartsAt:HH:mm dd/MM}");
        }
        if (paymentView.Visible)
        {
            var hold = holdAttempt?.Hold;
            var sel = holdAttempt;
            return new PosAiScreenContext(
                "Thanh toán POS",
                ShowtimeId: sel?.ShowtimeId,
                ShowtimeLabel: sel is { IsCounterSale: false } ? $"{sel.Showtime.MovieTitle} · {sel.Showtime.Showtime.StartsAt:HH:mm dd/MM}" : "Chỉ bán bắp nước",
                OrderId: hold?.OrderId,
                OrderCode: hold?.OrderCode);
        }
        if (orderDetailsView.Visible && orderDetailsView.ActiveOrder is { } ord)
        {
            return new PosAiScreenContext(
                "Chi tiết hóa đơn",
                OrderId: ord.Order.Id,
                OrderCode: ord.Order.Code);
        }
        if (refundRequestView.Visible && refundRequestView.ActiveOrder is { } refOrd)
        {
            return new PosAiScreenContext(
                "Yêu cầu hủy vé & hoàn tiền",
                OrderId: refOrd.Order.Id,
                OrderCode: refOrd.Order.Code);
        }
        if (memberDetailsView.Visible && memberDetailsView.ActiveMember is { } mem)
        {
            return new PosAiScreenContext(
                "Chi tiết thành viên",
                MemberId: mem.MemberId,
                MemberSummary: $"{mem.FullName} ({mem.Phone}), hạng {mem.Tier}, {mem.SpendablePoints:N0} điểm khả dụng, {mem.TierPoints:N0} điểm hạng");
        }
        if (memberRegistrationView.Visible)
            return new PosAiScreenContext("Đăng ký thành viên");
        if (memberListView.Visible)
            return new PosAiScreenContext("Danh sách thành viên");
        if (shiftHandoverView.Visible)
            return new PosAiScreenContext("Bàn giao ca");
        if (shiftManagementView.Visible)
            return new PosAiScreenContext("Quản lý ca");
        if (ticketScannerView.Visible || ticketScanResultView.Visible || checkInSessionView.Visible || checkInHistoryView.Visible)
            return new PosAiScreenContext("Soát vé");
        if (orderListView.Visible)
            return new PosAiScreenContext("Danh sách hóa đơn");

        return new PosAiScreenContext("Bán vé / Chọn suất chiếu");
    }

    private async Task<bool> SendAiFeedbackAsync(bool isHelpful, string userPrompt, string assistantReply, string poweredBy)
    {
        if (posApi is null)
            return false;
        try
        {
            var ctx = GetCurrentScreenContext();
            await posApi.SendAiFeedbackAsync(
                new PosAiFeedbackRequest(isHelpful, userPrompt, assistantReply, poweredBy, ctx.ScreenName),
                CancellationToken.None);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private async Task ApplyQuickOrderResultAsync(PosAiQuickOrderResult result)
    {
        if (posApi is null || !result.Success || result.ShowtimeId is not int showtimeId || result.StartsAt is not DateTimeOffset startsAt)
            return;

        if (result.SuggestedProducts is { Count: > 0 } suggested)
        {
            pendingAiProducts = suggested.ToDictionary(p => p.ProductId, p => p.Quantity);
            pendingAiProductsNote = $"✨ AI đã tự chọn sẵn bắp nước: {string.Join(", ", suggested.Select(p => $"{p.Quantity}x {p.Name}"))}. Kiểm tra lại trước khi bấm Tiếp tục.";
        }
        else
        {
            pendingAiProducts = null;
            pendingAiProductsNote = null;
        }

        var selection = new ShowtimeSelectedEventArgs(
            result.MovieId.GetValueOrDefault(),
            result.MovieTitle ?? "Suất chiếu",
            new ShowtimeOption(
                showtimeId,
                startsAt.DateTime,
                result.AuditoriumName ?? string.Empty,
                result.FormatCode ?? "2D",
                result.SeatsRemaining,
                result.TotalSeats),
            posApi.ResolvePosterUri(result.PosterUrl));

        var seatIds = result.SelectedSeatIds is { Count: > 0 } ids ? ids.ToHashSet() : null;
        await LoadSeatSelectionAsync(
            selection,
            restoreSeats: seatIds,
            notice: $"✨ AI ({result.PoweredBy}): {result.Message}");
    }

    private async Task ExecuteAiActionAsync(PosAiActionDto action)
    {
        if (holdBusy)
            return;

        switch (action.ActionType)
        {
            case "ApplyQuickOrder":
                if (!string.IsNullOrWhiteSpace(action.Payload))
                {
                    navTicketSales.PerformClick();
                    try
                    {
                        var preResolved = JsonSerializer.Deserialize<PosAiQuickOrderResult>(action.Payload);
                        if (preResolved is { Success: true, ShowtimeId: not null })
                        {
                            await ApplyQuickOrderResultAsync(preResolved);
                            return;
                        }
                    }
                    catch { }
                    await RunAiQuickOrderAsync(action.Payload);
                }
                break;
            case "ApplyMemberFill":
                if (!string.IsNullOrWhiteSpace(action.Payload))
                {
                    navMembers.PerformClick();
                    memberRegistrationView.ResetDraft();
                    memberListView.Hide();
                    memberDetailsView.Hide();
                    memberEditView.Hide();
                    memberRegistrationView.Show();
                    KeepAiBubbleOnTop();
                    try
                    {
                        var preParsed = JsonSerializer.Deserialize<PosAiParseMemberResult>(action.Payload);
                        if (preParsed is { Success: true })
                        {
                            memberRegistrationView.ApplyAiParsedMember(preParsed);
                            return;
                        }
                    }
                    catch { }
                    await RunAiParseMemberAsync(action.Payload);
                }
                break;
            case "OpenTicketSales":
                navTicketSales.PerformClick();
                break;
            case "OpenCheckIn":
                navTicketCheck.PerformClick();
                break;
            case "OpenMembers":
                ShowMemberList();
                if (posApi is not null && !string.IsNullOrWhiteSpace(action.Payload))
                {
                    try
                    {
                        var page = await posApi.GetMembersAsync(action.Payload.Trim(), null, null, 1, 5, CancellationToken.None);
                        var matched = page.Entries.FirstOrDefault(m =>
                            m.Phone.Equals(action.Payload.Trim(), StringComparison.OrdinalIgnoreCase))
                            ?? page.Entries.FirstOrDefault();
                        if (matched is not null && !IsDisposed)
                            ShowMemberDetails(matched);
                    }
                    catch { }
                }
                break;
            case "OpenOrders":
                await ShowOrderListAsync();
                if (posApi is not null && !string.IsNullOrWhiteSpace(action.Payload))
                {
                    try
                    {
                        var page = await posApi.ListOrdersAsync(new PosOrderQuery(Search: action.Payload.Trim()), CancellationToken.None);
                        var matched = page.Orders.FirstOrDefault(o =>
                            o.Code.Equals(action.Payload.Trim(), StringComparison.OrdinalIgnoreCase))
                            ?? page.Orders.FirstOrDefault();
                        if (matched is not null && !IsDisposed)
                            await ReadOrderAsync(matched.Id, false);
                    }
                    catch { }
                }
                break;
            case "OpenShifts":
                navShifts.PerformClick();
                break;
            case "OpenShowtime":
                if (posApi is not null && int.TryParse(action.Payload, out int showtimeId))
                {
                    navTicketSales.PerformClick();
                    DateOnly today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(CinemaLocalTime.Offset).DateTime);
                    try
                    {
                        foreach (var day in new[] { today, today.AddDays(1), today.AddDays(2) })
                        {
                            var movies = await posApi.GetShowtimesAsync(day, CancellationToken.None);
                            foreach (var m in movies)
                            {
                                var st = m.Showtimes.FirstOrDefault(s => s.ShowtimeId == showtimeId);
                                if (st is not null)
                                {
                                    var selection = new ShowtimeSelectedEventArgs(
                                        m.MovieId, m.Title,
                                        new ShowtimeOption(st.ShowtimeId, st.StartsAt.DateTime, st.AuditoriumName, st.FormatCode, st.SeatsRemaining, st.TotalSeats),
                                        posApi.ResolvePosterUri(m.PosterUrl));
                                    await LoadSeatSelectionAsync(selection);
                                    return;
                                }
                            }
                        }
                    }
                    catch { }
                }
                break;
        }
    }
}
