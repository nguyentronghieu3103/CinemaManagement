using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Inventory;

/// <summary>
/// Đưa tồn kho về số đếm thực tế, theo một trong hai lý do:
/// nhập nhầm phiếu thì sửa ngay phiếu đó nên tiền nhập đổi theo;
/// hàng hỏng, mất thì ghi một dòng điều chỉnh và giữ nguyên tiền nhập, vì tiền đã chi thật.
/// </summary>
internal sealed partial class AdjustStockModal : Form
{
    private sealed record ReceiptChoice(ManagerReceiptRow Row)
    {
        public override string ToString() =>
            $"{Row.Time:dd/MM/yyyy HH:mm} · {ManagerUi.Number(Row.Quantity)} × {ManagerUi.Money(Row.UnitCost)} · {Row.Supplier}";
    }

    private readonly InternalManagerApiClient api;
    private readonly ManagerProductRow product;
    private readonly CancellationTokenSource lifetime = new();

    internal AdjustStockModal(InternalManagerApiClient api, ManagerProductRow product)
    {
        InitializeComponent();
        this.api = api;
        this.product = product;
        Text = "Điều chỉnh tồn - " + product.Name;
        current.Text = $"Tồn trên hệ thống: {ManagerUi.Number(product.Stock)}";
        actual.Value = Math.Clamp(product.Stock, 0, (long)actual.Maximum);

        actual.ValueChanged += (_, _) => UpdateState();
        actual.TextChanged += (_, _) => UpdateState();
        reason.TextChanged += (_, _) => UpdateState();
        wrongReceipt.CheckedChanged += (_, _) => UpdateState();
        realLoss.CheckedChanged += (_, _) => UpdateState();
        receipts.SelectedIndexChanged += (_, _) => UpdateState();
        save.Click += async (_, _) => await SaveAsync();
        Load += async (_, _) => await LoadReceiptsAsync();
        FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); };
        UpdateState();
    }

    /// <summary>Tồn hoặc phiếu đã đổi trong lúc nhập: màn hình danh sách cần tải lại dù chưa lưu.</summary>
    internal bool StockChanged { get; private set; }

    private long Delta => (long)actual.Value - product.Stock;

    private ManagerReceiptRow? SelectedReceipt => (receipts.SelectedItem as ReceiptChoice)?.Row;

    private async Task LoadReceiptsAsync()
    {
        ManagerReceiptRow[] rows = [];
        if (!await ManagerUi.RunAsync(this, async () => rows = await api.GetProductReceiptsAsync(product.Id, lifetime.Token)) || IsDisposed)
            return;
        receipts.Items.AddRange(rows.Select(row => new ReceiptChoice(row)).ToArray<object>());
        wrongReceipt.Enabled = rows.Length > 0;
        if (rows.Length > 0)
            receipts.SelectedIndex = 0;
        UpdateState();
    }

    private void UpdateState()
    {
        long delta = Delta;
        difference.Text = delta == 0 ? "Chưa có chênh lệch" : delta > 0 ? $"Tăng {ManagerUi.Number(delta)}" : $"Giảm {ManagerUi.Number(-delta)}";
        difference.ForeColor = delta == 0 ? UiTheme.TextMuted : delta > 0 ? UiTheme.Success : UiTheme.Danger;
        receipts.Enabled = wrongReceipt.Checked;

        bool ready = delta != 0 && (realLoss.Checked || wrongReceipt.Checked);
        money.ForeColor = UiTheme.TextMain;
        if (wrongReceipt.Checked && SelectedReceipt is { } receipt)
        {
            long quantity = receipt.Quantity + delta;
            if (quantity <= 0)
            {
                ready = false;
                money.ForeColor = UiTheme.Danger;
                money.Text = $"Phiếu này chỉ nhập {ManagerUi.Number(receipt.Quantity)}. Hãy chọn phiếu khác,\n" +
                             "hoặc hủy cả phiếu ở Lịch Sử Kho > Sửa phiếu.";
            }
            else
            {
                decimal change = delta * (receipt.UnitCost ?? 0);
                money.Text = delta == 0 ? "Nhập số đếm thực tế để xem tiền nhập thay đổi bao nhiêu."
                    : $"Phiếu này: {ManagerUi.Number(receipt.Quantity)} → {ManagerUi.Number(quantity)}\n" +
                      $"Tiền nhập {(change < 0 ? "giảm" : "tăng")} {ManagerUi.Money(Math.Abs(change))}";
            }
        }
        else
        {
            ready &= realLoss.Checked;
            money.Text = realLoss.Checked ? "Tiền nhập giữ nguyên vì hàng đã mua thật." : "Chọn một lý do ở trên.";
        }

        save.Enabled = ready && reason.Text.Trim().Length > 0;
    }

    private async Task SaveAsync()
    {
        save.Enabled = false;
        bool saved = await ManagerUi.RunAsync(this, async () =>
        {
            try
            {
                string why = reason.Text.Trim();
                if (wrongReceipt.Checked && SelectedReceipt is { UnitCost: { } cost } receipt)
                    await api.CorrectReceiptAsync(receipt.MovementId,
                        new ManagerReceiptCorrectionInput(receipt.Quantity, cost, (int)(receipt.Quantity + Delta), cost, why), lifetime.Token);
                else
                    await api.AdjustStockAsync(product.Id,
                        new ManagerStockAdjustInput(product.Stock, (long)actual.Value, why), lifetime.Token);
            }
            catch (PosPaymentApiException ex) when (ex.Code is "stock_changed" or "receipt_changed" or "receipt_not_found")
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
