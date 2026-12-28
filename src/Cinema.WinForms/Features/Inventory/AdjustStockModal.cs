using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Inventory;

/// <summary>Đưa tồn kho về số đếm thực tế. Phiếu nhập cũ giữ nguyên, phần chênh lệch ghi thành một dòng điều chỉnh.</summary>
internal sealed partial class AdjustStockModal : Form
{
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
