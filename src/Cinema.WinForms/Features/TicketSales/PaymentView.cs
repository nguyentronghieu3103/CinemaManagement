using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.TicketSales;

public partial class PaymentView : UserControl
{
    private static readonly Color Accent = Color.FromArgb(37, 99, 235);
    private static readonly Color Ink = Color.FromArgb(15, 23, 42);
    private static readonly Color Muted = Color.FromArgb(100, 116, 139);
    private static readonly Color Warning = Color.FromArgb(146, 64, 14);
    private static readonly Color Success = Color.FromArgb(21, 128, 61);
    private static readonly Regex CashFormat = new(@"\A(?:[0-9]+|[0-9]{1,3}(?:\.[0-9]{3})+)\z");
    private PaymentOrder? order;
    private InternalPosApiClient? api;
    private PosMember? member;
    private PaymentMethod method;
    private bool confirmed;
    private bool busy;
    private bool polling;
    private bool qrMayBePending;
    private Guid? qrAttemptId;
    private Uri? checkoutUri;
    private bool recoverCash;
    private bool closed;
    private bool findingMember;
    private DateTimeOffset nextPoll;
    private string? qrNotice;
    private string? operatorName;
    private string? holdNotice;
    private readonly NumericUpDown pointsInput = new()
    {
        Increment = PosMemberPolicy.PointsPerDiscount, Width = 100, ThousandsSeparator = true,
        AccessibleName = "Điểm muốn dùng"
    };
    private readonly FlowLayoutPanel pointsRow = new()
    {
        Dock = DockStyle.Fill, Margin = new Padding(0), WrapContents = false, Visible = false
    };
    private readonly Label pointsSummary = new() { AutoSize = true, Margin = new Padding(6, 5, 0, 0) };
    private readonly Button cancelQr = UiTheme.DangerOutlineButton("Hủy mã QR, thu tiền mặt");
    private readonly CheckBox freeTicket = new() { Text = "Dùng quyền vé 2D", AutoSize = true };
    private readonly Panel pnlAiUpsell = new()
    {
        Dock = DockStyle.Bottom,
        BackColor = Color.FromArgb(239, 246, 255),
        Padding = new Padding(10, 7, 10, 7),
        Height = 52,
        Visible = false
    };
    private readonly Label lblAiUpsell = new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
        ForeColor = Color.FromArgb(30, 64, 175),
        TextAlign = ContentAlignment.MiddleLeft
    };

    public PaymentView()
    {
        InitializeComponent();
        pnlAiUpsell.Paint += (_, e) => ControlPaint.DrawBorder(e.Graphics, pnlAiUpsell.ClientRectangle, Color.FromArgb(191, 219, 254), ButtonBorderStyle.Solid);
        pnlAiUpsell.Controls.Add(lblAiUpsell);
        pnlOrder.Controls.Add(pnlAiUpsell);
        gridOrder.DefaultCellStyle.FormatProvider = AuditoriumSeat.MoneyCulture;
        cancelQr.Dock = DockStyle.Top;
        cancelQr.Height = 40;
        cancelQr.Margin = new Padding(0, 8, 0, 0);
        cancelQr.Visible = false;
        cancelQr.Click += async (_, _) => await CancelQrAsync();
        layoutQr.Controls.Add(cancelQr, 0, 3);
        layoutQr.SetColumnSpan(cancelQr, 2);
        pointsRow.Controls.Add(new Label { Text = "Dùng điểm", AutoSize = true, Margin = new Padding(0, 5, 6, 0) });
        pointsRow.Controls.Add(pointsInput);
        pointsRow.Controls.Add(pointsSummary);
        pointsRow.Controls.Add(freeTicket);
        layoutMember.RowCount = 4;
        layoutMember.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        layoutMember.Controls.Add(pointsRow, 0, 3);
        pointsInput.ValueChanged += (_, _) =>
        {
            if (order is { } current)
                orderBindingSource.DataSource = current.LinesWithPointDiscount(Discount);
            RefreshPayment();
        };
        freeTicket.CheckedChanged += (_, _) =>
        {
            UpdatePointsLimit();
            if (order is { } current)
                orderBindingSource.DataSource = current.LinesWithPointDiscount(Discount);
            RefreshPayment();
        };
    }

    internal event EventHandler? BackRequested;
    internal event Action<CompletedSale>? PaymentConfirmed;
    internal bool IsBusy => busy;
    /// <summary>Chỉ đang chờ khách trả qua QR. Lúc kiểm tra lại đơn tiền mặt thì mọi nút bị khóa nên vẫn phải mời đăng nhập lại.</summary>
    internal bool IsWaitingForQr => qrMayBePending && !recoverCash;
    private string HeldItem => order?.Selection.IsCounterSale == true ? "món" : "ghế";
    private long PointsToRedeem => (long)pointsInput.Value;
    private bool ValidPointAmount => PointsToRedeem % PosMemberPolicy.PointsPerDiscount == 0;
    private decimal FreeTicketDiscount => freeTicket.Checked && order?.Selection.Hold is { } hold
        ? hold.Seats.Max(seat => seat.ExpectedPrice) : 0;
    private decimal Discount => FreeTicketDiscount + (ValidPointAmount ? PosMemberPolicy.GetDiscount(PointsToRedeem) : 0);
    private decimal TotalDue => (order?.Total ?? 0) - Discount;

    internal void ShowFor(PaymentOrder paymentOrder, InternalPosApiClient? api, string? operatorName = null)
    {
        ClearDraft();
        order = paymentOrder;
        this.api = api;
        this.operatorName = operatorName;

        SeatSelectionContext selection = paymentOrder.Selection;
        ShowtimeOption showtime = selection.Showtime.Showtime;
        lblMovie.Text = selection.Showtime.MovieTitle;
        lblShowtime.Text = selection.IsCounterSale ? "Hóa đơn không có vé"
            : $"{SeatSelectionContext.RoomCaption(showtime.Room)}  ·  {showtime.Format}  ·  {showtime.StartsAt:dd/MM/yyyy HH:mm}";
        lblSeats.Text = selection.IsCounterSale ? string.Empty
            : $"Ghế {string.Join(", ", selection.Seats.Select(seat => seat.Code))}";
        orderBindingSource.DataSource = paymentOrder.Lines;
        gridOrder.AutoGenerateColumns = false;
        gridOrder.DataSource = orderBindingSource;
        lblTotal.Text = lblQrAmount.Text = AuditoriumSeat.FormatPrice(paymentOrder.Total);
        lblQrReference.Text = selection.Hold?.OrderCode ?? "—";
        SelectMethod(qr: false);
        UpdateHoldCountdown();
        _ = RefreshAiUpsellAsync();
    }

    private async Task RefreshAiUpsellAsync()
    {
        if (api is not { } client || order is not { } current)
        {
            pnlAiUpsell.Visible = false;
            return;
        }

        try
        {
            var seatTypes = current.Selection.Seats.Select(s => s.Type switch
            {
                SeatType.Couple => "Sweetbox",
                SeatType.Vip => "VIP",
                _ => "Standard"
            }).ToArray();
            int concessionCount = current.Selection.Hold?.Concessions?.Sum(c => c.Quantity) ?? 0;
            var req = new PosAiUpsellRequest(
                current.Selection.ShowtimeId,
                current.Selection.Seats.Count,
                seatTypes,
                concessionCount,
                current.Total,
                member?.Name,
                member?.Tier,
                member?.Points ?? 0,
                freeTicket.Visible);

            var res = await client.SuggestUpsellAiAsync(req, CancellationToken.None);
            if (IsDisposed || order != current)
                return;
            lblAiUpsell.Text = $"✨ Gợi ý thu ngân: {res.Tip}";
            pnlAiUpsell.Visible = !string.IsNullOrWhiteSpace(res.Tip);
        }
        catch
        {
            if (!IsDisposed && order == current)
                pnlAiUpsell.Visible = false;
        }
    }

    internal void ClearDraft()
    {
        order = null;
        api = null;
        holdNotice = null;
        qrNotice = null;
        qrMayBePending = recoverCash = closed = confirmed = false;
        operatorName = null;
        orderBindingSource.DataSource = null;
        txtPhone.Clear();
        ClearMember();
        txtCash.Clear();
        ClearQr();
        lblMovie.Text = lblShowtime.Text = lblSeats.Text = string.Empty;
        lblTotal.Text = lblCashBalance.Text = lblQrAmount.Text = lblQrReference.Text = "—";
        lblCountdown.Text = "Giữ ghế  —";
        lblCashStatus.Text = "Chưa có đơn hàng";
        pnlAiUpsell.Visible = false;
        SelectMethod(qr: false);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) =>
        HandleShortcut(keyData) || base.ProcessCmdKey(ref msg, keyData);

    internal bool HandleShortcut(Keys keyData)
    {
        if (!Visible || order is null)
        {
            return false;
        }

        switch (keyData)
        {
            case Keys.F1:
                btnCash.PerformClick();
                return true;
            case Keys.F2:
                btnQr.PerformClick();
                return true;
            case Keys.F12:
                if (method == PaymentMethod.Cash)
                    btnConfirm.PerformClick();
                return true;
            default:
                return false;
        }
    }

    private void SelectMethod(bool qr)
    {
        method = qr ? PaymentMethod.BankQr : PaymentMethod.Cash;
        layoutCash.Visible = !qr;
        layoutQr.Visible = qr;
        StyleMethod(btnCash, !qr);
        StyleMethod(btnQr, qr);
        RefreshPayment();
    }

    private static void StyleMethod(Button button, bool selected)
    {
        button.BackColor = selected ? Accent : Color.White;
        button.ForeColor = selected ? Color.White : Ink;
        button.FlatAppearance.BorderColor = selected ? Accent : Color.FromArgb(203, 213, 225);
        button.FlatAppearance.MouseOverBackColor = selected ? Color.FromArgb(29, 78, 216) : Color.FromArgb(239, 246, 255);
    }

    private void RefreshPayment()
    {
        bool hasTime = !closed && order?.Selection.Hold is { } hold && hold.ExpiresAtUtc > DateTimeOffset.UtcNow;
        bool validPoints = ValidPointAmount;
        bool canPay = validPoints && !confirmed && !busy && !recoverCash && hasTime && api is not null;
        bool cash = method == PaymentMethod.Cash;
        btnCash.Enabled = canPay;
        btnQr.Enabled = canPay && TotalDue >= 5_000 && (!qrMayBePending || picQr.Image is null);
        cancelQr.Visible = !cash && qrMayBePending && hasTime;
        cancelQr.Enabled = canPay;
        btnBack.Enabled = !busy && !recoverCash && (!qrMayBePending || !hasTime);
        txtPhone.ReadOnly = busy || qrMayBePending || recoverCash || confirmed;
        btnFindMember.Enabled = !txtPhone.ReadOnly && !findingMember && order is not null;
        pointsInput.Enabled = !txtPhone.ReadOnly && hasTime && pointsInput.Maximum > 0;
        freeTicket.Enabled = !txtPhone.ReadOnly && hasTime && member is { AvailableFreeTickets: > 0 } &&
            order?.Selection.Showtime.Showtime.Format == "2D";
        pointsSummary.Text = !validPoints ? "Dùng bội số 100" :
            Discount > 0 ? $"Giảm {AuditoriumSeat.FormatPrice(Discount)}" : "100 điểm = 10.000 đ";
        if (order is not null)
            lblTotal.Text = lblQrAmount.Text = AuditoriumSeat.FormatPrice(TotalDue);
        bool noCharge = order is not null && TotalDue == 0;
        txtCash.ReadOnly = !canPay || !cash || noCharge;
        btnCash100.Enabled = btnCash200.Enabled = btnCash500.Enabled = btnExactCash.Enabled = canPay && cash && !noCharge;
        bool valid = TryReadCash(out decimal tendered);
        decimal balance = noCharge ? 0 : tendered - TotalDue;
        bool enoughCash = noCharge || (valid && balance >= 0);
        lblCashStatus.Text = holdNotice ?? (order is null ? "Chưa có đơn hàng" :
            !hasTime ? $"Đã hết thời gian giữ {HeldItem}. Quay lại để kiểm tra đơn." :
            noCharge ? "Không cần thu tiền" :
            !valid ? "Tiền khách đưa phải là số nguyên VNĐ" :
            balance == 0 ? "Đã đưa đủ" : enoughCash ? "Tiền thừa trả khách" : "Còn thiếu");
        lblCashBalance.Text = order is not null && hasTime && (valid || noCharge)
            ? AuditoriumSeat.FormatPrice(Math.Abs(balance)) : "—";
        lblCashBalance.ForeColor = enoughCash ? Success : Warning;
        layoutCashBalance.BackColor = enoughCash ? Color.FromArgb(240, 253, 244) : Color.FromArgb(255, 251, 235);
        lblQrStatus.Text = qrNotice ?? (hasTime ? "Quét mã để mở VNPAY Sandbox." : $"Đã hết thời gian giữ {HeldItem}.");
        btnConfirm.Text = cash ? TotalDue == 0 ? "XÁC NHẬN ĐƠN" : "XÁC NHẬN ĐÃ THU TIỀN" : "MỞ TRANG VNPAY";
        btnConfirm.Enabled = canPay && (cash ? enoughCash && !qrMayBePending : checkoutUri is not null);
        btnConfirm.BackColor = btnConfirm.Enabled ? Accent : Color.FromArgb(226, 232, 240);
        btnConfirm.ForeColor = btnConfirm.Enabled ? Color.White : Muted;
        btnConfirm.FlatAppearance.BorderColor = btnConfirm.BackColor;
    }

    internal void UpdateHoldCountdown()
    {
        if (order?.Selection.Hold is not { } hold)
            return;

        var remaining = TimeSpan.FromSeconds(Math.Ceiling((hold.ExpiresAtUtc - DateTimeOffset.UtcNow).TotalSeconds));
        lblCountdown.Text = remaining > TimeSpan.Zero ? $"Giữ {HeldItem} {remaining:mm\\:ss}" : $"Hết hạn giữ {HeldItem}";
        if (remaining <= TimeSpan.Zero && !closed)
        {
            closed = true;
            ClearQr();
            qrNotice = $"Đã hết thời gian giữ {HeldItem}. Đang kiểm tra kết quả.";
            RefreshPayment();
        }
    }

    internal void ShowHoldNotice(string message)
    {
        holdNotice = message;
        RefreshPayment();
    }

    private async Task ConfirmPaymentAsync()
    {
        RefreshPayment();
        if (!btnConfirm.Enabled || api is not { } client || order is not { Selection.Hold: { } hold } current)
            return;

        TryReadCash(out decimal tendered);
        if (TotalDue == 0)
            tendered = 0;
        busy = true;
        holdNotice = "Đang chốt thanh toán…";
        RefreshPayment();
        try
        {
            var sale = await client.PayCashAsync(hold.OrderId,
                new(tendered, member?.MemberId, hold.Seats, PointsToRedeem, freeTicket.Checked), CancellationToken.None);
            Complete(current, sale);
        }
        catch (PosPaymentApiException ex)
        {
            holdNotice = ex.Message;
            if (ex.Code is "draft_unavailable" or "qr_pending" or "vnpay_pending")
                RecoverCash();
        }
        catch (Exception ex) when (IsRequestError(ex))
        {
            RecoverCash();
        }
        finally
        {
            busy = false;
            RefreshPayment();
        }
    }

    private void RecoverCash()
    {
        recoverCash = true;
        nextPoll = DateTimeOffset.MinValue;
        holdNotice = "Đang kiểm tra kết quả thanh toán…";
    }

    internal void Complete(PaymentOrder current, PosPaidSale sale)
    {
        if (confirmed || order != current)
            return;
        confirmed = true;
        qrMayBePending = recoverCash = false;
        var completed = new CompletedSale(current, sale, operatorName);
        ClearQr();
        RefreshPayment();
        PaymentConfirmed?.Invoke(completed);
    }

    internal void CompleteFromServer(PosPaidSale sale)
    {
        if (order is { } current)
            Complete(current, sale);
    }

    private async Task CreateQrAsync()
    {
        if (!btnQr.Enabled || api is not { } client || order?.Selection.Hold is not { } hold)
            return;

        busy = true;
        SelectMethod(qr: true);
        qrNotice = "Đang tạo mã QR…";
        bool wasPending = qrMayBePending;
        qrMayBePending = true;
        RefreshPayment();
        try
        {
            var result = await client.CreateVnpayQrAsync(hold.OrderId,
                new(member?.MemberId, hold.Seats, PointsToRedeem, freeTicket.Checked), CancellationToken.None);
            lblQrReference.Text = result.OrderCode;
            lblQrAmount.Text = AuditoriumSeat.FormatPrice(result.Amount);
            if (!closed)
            {
                ClearQr();
                qrAttemptId = result.AttemptId;
                if (!Uri.TryCreate(result.CheckoutUrl, UriKind.Absolute, out var uri) ||
                    uri.Scheme != Uri.UriSchemeHttps || uri.Host != "sandbox.vnpayment.vn")
                    throw new JsonException("Invalid VNPAY checkout URL.");
                checkoutUri = uri;
                picQr.Image = QrBitmap.Create(result.CheckoutUrl, 8);
                qrNotice = "Quét bằng camera để mở VNPAY. Bấm vào mã để phóng to.";
            }
            nextPoll = DateTimeOffset.MinValue;
        }
        catch (PosPaymentApiException ex)
        {
            qrMayBePending = wasPending || ex.Code is "draft_unavailable" or "vnpay_existing_payment";
            qrNotice = ex.Message;
        }
        catch (Exception ex) when (IsRequestError(ex))
        {
            qrNotice = "Chưa nhận được mã. Chọn lại QR để thử lại.";
        }
        finally
        {
            busy = false;
            RefreshPayment();
        }
    }

    private async Task SelectCashAsync()
    {
        if (!btnCash.Enabled)
            return;
        if (qrMayBePending && api is { } client && order is { Selection.Hold: { } hold } current)
        {
            busy = true;
            RefreshPayment();
            try
            {
                var status = await client.GetPaymentStatusAsync(hold.OrderId, CancellationToken.None);
                if (status.Sale is { } sale)
                {
                    Complete(current, sale);
                    return;
                }
                if (status.State is "VnpayWaiting" or "Review")
                {
                    qrNotice = status.State == "Review" ? "VNPAY cần đối soát. Chưa thu thêm tiền." :
                        "VNPAY đang chờ kết quả. Bấm Hủy mã QR nếu khách muốn trả tiền mặt.";
                    return;
                }
                qrMayBePending = false;
                ClearQr();
            }
            catch (Exception ex) when (IsRequestError(ex))
            {
                qrNotice = RequestMessage(ex);
                return;
            }
            finally
            {
                busy = false;
                RefreshPayment();
            }
        }
        holdNotice = null;
        SelectMethod(qr: false);
        txtCash.Focus();
    }

    private async Task CancelQrAsync()
    {
        if (!cancelQr.Enabled || api is not { } client || order is not { Selection.Hold: { } hold } current ||
            MessageBox.Show(this, $"Hủy mã QR để thu tiền mặt? {(HeldItem == "món" ? "Món" : "Ghế")} vẫn được giữ.\n\n" +
                "Hãy nhắc khách không trả bằng mã này nữa. Nếu khách vẫn trả thì khoản đó không được tính vào đơn này và chờ Quản lý hoàn.",
                "Hủy mã QR", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes ||
            order != current || !qrMayBePending || busy)
            return;

        busy = true;
        qrNotice = "Đang kiểm tra kết quả và hủy mã QR…";
        RefreshPayment();
        try
        {
            var status = await client.CancelVnpayQrAsync(hold.OrderId, qrAttemptId, CancellationToken.None);
            if (status.Sale is { } sale)
            {
                Complete(current, sale);
                return;
            }
            if (status.State is not ("Failed" or "Waiting"))
            {
                // Lần kiểm tra kế tiếp sẽ hiện đúng trạng thái cần đối soát hoặc hết hạn.
                nextPoll = DateTimeOffset.MinValue;
                return;
            }
            qrMayBePending = false;
            ClearQr();
            qrNotice = "Mã QR đã hủy.";
            holdNotice = null;
            SelectMethod(qr: false);
        }
        catch (Exception ex) when (IsRequestError(ex))
        {
            qrNotice = RequestMessage(ex);
        }
        finally
        {
            busy = false;
            RefreshPayment();
        }
        if (method == PaymentMethod.Cash)
            txtCash.Focus();
    }

    internal async Task PollPaymentAsync()
    {
        if (!Visible || busy || polling || (!qrMayBePending && !recoverCash) ||
            DateTimeOffset.UtcNow < nextPoll || api is not { } client ||
            order is not { Selection.Hold: { } hold } current)
            return;

        polling = true;
        var polledAttemptId = qrAttemptId;
        nextPoll = DateTimeOffset.UtcNow.AddSeconds(2);
        try
        {
            var status = await client.GetPaymentStatusAsync(hold.OrderId, CancellationToken.None);
            if (order != current || busy || !Visible || qrAttemptId != polledAttemptId)
                return;
            if (status.Sale is { } sale)
            {
                Complete(current, sale);
                return;
            }
            if (recoverCash)
            {
                recoverCash = false;
                holdNotice = status.State switch
                {
                    "Waiting" or "Failed" => "Đơn chưa chốt. Kiểm tra tiền đã nhận rồi thử lại.",
                    "VnpayWaiting" => "Đơn đang chờ kết quả VNPAY.",
                    _ => null
                };
                if (status.State == "VnpayWaiting")
                {
                    qrMayBePending = true;
                    SelectMethod(qr: true);
                }
            }
            if (status.State is "Expired" or "Cancelled" or "Review" or "Failed")
            {
                closed = status.State != "Failed";
                qrMayBePending &= status.State == "Expired";
                ClearQr();
                qrNotice = status.State switch
                {
                    "Expired" => $"Đã hết thời gian giữ {HeldItem}.",
                    "Review" => "VNPAY cần đối soát. Chưa thu thêm tiền.",
                    "Failed" => "VNPAY chưa thanh toán thành công. Có thể tạo mã QR mới hoặc chọn tiền mặt.",
                    _ => "Lượt thanh toán đã hủy."
                };
                if (status.State == "Review")
                    holdNotice = qrNotice;
            }
            else if (qrMayBePending && picQr.Image is not null)
            {
                qrNotice = "Đang chờ VNPAY xác nhận. Bấm vào mã để phóng to.";
            }
        }
        catch (Exception ex) when (IsRequestError(ex))
        {
            if (order == current && !busy && qrAttemptId == polledAttemptId)
            {
                string message = RequestMessage(ex, "Mất kết nối. Đang thử kiểm tra lại…");
                if (recoverCash)
                    holdNotice = message;
                else
                    qrNotice = message;
                // Hết phiên thì vẫn chờ tiếp; nhân viên bấm nút bất kỳ sẽ được mời đăng nhập lại.
                if (ex is HttpRequestException { StatusCode: HttpStatusCode.Forbidden })
                    qrMayBePending = recoverCash = false;
            }
        }
        finally
        {
            polling = false;
            RefreshPayment();
        }
    }

    private void ClearQr()
    {
        qrAttemptId = null;
        checkoutUri = null;
        var previous = picQr.Image;
        picQr.Image = null;
        previous?.Dispose();
    }

    private void OpenVnpay()
    {
        if (checkoutUri is not { } uri)
            return;
        try
        {
            using var browser = Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            qrNotice = "Chưa mở được trình duyệt. Hãy quét mã bằng điện thoại.";
            RefreshPayment();
        }
    }

    private void PicQr_Click(object? sender, EventArgs e)
    {
        if (checkoutUri is not { } uri)
            return;
        using var image = QrBitmap.Create(uri.AbsoluteUri, 6);
        using var preview = new Form
        {
            Text = "VNPAY Sandbox · Quét mã bằng camera",
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(480, 480),
            MinimizeBox = false,
            ShowInTaskbar = false
        };
        preview.Controls.Add(new PictureBox { Dock = DockStyle.Fill, Image = image, SizeMode = PictureBoxSizeMode.Zoom });
        preview.ShowDialog(this);
    }

    private static bool IsRequestError(Exception ex) =>
        ex is HttpRequestException or JsonException or OperationCanceledException or PosPaymentApiException;

    private static string RequestMessage(Exception ex, string fallback = "Chưa kết nối được. Vui lòng thử lại.") =>
        ex switch
        {
            PosPaymentApiException problem => problem.Message,
            HttpRequestException { StatusCode: HttpStatusCode.Unauthorized } => "Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.",
            HttpRequestException { StatusCode: HttpStatusCode.Forbidden } => "Tài khoản chưa được Quản lý cấp quyền cho chức năng này.",
            _ => fallback
        };

    private bool TryReadCash(out decimal value)
    {
        string input = txtCash.Text.Trim();
        value = 0;
        return input.Length == 0 || (CashFormat.IsMatch(input) &&
            decimal.TryParse(input, NumberStyles.AllowThousands, AuditoriumSeat.MoneyCulture, out value) &&
            value <= 9_999_999_999_999_999_999m);
    }

    private void SetCash(decimal value) => txtCash.Text = value.ToString("N0", AuditoriumSeat.MoneyCulture);

    private void ClearMember()
    {
        member = null;
        SetPointsRange();
        memberErrors.SetError(txtPhone, string.Empty);
        layoutMemberResult.Visible = false;
        lblMemberStatus.Visible = true;
        lblMemberStatus.Text = "Khách lẻ";
        lblMemberStatus.ForeColor = Muted;
    }

    private void SetPointsRange()
    {
        pointsInput.Value = 0;
        freeTicket.Checked = false;
        UpdatePointsLimit();
        pointsRow.Visible = member is not null;
        if (layoutMember.RowStyles.Count > 3)
            layoutMember.RowStyles[3].Height = member is null ? 0 : LogicalToDeviceUnits(32);
        layoutLeft.RowStyles[0].Height = LogicalToDeviceUnits(member is null ? 116 : 148);
        RefreshPayment();
    }

    private void UpdatePointsLimit()
    {
        pointsInput.Maximum = member is null || order is null ? 0 :
            PosMemberPolicy.MaxRedeemable(member.Points, order.TicketTotal - FreeTicketDiscount);
    }

    private string NormalizedPhone() => txtPhone.Text.Replace(" ", string.Empty, StringComparison.Ordinal).Trim();

    private void TxtPhone_Validating(object? sender, CancelEventArgs e)
    {
        string phone = NormalizedPhone();
        memberErrors.SetError(txtPhone, phone.Length > 0 && !ValidPhone(phone)
            ? "Nhập số điện thoại 10 chữ số, bắt đầu bằng 0." : string.Empty);
    }

    private static bool ValidPhone(string phone) => phone.Length == 10 && phone[0] == '0' && phone.All(char.IsAsciiDigit);

    private async Task FindMemberAsync()
    {
        if (findingMember || txtPhone.ReadOnly || api is not { } client || order is not { } current)
            return;
        ClearMember();
        string phone = NormalizedPhone();
        if (phone.Length == 0)
            return;
        if (!ValidPhone(phone))
        {
            lblMemberStatus.Text = "Nhập số điện thoại 10 chữ số, bắt đầu bằng 0.";
            memberErrors.SetError(txtPhone, lblMemberStatus.Text);
            lblMemberStatus.ForeColor = Warning;
            return;
        }

        findingMember = true;
        lblMemberStatus.Text = "Đang tìm thành viên…";
        RefreshPayment();
        try
        {
            var result = await client.FindMemberAsync(phone, CancellationToken.None);
            if (order != current || phone != NormalizedPhone() || txtPhone.ReadOnly)
                return;
            member = result;
            SetPointsRange();
            if (result is null)
            {
                lblMemberStatus.Text = "Không tìm thấy thành viên. Đơn sẽ bán cho khách lẻ.";
                return;
            }
            lblMemberName.Text = result.Name;
            lblMemberDetails.Text = $"{result.Code} · {result.Tier} · {result.Points.ToString("N0", AuditoriumSeat.MoneyCulture)} điểm";
            layoutMemberResult.Visible = true;
            lblMemberStatus.Visible = false;
            _ = RefreshAiUpsellAsync();
        }
        catch (Exception ex) when (IsRequestError(ex))
        {
            if (order == current && phone == NormalizedPhone())
                lblMemberStatus.Text = RequestMessage(ex);
        }
        finally
        {
            findingMember = false;
            RefreshPayment();
        }
    }

    private void TxtPhone_TextChanged(object? sender, EventArgs e) => ClearMember();

    private async void TxtPhone_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            await FindMemberAsync();
        }
    }

    private async void BtnFindMember_Click(object? sender, EventArgs e) => await FindMemberAsync();
    private void GridOrder_DataBindingComplete(object? sender, DataGridViewBindingCompleteEventArgs e) => gridOrder.ClearSelection();
    private async void BtnCash_Click(object? sender, EventArgs e) => await SelectCashAsync();
    private async void BtnQr_Click(object? sender, EventArgs e) => await CreateQrAsync();
    private void TxtCash_TextChanged(object? sender, EventArgs e)
    {
        if (!busy && !recoverCash)
            holdNotice = null;
        RefreshPayment();
    }

    private void TxtCash_Leave(object? sender, EventArgs e)
    {
        if (txtCash.TextLength > 0 && TryReadCash(out decimal value))
        {
            SetCash(value);
        }
    }

    private void BtnCash100_Click(object? sender, EventArgs e) => SetCash(100_000m);
    private void BtnCash200_Click(object? sender, EventArgs e) => SetCash(200_000m);
    private void BtnCash500_Click(object? sender, EventArgs e) => SetCash(500_000m);
    private void BtnExactCash_Click(object? sender, EventArgs e) => SetCash(TotalDue);
    private void BtnBack_Click(object? sender, EventArgs e) => BackRequested?.Invoke(this, EventArgs.Empty);
    private async void BtnConfirm_Click(object? sender, EventArgs e)
    {
        if (method == PaymentMethod.Cash)
            await ConfirmPaymentAsync();
        else
            OpenVnpay();
    }

    private void layoutPage_Paint(object sender, PaintEventArgs e)
    {

    }
}

internal sealed record PaymentOrderLine(string Description, int Quantity, decimal UnitPrice)
{
    public decimal Amount => Quantity * UnitPrice;
}

internal sealed class PaymentOrder(SeatSelectionContext selection, IEnumerable<PaymentOrderLine> concessions)
{
    internal SeatSelectionContext Selection { get; } = selection;

    internal IReadOnlyList<PaymentOrderLine> Lines { get; } = selection.Seats
        .GroupBy(seat => (seat.TypeName, Price: selection.Hold?.Seats.FirstOrDefault(quote => quote.SeatId == seat.Id)
            ?.ExpectedPrice ?? seat.Price))
        .Select(group => new PaymentOrderLine($"Vé {group.Key.TypeName}", group.Count(), group.Key.Price))
        .Concat(concessions)
        .ToArray();

    internal decimal Total => Lines.Sum(line => line.Amount);
    internal decimal TicketTotal => Selection.TicketSubtotal;

    internal IReadOnlyList<PaymentOrderLine> LinesWithPointDiscount(decimal discount) =>
        discount > 0 ? [.. Lines, new PaymentOrderLine("Ưu đãi thành viên", 1, -discount)] : Lines;
}
