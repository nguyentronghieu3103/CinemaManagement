using System.Drawing;
using System.Globalization;
using System.Text.Json;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>Nhật ký hoạt động (audit log): ai đã làm gì, trên đối tượng nào, lúc nào.</summary>
internal sealed class AuditLogView : AdminView
{
    private const int PageSize = 50;

    private static readonly (string Code, string Label)[] KnownActions =
    [
        ("ShowtimeCreated", "Tạo suất chiếu"),
        ("ShowtimePriceChanged", "Đổi giá vé"),
        ("ShowtimeOnSale", "Mở bán suất chiếu"),
        ("ShowtimeSalesClosed", "Dừng bán suất chiếu"),
        ("ShowtimeCancelled", "Hủy suất chưa có vé"),
        ("ShowtimeDisrupted", "Hủy suất và hoàn tiền"),
        ("MovieStopped", "Ngừng chiếu phim"),
        ("MovieResumed", "Chiếu lại phim"),
        ("AccountCreated", "Tạo tài khoản"),
        ("AccountUpdated", "Sửa tài khoản"),
        ("AccountEnabled", "Mở khóa tài khoản"),
        ("AccountDisabled", "Khóa tài khoản"),
        ("AccountDeleted", "Xóa tài khoản"),
        ("PasswordReset", "Đặt lại mật khẩu"),
        ("PermissionsUpdated", "Cập nhật phân quyền"),
        ("ManagerApprovalsGranted", "Cấp quyền duyệt cho Quản lý"),
        ("SettingsUpdated", "Sửa cấu hình rạp"),
        ("MovieCreated", "Thêm phim"),
        ("MovieUpdated", "Sửa thông tin phim"),
        ("MovieLicenseUpdated", "Cập nhật cấp phép phim"),
        ("MovieDeleted", "Xóa phim"),
        ("DistributorCreated", "Thêm nhà phát hành"),
        ("DistributorUpdated", "Sửa nhà phát hành"),
        ("DistributorDeleted", "Xóa nhà phát hành"),
        ("AuditoriumCreated", "Thêm phòng chiếu"),
        ("AuditoriumUpdated", "Sửa phòng chiếu"),
        ("AuditoriumDeleted", "Xóa phòng chiếu"),
        ("ShiftOpened", "Mở ca"),
        ("ShiftOpeningCashChanged", "Sửa quỹ đầu ca"),
        ("ShiftClosed", "Bàn giao ca"),
        ("ShiftResubmitted", "Bàn giao lại sau khi đếm lại quỹ"),
        ("ShiftReconciled", "Duyệt ca"),
        ("ShiftRecountRequested", "Yêu cầu đếm lại quỹ"),
        ("ShiftClosedOnBehalf", "Đóng ca hộ"),
        ("SoldSeatsLocked", "Khóa ghế đã bán"),
        ("MissingRefundsCreated", "Bổ sung khoản hoàn còn thiếu"),
        ("PosQrCancelled", "Hủy mã QR tại quầy"),
        ("WebPaymentCancelled", "Khách hủy đơn chờ thanh toán"),
        ("TicketCheckInUndone", "Hoàn tác vé qua cổng"),
        ("VnpayReconciled", "Đối soát VNPAY"),
        ("LegacyPaymentVerified", "Đơn Web cũ: xác nhận đã thu"),
        ("LegacyPaymentRejected", "Đơn Web cũ: xác nhận chưa thu"),
        ("MemberUpdated", "Sửa hồ sơ thành viên"),
        ("MemberBirthDateUpdated", "Sửa ngày sinh thành viên"),
        ("MemberGenderUpdated", "Sửa giới tính thành viên"),
        ("MemberReactivated", "Mở lại hồ sơ thành viên"),
        ("DataCleanup", "Dọn dữ liệu rác"),
        ("DatabaseBackedUp", "Sao lưu CSDL"),
        ("DatabaseRestored", "Phục hồi CSDL"),
        ("BackupFileDeleted", "Xóa file sao lưu")
    ];

    private static readonly Dictionary<string, string> EntityLabels = new()
    {
        ["Showtime"] = "Suất chiếu", ["Movie"] = "Phim", ["Distributor"] = "Nhà phát hành", ["Auditorium"] = "Phòng chiếu",
        ["UserAccount"] = "Tài khoản", ["Role"] = "Vai trò", ["CinemaSettings"] = "Cấu hình rạp", ["Shift"] = "Ca",
        ["Member"] = "Thành viên", ["Order"] = "Đơn hàng", ["Ticket"] = "Vé", ["VnpayPayment"] = "Giao dịch VNPAY",
        ["RefundRequest"] = "Khoản hoàn", ["Database"] = "Dữ liệu"
    };

    // Tên các trường trong phần chi tiết của những thao tác không ghi dạng trước/sau.
    private static readonly Dictionary<string, string> FieldLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["showtime"] = "Suất", ["reason"] = "Lý do", ["orderIds"] = "Mã số hóa đơn", ["orderCode"] = "Đơn hàng", ["total"] = "Tổng tiền",
        ["title"] = "Phim", ["name"] = "Tên", ["auditoriumName"] = "Tên phòng", ["rows"] = "Số hàng", ["columns"] = "Số cột",
        ["seats"] = "Ghế", ["from"] = "Từ", ["to"] = "Thành", ["movies"] = "Số phim", ["note"] = "Ghi chú",
        ["reference"] = "Mã đối soát", ["previousReference"] = "Mã cũ", ["refunded"] = "Đã hoàn tiền", ["changed"] = "Đã đổi",
        ["memberCode"] = "Mã thành viên", ["terminal"] = "Quầy", ["label"] = "Ca", ["openingCash"] = "Tiền đầu ca",
        ["expected"] = "Tiền phải có", ["counted"] = "Tiền đếm được", ["difference"] = "Chênh lệch", ["shiftCode"] = "Mã ca",
        ["wasOpen"] = "Ca đang mở", ["counts"] = "Số tờ theo mệnh giá", ["previous"] = "Trước đó", ["cashCounted"] = "Tiền đếm được",
        ["closingNote"] = "Ghi chú bàn giao", ["reviewNote"] = "Ghi chú duyệt", ["denomination"] = "Mệnh giá", ["quantity"] = "Số lượng",
        ["releasedSeatHolds"] = "Ghế được nhả", ["cancelledStaleOrders"] = "Đơn treo đã hủy", ["path"] = "Tệp", ["filePath"] = "Tệp",
        ["finishedAt"] = "Sao lưu lúc", ["safetyBackup"] = "Bản sao lưu trước phục hồi", ["licenseStart"] = "Bản quyền từ",
        ["licenseEnd"] = "Bản quyền đến", ["checkedInAt"] = "Đã xác nhận lúc"
    };

    private readonly InternalAdminApiClient api;
    private readonly TextBox user = new() { Width = 190, MaxLength = 100, PlaceholderText = "Tên hoặc tài khoản", Margin = new Padding(0, 6, 8, 0) };
    private readonly DateTimePicker from = AdminUi.OptionalDate();
    private readonly DateTimePicker to = AdminUi.OptionalDate();
    private readonly ComboBox action = ManagerUi.FilterBox(230, ["Mọi hành động", .. KnownActions.Select(a => a.Label)]);
    private readonly DataGridView grid = AdminUi.Grid(("time", "Giờ", 80), ("actor", "Người dùng", 70),
        ("action", "Hành động", 90), ("entity", "Đối tượng", 120));
    private readonly Label pageLabel = new() { AutoSize = true, ForeColor = UiTheme.TextMuted, Margin = new Padding(8, 10, 8, 0) };
    private readonly Button prev = AdminUi.Sized(UiTheme.SecondaryButton("‹"), 40);
    private readonly Button next = AdminUi.Sized(UiTheme.SecondaryButton("›"), 40);
    private readonly Label actorValue = Value();
    private readonly Label actionValue = Value();
    private readonly Label entityValue = Value();
    private readonly Label timeValue = Value();
    private readonly TextBox details = new()
    {
        Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Top, Height = 260,
        Font = UiTheme.Body, BackColor = UiTheme.MainBg, BorderStyle = BorderStyle.None
    };
    private readonly Label refreshStatus = new() { AutoSize = true, ForeColor = UiTheme.TextMuted, Font = UiTheme.Small, Margin = new Padding(8, 10, 0, 0) };
    private int page = 1;
    private int totalPages = 1;

    internal AuditLogView(InternalAdminApiClient api) : base("Nhật ký hoạt động (Audit log)")
    {
        this.api = api;

        var list = AdminUi.Card();
        var toolbar = AdminUi.Toolbar();
        action.Margin = new Padding(0, 4, 8, 0);
        var filter = AdminUi.Sized(UiTheme.PrimaryButton("Lọc"), 70);
        var refresh = AdminUi.Sized(UiTheme.SecondaryButton("Làm mới"), 95);
        toolbar.Controls.AddRange([action, user, filter, refresh]);
        var dates = AdminUi.Toolbar();
        foreach (var picker in new[] { from, to })
        {
            picker.Width = 140;
            picker.Margin = new Padding(0, 6, 12, 0);
        }
        dates.Controls.AddRange([DateLabel("Từ ngày"), from, DateLabel("Đến ngày"), to, refreshStatus]);
        action.MaxDropDownItems = 20;
        var pager = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 6, 0, 0) };
        pager.Controls.AddRange([next, pageLabel, prev]);
        list.Controls.Add(grid);
        list.Controls.Add(pager);
        list.Controls.Add(dates);
        list.Controls.Add(toolbar);

        var detail = AdminUi.Card("Chi tiết thao tác", DockStyle.Right, 340);
        var fields = AdminUi.FieldStack();
        AdminUi.AddField(fields, "Người thực hiện", actorValue);
        AdminUi.AddField(fields, "Hành động", actionValue);
        AdminUi.AddField(fields, "Đối tượng", entityValue);
        AdminUi.AddField(fields, "Thời gian", timeValue);
        AdminUi.AddField(fields, "Dữ liệu chi tiết", details);
        detail.Controls.Add(fields);

        Body.Controls.Add(list);
        Body.Controls.Add(AdminUi.Splitter());
        Body.Controls.Add(detail);

        filter.Click += async (_, _) => { page = 1; await ReloadAsync(); };
        user.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter)
                return;
            e.SuppressKeyPress = true;
            page = 1;
            await ReloadAsync();
        };
        refresh.Click += async (_, _) => await ReloadAsync();
        prev.Click += async (_, _) => { if (page > 1) { page--; await ReloadAsync(); } };
        next.Click += async (_, _) => { if (page < totalPages) { page++; await ReloadAsync(); } };
        grid.SelectionChanged += (_, _) => ShowSelected();
    }

    protected override Task LoadDataAsync() => ReloadAsync();

    private async Task ReloadAsync()
    {
        string? code = action.SelectedIndex > 0 ? KnownActions[action.SelectedIndex - 1].Code : null;
        AdminAuditPage? result = null;
        if (!await RunAsync(async () => result = await api.GetAuditAsync(code, AdminUi.DateValue(from), AdminUi.DateValue(to),
                user.Text.Trim(), page, PageSize, CancellationToken.None)) || result is null)
            return;

        totalPages = Math.Max(1, (int)Math.Ceiling(result.Total / (double)PageSize));
        pageLabel.Text = $"Trang {page}/{totalPages} · {result.Total} thao tác";
        refreshStatus.Text = $"Đã cập nhật lúc {DateTime.Now:HH:mm:ss}";
        prev.Enabled = page > 1;
        next.Enabled = page < totalPages;

        grid.Rows.Clear();
        foreach (var row in result.Items)
        {
            int index = grid.Rows.Add(AdminUi.LocalTime(row.OccurredAt), row.ActorName ?? row.Actor ?? "(hệ thống)",
                ActionLabel(row.Action), EntityText(row));
            grid.Rows[index].Tag = row;
        }
        if (grid.Rows.Count == 0)
        {
            foreach (var label in new[] { actorValue, actionValue, entityValue, timeValue })
                label.Text = "—";
            details.Text = "";
            return;
        }
        grid.ClearSelection();
        grid.Rows[0].Selected = true;
        grid.CurrentCell = grid.Rows[0].Cells[0];
        ShowSelected();
    }

    private void ShowSelected()
    {
        if (grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Tag is not AdminAuditRow row)
            return;
        actorValue.Text = row.Actor is null ? "(hệ thống)" : $"{row.ActorName} ({row.Actor})";
        actionValue.Text = ActionLabel(row.Action);
        entityValue.Text = EntityText(row);
        timeValue.Text = row.OccurredAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss");
        details.Text = DetailText(row.Details);
    }

    private static string ActionLabel(string code) =>
        KnownActions.FirstOrDefault(a => a.Code == code).Label ?? code;

    private static string EntityText(AdminAuditRow row) => EntityLabels.GetValueOrDefault(row.EntityType, row.EntityType) + " · " +
        row.EntityType switch
        {
            "Showtime" => "SC-" + row.EntityKey,
            "Role" => AdminUi.RoleLabel(row.EntityKey),
            _ => row.EntityKey
        };

    /// <summary>Đổi phần chi tiết (JSON) thành các dòng tiếng Việt; mục có giá trị trước/sau thì ghi "trước → sau".</summary>
    private static string DetailText(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return "(không có)";
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return json;
            var lines = new List<string>();
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Name != "changes")
                {
                    lines.Add($"{FieldLabels.GetValueOrDefault(property.Name, property.Name)}: {ValueText(property.Value)}");
                    continue;
                }
                if (property.Value.GetArrayLength() == 0)
                    lines.Add("Không có giá trị nào thay đổi.");
                foreach (var change in property.Value.EnumerateArray())
                    lines.Add($"{change.GetProperty("field").GetString()}: {ValueText(change.GetProperty("before"))} → {ValueText(change.GetProperty("after"))}");
            }
            return string.Join(Environment.NewLine, lines);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return json;
        }
    }

    private static string ValueText(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => "(trống)",
        JsonValueKind.True => "Có",
        JsonValueKind.False => "Không",
        JsonValueKind.Number => value.GetDecimal().ToString("#,##0.##", CultureInfo.GetCultureInfo("vi-VN")),
        JsonValueKind.Array => string.Join(", ", value.EnumerateArray().Select(ValueText)),
        JsonValueKind.Object => string.Join(", ", value.EnumerateObject()
            .Select(property => $"{FieldLabels.GetValueOrDefault(property.Name, property.Name)} {ValueText(property.Value)}")),
        _ => value.GetString() is { Length: > 0 } text ? text : "(trống)"
    };

    private static Label DateLabel(string text) =>
        new() { Text = text, AutoSize = true, ForeColor = UiTheme.TextMuted, Margin = new Padding(0, 10, 6, 0) };

    private static Label Value() => new() { AutoSize = true, Font = UiTheme.H3, ForeColor = UiTheme.TextMain, Text = "—" };
}
