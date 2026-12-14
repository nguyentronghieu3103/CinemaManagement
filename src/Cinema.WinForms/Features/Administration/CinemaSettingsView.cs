using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>Cấu hình rạp: tên, địa chỉ, hotline in trên vé và giờ hoạt động, kèm xem trước mẫu vé in.</summary>
internal sealed class CinemaSettingsView : AdminView
{
    private readonly InternalAdminApiClient api;
    private readonly TextBox cinemaName = AdminUi.Text("Tên rạp", 120);
    private readonly TextBox hotline = AdminUi.Text("Hotline in trên vé", 24);
    private readonly TextBox address = AdminUi.Text("Địa chỉ", 250);
    private readonly DateTimePicker opens = AdminUi.TimePicker();
    private readonly DateTimePicker closes = AdminUi.TimePicker();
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
    private byte[]? pendingLogo;
    private string pendingLogoName = "";

    /// <summary>Sau khi lưu: tên rạp và logo mới để khung Admin cập nhật thanh bên.</summary>
    internal event Action<string, Image?>? BrandingChanged;

    internal CinemaSettingsView(InternalAdminApiClient api) : base("Cấu hình rạp")
    {
        this.api = api;
        SaveShortcut = save;

        var info = AdminUi.Card("Thông tin rạp", DockStyle.Top, 245);
        var infoFields = AdminUi.FieldGrid();
        AdminUi.AddRow(infoFields, "Tên rạp", cinemaName);
        AdminUi.AddRow(infoFields, "Hotline in trên vé", hotline);
        AdminUi.AddRow(infoFields, "Địa chỉ", address);
        var chooseLogo = AdminUi.Sized(UiTheme.SecondaryButton("Chọn logo…"), 120);
        var logoRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 6, 0, 4), BackColor = Color.Transparent };
        logoRow.Controls.AddRange([chooseLogo, logoFile]);
        infoFields.Controls.Add(new Label { Text = "Logo rạp", AutoSize = true, ForeColor = UiTheme.TextMain, Font = UiTheme.Body, Margin = new Padding(0, 14, 12, 4) });
        infoFields.Controls.Add(logoRow);
        info.Controls.Add(infoFields);

        var hours = AdminUi.Card("Giờ hoạt động", DockStyle.Top, 150);
        var hourFields = AdminUi.FieldGrid();
        AdminUi.AddRow(hourFields, "Mở cửa", opens);
        AdminUi.AddRow(hourFields, "Đóng cửa", closes, "(đóng sau 0:00 thì chọn giờ của ngày hôm sau)");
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

        foreach (var box in new Control[] { cinemaName, hotline, address })
            box.TextChanged += (_, _) => UpdatePreview();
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
        if (string.IsNullOrWhiteSpace(cinemaName.Text) || string.IsNullOrWhiteSpace(address.Text))
        {
            AdminUi.Info(FindForm(), "Tên rạp và địa chỉ không được để trống.");
            return;
        }
        var opensAt = TimeOnly.FromDateTime(opens.Value);
        var closesAt = TimeOnly.FromDateTime(closes.Value);
        if (opensAt == closesAt)
        {
            AdminUi.Info(FindForm(), "Giờ mở cửa và đóng cửa phải khác nhau.");
            return;
        }

        AdminCinemaSettings? saved = null;
        bool ok = await RunAsync(async () =>
        {
            // Lấy bản mới nhất để không ghi đè các chính sách vừa được sửa ở màn hình Chính sách rạp.
            var latest = await api.GetSettingsAsync(CancellationToken.None);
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
    }
}
