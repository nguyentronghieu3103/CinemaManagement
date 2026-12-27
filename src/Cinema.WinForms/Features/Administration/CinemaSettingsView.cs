using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>Cấu hình rạp: tên, địa chỉ, hotline in trên vé và giờ hoạt động, kèm xem trước mẫu vé in.</summary>
internal sealed class CinemaSettingsView : AdminView
{
    private readonly InternalAdminApiClient api;
    private readonly TextBox cinemaName = AdminUi.Text("Tên rạp", 120);
    private readonly TextBox hotline = AdminUi.Text("Hotline in trên vé", HotlineRules.MaxLength);
    private readonly TextBox address = AdminUi.Text("Địa chỉ", 250);
    private readonly DateTimePicker opens = AdminUi.TimePicker();
    private readonly DateTimePicker closes = AdminUi.TimePicker();
    private readonly Label errName = AdminUi.ErrorLabel();
    private readonly Label errHotline = AdminUi.ErrorLabel();
    private readonly Label errAddress = AdminUi.ErrorLabel();
    private readonly Label errHours = AdminUi.ErrorLabel();
    private readonly Label preview = new()
    {
        Dock = DockStyle.Top,
        Height = 130,
        TextAlign = ContentAlignment.MiddleCenter,
        Font = UiTheme.Body,
        BackColor = UiTheme.MainBg,
        ForeColor = UiTheme.TextMain
    };
    private readonly Button save = AdminUi.SaveButton();
    private readonly PictureBox logoPreview = new()
    {
        Dock = DockStyle.Top,
        Height = 110,
        SizeMode = PictureBoxSizeMode.Zoom,
        BackColor = UiTheme.MainBg
    };
    private readonly Label logoFile = new() { AutoSize = true, ForeColor = UiTheme.TextMuted, Font = UiTheme.Small, Margin = new Padding(8, 10, 0, 0), Text = "Chưa có logo" };
    private string? savedHotline;
    private byte[]? pendingLogo;
    private string pendingLogoName = "";

    /// <summary>Sau khi lưu: tên rạp và logo mới để khung Admin cập nhật thanh bên.</summary>
    internal event Action<string, Image?>? BrandingChanged;

    internal CinemaSettingsView(InternalAdminApiClient api) : base("Cấu hình rạp")
    {
        this.api = api;
        SaveShortcut = save;

        var info = AdminUi.Card("Thông tin rạp", DockStyle.Top, 285);
        var infoFields = AdminUi.FieldGrid();
        AdminUi.AddRow(infoFields, "Tên rạp *", WrapWithError(cinemaName, errName));
        AdminUi.AddRow(infoFields, "Hotline in trên vé", WrapWithError(hotline, errHotline));
        AdminUi.AddRow(infoFields, "Địa chỉ *", WrapWithError(address, errAddress));
        var chooseLogo = AdminUi.Sized(UiTheme.SecondaryButton("Chọn logo…"), 120);
        var logoRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 6, 0, 4), BackColor = Color.Transparent };
        logoRow.Controls.AddRange([chooseLogo, logoFile]);
        infoFields.Controls.Add(new Label { Text = "Logo rạp", AutoSize = true, ForeColor = UiTheme.TextMain, Font = UiTheme.Body, Margin = new Padding(0, 14, 12, 4) });
        infoFields.Controls.Add(logoRow);
        info.Controls.Add(infoFields);

        var hours = AdminUi.Card("Giờ hoạt động", DockStyle.Top, 175);
        var hourFields = AdminUi.FieldGrid();
        AdminUi.AddRow(hourFields, "Mở cửa", opens);
        AdminUi.AddRow(hourFields, "Đóng cửa", WrapWithError(closes, errHours), "(đóng sau 0:00 thì chọn giờ của ngày hôm sau)");
        hours.Controls.Add(hourFields);

        var left = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.MainBg };
        left.Controls.Add(hours);
        left.Controls.Add(AdminUi.Gap(DockStyle.Top));
        left.Controls.Add(info);

        var right = AdminUi.Card("Mẫu vé in", DockStyle.Right, 340);
        right.Controls.Add(preview);
        right.Controls.Add(logoPreview);
        right.Controls.Add(save);

        Body.Controls.Add(left);
        Body.Controls.Add(AdminUi.Splitter());
        Body.Controls.Add(right);

        cinemaName.TextChanged += (_, _) => { AdminUi.SetError(errName, null); UpdatePreview(); };
        hotline.TextChanged += (_, _) => { AdminUi.SetError(errHotline, null); UpdatePreview(); };
        errHotline.MaximumSize = new Size(360, 0);
        address.TextChanged += (_, _) => { AdminUi.SetError(errAddress, null); UpdatePreview(); };
        opens.ValueChanged += (_, _) => AdminUi.SetError(errHours, null);
        closes.ValueChanged += (_, _) => AdminUi.SetError(errHours, null);
        save.Click += async (_, _) => await SaveAsync();
        chooseLogo.Click += (_, _) => ChooseLogo();
    }

    protected override async Task LoadDataAsync()
    {
        AdminCinemaSettings? settings = null;
        if (await RunAsync(async () => settings = await api.GetSettingsAsync(CancellationToken.None)) && settings is not null)
            Fill(settings);
        byte[]? logo = null;
        if (await RunAsync(async () => logo = await api.GetLogoAsync(CancellationToken.None)) && logo is not null)
        {
            ShowLogo(logo);
            logoFile.Text = "Đang dùng logo đã tải lên";
        }
    }

    private void Fill(AdminCinemaSettings settings)
    {
        cinemaName.Text = settings.CinemaName;
        savedHotline = settings.Hotline;
        hotline.Text = settings.Hotline ?? "";
        address.Text = settings.Address;
        opens.Value = DateTime.Today.Add(settings.OpensAtLocal.ToTimeSpan());
        closes.Value = DateTime.Today.Add(settings.ClosesAtLocal.ToTimeSpan());
        UpdatePreview();
    }

    private void ChooseLogo()
    {
        using var dialog = new OpenFileDialog { Title = "Chọn logo rạp", Filter = "Ảnh PNG / JPG|*.png;*.jpg;*.jpeg" };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            return;
        var file = new System.IO.FileInfo(dialog.FileName);
        if (file.Length > 2 * 1024 * 1024)
        {
            AdminUi.Info(FindForm(), "Logo tối đa 2 MB.");
            return;
        }
        byte[] bytes = System.IO.File.ReadAllBytes(file.FullName);
        try
        {
            ShowLogo(bytes);
        }
        catch (ArgumentException)
        {
            AdminUi.Info(FindForm(), "File không phải ảnh hợp lệ.");
            return;
        }
        pendingLogo = bytes;
        pendingLogoName = file.Name;
        logoFile.Text = file.Name + " (chưa lưu)";
    }

    private void ShowLogo(byte[] bytes)
    {
        using var stream = new System.IO.MemoryStream(bytes);
        using var image = Image.FromStream(stream);
        var old = logoPreview.Image;
        logoPreview.Image = new Bitmap(image);
        old?.Dispose();
    }

    private static Panel WrapWithError(Control input, Label errorLabel)
    {
        var panel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = Padding.Empty,
            BackColor = Color.Transparent
        };
        input.Width = input is NumericUpDown or DateTimePicker ? 140 : 360;
        input.Margin = new Padding(0, 0, 0, 2);
        panel.Controls.Add(input);
        panel.Controls.Add(errorLabel);
        return panel;
    }

    private void UpdatePreview() =>
        preview.Text = $"{cinemaName.Text}\n{address.Text}\nHotline: {(hotline.Text.Length > 0 ? hotline.Text : "—")}\nCảm ơn quý khách!";

    private void InitializeComponent()
    {
        SuspendLayout();
        // 
        // CinemaSettingsView
        // 
        Name = "CinemaSettingsView";
        Size = new Size(1490, 605);
        ResumeLayout(false);

    }

    private async Task SaveAsync()
    {
        AdminUi.SetError(errName, null);
        AdminUi.SetError(errHotline, null);
        AdminUi.SetError(errAddress, null);
        AdminUi.SetError(errHours, null);
        bool valid = true;

        if (string.IsNullOrWhiteSpace(cinemaName.Text))
        {
            AdminUi.SetError(errName, "Vui lòng nhập tên rạp.");
            valid = false;
        }
        if (!HotlineRules.IsValid(hotline.Text, savedHotline))
        {
            AdminUi.SetError(errHotline, HotlineRules.ErrorMessage);
            valid = false;
        }
        if (string.IsNullOrWhiteSpace(address.Text))
        {
            AdminUi.SetError(errAddress, "Vui lòng nhập địa chỉ rạp.");
            valid = false;
        }
        var opensAt = TimeOnly.FromDateTime(opens.Value);
        var closesAt = TimeOnly.FromDateTime(closes.Value);
        if (opensAt == closesAt)
        {
            AdminUi.SetError(errHours, "Giờ mở cửa và đóng cửa phải khác nhau.");
            valid = false;
        }
        if (!valid)
            return;

        AdminCinemaSettings? saved = null;
        bool hoursChanged = false;
        bool ok = await RunAsync(async () =>
        {
            // Lấy bản mới nhất để không ghi đè các chính sách vừa được sửa ở màn hình Chính sách rạp.
            var latest = await api.GetSettingsAsync(CancellationToken.None);
            hoursChanged = (latest.OpensAtLocal, latest.ClosesAtLocal) !=
                (new TimeOnly(opensAt.Hour, opensAt.Minute), new TimeOnly(closesAt.Hour, closesAt.Minute));
            saved = await api.UpdateSettingsAsync(latest with
            {
                CinemaName = cinemaName.Text.Trim(),
                Address = address.Text.Trim(),
                Hotline = string.IsNullOrWhiteSpace(hotline.Text) ? null : hotline.Text.Trim(),
                OpensAtLocal = new TimeOnly(opensAt.Hour, opensAt.Minute),
                ClosesAtLocal = new TimeOnly(closesAt.Hour, closesAt.Minute)
            }, CancellationToken.None);
        });
        if (!ok || saved is null)
            return;
        if (pendingLogo is { } bytes && !await RunAsync(() => api.UploadLogoAsync(bytes, pendingLogoName, CancellationToken.None)))
            return;
        pendingLogo = null;
        Fill(saved);
        BrandingChanged?.Invoke(saved.CinemaName, logoPreview.Image is { } image ? new Bitmap(image) : null);
        AdminUi.Info(FindForm(), "Đã lưu cấu hình rạp.");
        if (hoursChanged)
            await WarnOutsideHoursAsync(new OperatingHours(saved.OpensAtLocal, saved.ClosesAtLocal));
    }

    /// <summary>Suất đã xếp ngoài giờ mới vẫn giữ nguyên, app chỉ liệt kê cho Admin biết.</summary>
    private async Task WarnOutsideHoursAsync(OperatingHours hours)
    {
        ManagerUpcomingShowtime[] showtimes = [];
        if (!await RunAsync(async () => showtimes = await api.GetShowtimesOutsideHoursAsync(CancellationToken.None)) || showtimes.Length == 0)
            return;
        using var modal = new ShowtimeListModal("Suất ngoài giờ hoạt động mới",
            $"Giờ hoạt động mới là {hours}. Có {showtimes.Length} suất sắp chiếu bắt đầu ngoài giờ này. " +
            "App không tự hủy; nếu rạp không chiếu nữa thì nhờ Quản lý hủy các suất này.", showtimes);
        modal.ShowDialog(FindForm());
    }
}
