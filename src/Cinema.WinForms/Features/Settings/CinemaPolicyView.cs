using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Settings;

/// <summary>Chính sách rạp: hoàn trả vé và quy định giờ giấc (giữ ghế, ngừng bán, soát vé).</summary>
internal sealed partial class CinemaPolicyView : ManagerView
{
    private readonly InternalManagerApiClient api;

    internal CinemaPolicyView(InternalManagerApiClient api)
    {
        InitializeComponent();
        this.api = api;
        SaveShortcut = save;
        FormUi.DrawBorders(refundCard, timingCard, summaryCard);

        foreach (var box in new[] { refundCutoff, refundFee, seatHold, salesCutoff, gateOpens, gateCloses })
            box.ValueChanged += (_, _) => UpdateSummary();
        closeGateEarly.CheckedChanged += (_, _) => UpdateSummary();
        save.Click += async (_, _) => await SaveAsync();
        UpdateSummary();
    }

    protected override async Task LoadDataAsync()
    {
        ManagerCinemaSettings? settings = null;
        if (await RunAsync(async () => settings = await api.GetSettingsAsync(CancellationToken.None)) && settings is not null)
            Fill(settings);
    }

    private void Fill(ManagerCinemaSettings s)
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
            FormUi.Info(FindForm(), problem);
            return;
        }
        ManagerCinemaSettings? saved = null;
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
        FormUi.Info(FindForm(), "Đã lưu chính sách rạp.");
    }

    private static decimal Clamp(NumericUpDown box, decimal value) => Math.Min(box.Maximum, Math.Max(box.Minimum, value));
}
