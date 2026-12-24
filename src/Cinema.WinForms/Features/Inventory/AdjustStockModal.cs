using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Inventory;

/// <summary>Đưa tồn kho về số đếm thực tế. Phiếu nhập cũ giữ nguyên, phần chênh lệch ghi thành một dòng điều chỉnh.</summary>
internal sealed class AdjustStockModal : Form
{
    private readonly InternalManagerApiClient api;
    private readonly ManagerProductRow product;
    private readonly CancellationTokenSource lifetime = new();
    private readonly NumericUpDown actual = new() { Maximum = 10_000_000, ThousandsSeparator = true };
    private readonly TextBox reason = new() { MaxLength = 400, PlaceholderText = "Ví dụ: nhập nhầm 1000 thay vì 100" };
    private readonly Label difference = new() { Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
    private readonly Button save = UiTheme.PrimaryButton("Lưu số tồn");

    internal AdjustStockModal(InternalManagerApiClient api, ManagerProductRow product)
    {
        this.api = api;
        this.product = product;
        Text = "Điều chỉnh tồn - " + product.Name;
        Font = UiTheme.Body;
        BackColor = UiTheme.CardBg;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(420, 306);

        var current = new Label { Bounds = new Rectangle(20, 16, 380, 24), Text = $"Tồn trên hệ thống: {ManagerUi.Number(product.Stock)}" };
        var actualLabel = new Label { Bounds = new Rectangle(20, 48, 380, 22), Text = "Số đếm thực tế:" };
        actual.SetBounds(20, 72, 380, 26);
        actual.Value = Math.Clamp(product.Stock, 0, (long)actual.Maximum);
        difference.SetBounds(20, 106, 380, 26);
        var reasonLabel = new Label { Bounds = new Rectangle(20, 138, 380, 22), Text = "Lý do:" };
        reason.SetBounds(20, 162, 380, 26);
        var note = new Label
        {
            Bounds = new Rectangle(20, 196, 380, 44), ForeColor = UiTheme.TextMuted,
            Text = "Số này áp dụng cho cả quầy và web. Lần điều chỉnh được lưu trong Lịch Sử Kho."
        };
        save.SetBounds(150, 254, 120, 36);
        var back = UiTheme.SecondaryButton("Hủy thao tác");
        back.SetBounds(280, 254, 120, 36);
        back.DialogResult = DialogResult.Cancel;
        CancelButton = back;
        Controls.AddRange([current, actualLabel, actual, difference, reasonLabel, reason, note, save, back]);

        actual.ValueChanged += (_, _) => UpdateState();
        actual.TextChanged += (_, _) => UpdateState();
        reason.TextChanged += (_, _) => UpdateState();
        save.Click += async (_, _) => await SaveAsync();
        FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); };
        UpdateState();
    }

    /// <summary>Tồn đã đổi trong lúc nhập: màn hình danh sách cần tải lại dù chưa lưu.</summary>
    internal bool StockChanged { get; private set; }

    private void UpdateState()
    {
        long delta = (long)actual.Value - product.Stock;
        difference.Text = delta == 0 ? "Chưa có chênh lệch" : delta > 0 ? $"Tăng {ManagerUi.Number(delta)}" : $"Giảm {ManagerUi.Number(-delta)}";
        difference.ForeColor = delta == 0 ? UiTheme.TextMuted : delta > 0 ? UiTheme.Success : UiTheme.Danger;
        save.Enabled = delta != 0 && reason.Text.Trim().Length > 0;
    }

    private async Task SaveAsync()
    {
        save.Enabled = false;
        bool saved = await ManagerUi.RunAsync(this, async () =>
        {
            try
            {
                await api.AdjustStockAsync(product.Id,
                    new ManagerStockAdjustInput(product.Stock, (long)actual.Value, reason.Text.Trim()), lifetime.Token);
            }
            catch (PosPaymentApiException ex) when (ex.Code == "stock_changed")
            {
                StockChanged = true;
                throw;
            }
        });
        if (saved)
            DialogResult = DialogResult.OK;
        else if (StockChanged)
            Close();
        else if (!IsDisposed)
            UpdateState();
    }
}
