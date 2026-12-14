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
        Dock = DockStyle.Top, Height = 130, TextAlign = ContentAlignment.MiddleCenter, Font = UiTheme.Body,
        BackColor = UiTheme.MainBg, ForeColor = UiTheme.TextMain
    };
    private readonly Button save = AdminUi.SaveButton();

    internal CinemaSettingsView(InternalAdminApiClient api) : base("Cấu hình rạp")
    {
        this.api = api;
        SaveShortcut = save;

        var info = AdminUi.Card("Thông tin rạp", DockStyle.Top, 200);
        var infoFields = AdminUi.FieldGrid();
        AdminUi.AddRow(infoFields, "Tên rạp", cinemaName);
        AdminUi.AddRow(infoFields, "Hotline in trên vé", hotline);
        AdminUi.AddRow(infoFields, "Địa chỉ", address);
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
        right.Controls.Add(save);

        Body.Controls.Add(left);
        Body.Controls.Add(AdminUi.Gap(DockStyle.Right));
        Body.Controls.Add(right);

        foreach (var box in new Control[] { cinemaName, hotline, address })
            box.TextChanged += (_, _) => UpdatePreview();
        save.Click += async (_, _) => await SaveAsync();
    }

    protected override async Task LoadDataAsync()
    {
        AdminCinemaSettings? settings = null;
        if (await RunAsync(async () => settings = await api.GetSettingsAsync(CancellationToken.None)) && settings is not null)
            Fill(settings);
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

    private void UpdatePreview() =>
        preview.Text = $"{cinemaName.Text}\n{address.Text}\nHotline: {(hotline.Text.Length > 0 ? hotline.Text : "—")}\nCảm ơn quý khách!";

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
        Fill(saved);
        AdminUi.Info(FindForm(), "Đã lưu cấu hình rạp.");
    }
}
