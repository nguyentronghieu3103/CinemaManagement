using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Administration;

/// <summary>Chính sách rạp: hoàn trả vé và quy định giờ giấc (giữ ghế, ngừng bán, soát vé).</summary>
internal sealed class CinemaPolicyView : AdminView
{
    private readonly InternalAdminApiClient api;
    private readonly NumericUpDown refundCutoff = AdminUi.Number(0, 10080);
    private readonly NumericUpDown refundFee = AdminUi.Number(0, 10_000_000, 1000);
    private readonly NumericUpDown seatHold = AdminUi.Number(1, 120);
    private readonly NumericUpDown salesCutoff = AdminUi.Number(0, 600);
    private readonly NumericUpDown gateOpens = AdminUi.Number(0, 600);
    private readonly NumericUpDown gateCloses = AdminUi.Number(0, 600);
    private readonly CheckBox closeGateEarly = new()
    {
        Text = "Dùng giới hạn theo phút",
        AutoSize = true,
        Font = UiTheme.Body
    };
    private readonly Label summary = new()
    {
        Dock = DockStyle.Top, Height = 150, Padding = new Padding(10), Font = new Font("Consolas", 9F),
        BackColor = UiTheme.MainBg, ForeColor = UiTheme.TextMain
    };
    private readonly Button save = AdminUi.SaveButton();

    internal CinemaPolicyView(InternalAdminApiClient api) : base("Chính sách rạp")
    {
        this.api = api;
        SaveShortcut = save;

        var refund = AdminUi.Card("Hoàn trả vé", DockStyle.Top, 150);
        var refundFields = AdminUi.FieldGrid();
        AdminUi.AddRow(refundFields, "Được hoàn trước giờ chiếu", refundCutoff, "phút");
        AdminUi.AddRow(refundFields, "Phí hoàn vé cố định", refundFee, "đồng / vé");
        refund.Controls.Add(refundFields);

        var timing = AdminUi.Card("Quy định giờ giấc", DockStyle.Top, 275);
        var timingFields = AdminUi.FieldGrid();
        AdminUi.AddRow(timingFields, "Giữ ghế khi thanh toán", seatHold, "phút");
        AdminUi.AddRow(timingFields, "Ngừng bán vé trước giờ chiếu", salesCutoff, "phút");
        AdminUi.AddRow(timingFields, "Mở soát vé (check-in) sớm", gateOpens, "phút trước giờ chiếu");
        AdminUi.AddRow(timingFields, "Đóng cổng sớm", closeGateEarly);
        AdminUi.AddRow(timingFields, "Giới hạn vào rạp", gateCloses, "phút sau khi phim bắt đầu");
        timing.Controls.Add(timingFields);

        var left = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.MainBg };
        left.Controls.Add(timing);
        left.Controls.Add(AdminUi.Gap(DockStyle.Top));
        left.Controls.Add(refund);

        var right = AdminUi.Card("Chính sách hiển thị cho khách", DockStyle.Right, 340);
        right.Controls.Add(summary);
        right.Controls.Add(save);

        Body.Controls.Add(left);
        Body.Controls.Add(AdminUi.Splitter());
        Body.Controls.Add(right);

        foreach (var box in new[] { refundCutoff, refundFee, seatHold, salesCutoff, gateOpens, gateCloses })
            box.ValueChanged += (_, _) => UpdateSummary();
        closeGateEarly.CheckedChanged += (_, _) => UpdateSummary();
        save.Click += async (_, _) => await SaveAsync();
        UpdateSummary();
    }

    protected override async Task LoadDataAsync()
    {
        AdminCinemaSettings? settings = null;
        if (await RunAsync(async () => settings = await api.GetSettingsAsync(CancellationToken.None)) && settings is not null)
            Fill(settings);
    }

    private void Fill(AdminCinemaSettings s)
    {
        refundCutoff.Value = Clamp(refundCutoff, s.RefundCutoffMinutes);
        refundFee.Value = Clamp(refundFee, s.FixedRefundFee);
        seatHold.Value = Clamp(seatHold, s.SeatHoldMinutes);
        salesCutoff.Value = Clamp(salesCutoff, s.SalesCutoffMinutes);
        gateOpens.Value = Clamp(gateOpens, s.GateOpensBeforeMinutes);
        gateCloses.Value = Clamp(gateCloses, s.GateClosesAfterStartMinutes);
        closeGateEarly.Checked = s.CloseGateEarly;
        UpdateSummary();
    }

    private void UpdateSummary()
    {
        gateCloses.Enabled = closeGateEarly.Checked;
        string fee = refundFee.Value == 0 ? "miễn phí" : $"phí {refundFee.Value.ToString("#,##0", CultureInfo.GetCultureInfo("vi-VN"))} đ/vé";
        string closes = closeGateEarly.Checked
            ? $"Đóng cổng {gateCloses.Value} phút sau khi phim bắt đầu hoặc khi hết suất nếu sớm hơn."
            : "Đóng cổng khi suất chiếu kết thúc.";
        summary.Text =
            $"Vé được hoàn trước giờ chiếu {refundCutoff.Value} phút, {fee}.\n" +
            $"Giữ ghế {seatHold.Value} phút khi thanh toán.\n" +
            $"Ngừng bán vé {salesCutoff.Value} phút trước giờ chiếu.\n" +
            $"Mở cổng {gateOpens.Value} phút trước giờ chiếu.\n{closes}";
    }

    private async Task SaveAsync()
    {
        if (closeGateEarly.Checked && GateWindow.Problem((int)gateOpens.Value, (int)gateCloses.Value) is { } problem)
        {
            AdminUi.Info(FindForm(), problem);
            return;
        }
        AdminCinemaSettings? saved = null;
        bool ok = await RunAsync(async () =>
        {
            // Lấy bản mới nhất để không ghi đè thông tin rạp vừa được sửa ở màn hình Cấu hình rạp.
            var latest = await api.GetSettingsAsync(CancellationToken.None);
            saved = await api.UpdateSettingsAsync(latest with
            {
                RefundCutoffMinutes = (short)refundCutoff.Value,
                FixedRefundFee = refundFee.Value,
                SeatHoldMinutes = (short)seatHold.Value,
                SalesCutoffMinutes = (short)salesCutoff.Value,
                GateOpensBeforeMinutes = (short)gateOpens.Value,
                GateClosesAfterStartMinutes = (short)gateCloses.Value,
                CloseGateEarly = closeGateEarly.Checked
            }, CancellationToken.None);
        });
        if (!ok || saved is null)
            return;
        Fill(saved);
        AdminUi.Info(FindForm(), "Đã lưu chính sách rạp.");
    }

    private static decimal Clamp(NumericUpDown box, decimal value) => Math.Min(box.Maximum, Math.Max(box.Minimum, value));
}
