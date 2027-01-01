using System.Drawing;
using System.Windows.Forms;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Settings;

/// <summary>Cấu hình rạp: tên, địa chỉ, hotline in trên vé và giờ hoạt động, kèm xem trước mẫu vé in.</summary>
internal sealed partial class CinemaSettingsView : ManagerView
{
    private readonly InternalManagerApiClient api;
    private string? savedHotline;
    private byte[]? pendingLogo;
    private string pendingLogoName = "";

    /// <summary>Sau khi lưu: tên rạp và logo mới để cửa sổ chính cập nhật thanh bên.</summary>
    internal event Action<string, Image?>? BrandingChanged;

    internal CinemaSettingsView(InternalManagerApiClient api)
    {
        InitializeComponent();
        this.api = api;
        SaveShortcut = save;
        FormUi.DrawBorders(infoCard, hoursCard, ticketCard);
        hotline.MaxLength = HotlineRules.MaxLength;

        cinemaName.TextChanged += (_, _) => { FormUi.SetError(errName, null); UpdatePreview(); };
        hotline.TextChanged += (_, _) => { FormUi.SetError(errHotline, null); UpdatePreview(); };
        address.TextChanged += (_, _) => { FormUi.SetError(errAddress, null); UpdatePreview(); };
        opens.ValueChanged += (_, _) => FormUi.SetError(errHours, null);
        closes.ValueChanged += (_, _) => FormUi.SetError(errHours, null);
        save.Click += async (_, _) => await SaveAsync();
        chooseLogo.Click += (_, _) => ChooseLogo();
    }

    protected override async Task LoadDataAsync()
    {
        ManagerCinemaSettings? settings = null;
        if (await RunAsync(async () => settings = await api.GetSettingsAsync(CancellationToken.None)) && settings is not null)
            Fill(settings);
        byte[]? logo = null;
        if (await RunAsync(async () => logo = await api.GetLogoAsync(CancellationToken.None)) && logo is not null)
        {
            ShowLogo(logo);
            logoFile.Text = "Đang dùng logo đã tải lên";
        }
    }

    private void Fill(ManagerCinemaSettings settings)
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
            FormUi.Info(FindForm(), "Logo tối đa 2 MB.");
            return;
        }
        byte[] bytes = System.IO.File.ReadAllBytes(file.FullName);
        try
        {
            ShowLogo(bytes);
        }
        catch (ArgumentException)
        {
            FormUi.Info(FindForm(), "File không phải ảnh hợp lệ.");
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

    private async Task SaveAsync()
    {
        FormUi.SetError(errName, null);
        FormUi.SetError(errHotline, null);
        FormUi.SetError(errAddress, null);
        FormUi.SetError(errHours, null);
        bool valid = true;

        if (string.IsNullOrWhiteSpace(cinemaName.Text))
        {
            FormUi.SetError(errName, "Vui lòng nhập tên rạp.");
            valid = false;
        }
        if (!HotlineRules.IsValid(hotline.Text, savedHotline))
        {
            FormUi.SetError(errHotline, HotlineRules.ErrorMessage);
            valid = false;
        }
        if (string.IsNullOrWhiteSpace(address.Text))
        {
            FormUi.SetError(errAddress, "Vui lòng nhập địa chỉ rạp.");
            valid = false;
        }
        var opensAt = TimeOnly.FromDateTime(opens.Value);
        var closesAt = TimeOnly.FromDateTime(closes.Value);
        if (opensAt == closesAt)
        {
            FormUi.SetError(errHours, "Giờ mở cửa và đóng cửa phải khác nhau.");
            valid = false;
        }
        if (!valid)
            return;

        ManagerCinemaSettings? saved = null;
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
        FormUi.Info(FindForm(), "Đã lưu cấu hình rạp.");
        if (hoursChanged)
            await WarnOutsideHoursAsync(new OperatingHours(saved.OpensAtLocal, saved.ClosesAtLocal));
    }

    /// <summary>Suất đã xếp ngoài giờ mới vẫn giữ nguyên, app chỉ liệt kê để biết.</summary>
    private async Task WarnOutsideHoursAsync(OperatingHours hours)
    {
        ManagerUpcomingShowtime[] showtimes = [];
        if (!await RunAsync(async () => showtimes = await api.GetShowtimesOutsideHoursAsync(CancellationToken.None)) || showtimes.Length == 0)
            return;
        using var modal = new ShowtimeListModal("Suất ngoài giờ hoạt động mới",
            $"Giờ hoạt động mới là {hours}. Có {showtimes.Length} suất sắp chiếu bắt đầu ngoài giờ này. " +
            "App không tự hủy; nếu rạp không chiếu nữa thì hãy hủy các suất này ở mục Lịch chiếu.", showtimes);
        modal.ShowDialog(FindForm());
    }
}
