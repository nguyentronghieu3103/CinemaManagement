using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Inventory;

/// <summary>Sửa số lượng hoặc giá của một dòng phiếu nhập gõ sai. Tồn kho và tiền nhập cùng đổi theo.</summary>
internal sealed partial class EditReceiptModal : Form
{
    private readonly InternalManagerApiClient api;
    private readonly ManagerReceiptRow receipt;
    private readonly decimal oldCost;
    private readonly CancellationTokenSource lifetime = new();

    internal EditReceiptModal(InternalManagerApiClient api, ManagerReceiptRow receipt)
    {
        InitializeComponent();
        this.api = api;
        this.receipt = receipt;
        oldCost = receipt.UnitCost ?? 0;
        info.Text = $"{receipt.Product}\n{receipt.Code} · {receipt.Time:dd/MM/yyyy HH:mm} · {receipt.Supplier}";
        reason.MaxLength = ManagerReceiptCorrectionInput.MaxReasonLength;
        quantity.Value = Math.Clamp(receipt.Quantity, quantity.Minimum, quantity.Maximum);
        unitCost.Value = Math.Clamp(oldCost, unitCost.Minimum, unitCost.Maximum);

        quantity.ValueChanged += (_, _) => UpdateState();
        quantity.TextChanged += (_, _) => UpdateState();
        unitCost.ValueChanged += (_, _) => UpdateState();
        unitCost.TextChanged += (_, _) => UpdateState();
        reason.TextChanged += (_, _) => UpdateState();
        save.Click += async (_, _) => await SaveAsync();
        FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); };
        UpdateState();
    }

    /// <summary>Phiếu đã bị người khác sửa: màn hình danh sách cần tải lại dù chưa lưu.</summary>
    internal bool ReceiptChanged { get; private set; }

    private void UpdateState()
    {
        decimal before = receipt.Quantity * oldCost, after = quantity.Value * unitCost.Value;
        total.Text = $"Tiền nhập: {ManagerUi.Money(before)} → {ManagerUi.Money(after)}";
        total.ForeColor = before == after ? UiTheme.TextMuted : after > before ? UiTheme.Success : UiTheme.Danger;
        save.Text = quantity.Value == 0 ? "Hủy dòng nhập" : "Lưu phiếu";
        save.Enabled = reason.Text.Trim().Length > 0 &&
                       (quantity.Value == 0 || quantity.Value != receipt.Quantity || unitCost.Value != oldCost);
    }

    private async Task SaveAsync()
    {
        if (quantity.Value == 0 && MessageBox.Show(this,
                $"Hủy hẳn dòng nhập {ManagerUi.Number(receipt.Quantity)} × {receipt.Product}? Dòng này sẽ biến mất khỏi Lịch Sử Kho " +
                "và chỉ còn trong nhật ký của Admin.", "Hủy dòng nhập", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        save.Enabled = false;
        bool saved = await ManagerUi.RunAsync(this, async () =>
        {
            try
            {
                await api.CorrectReceiptAsync(receipt.MovementId, new ManagerReceiptCorrectionInput(receipt.Quantity, oldCost,
                    (int)quantity.Value, unitCost.Value, reason.Text.Trim()), lifetime.Token);
            }
            catch (PosPaymentApiException ex) when (ex.Code is "receipt_changed" or "receipt_not_found")
            {
                ReceiptChanged = true;
                throw;
            }
        });
        if (saved)
            DialogResult = DialogResult.OK;
        else if (ReceiptChanged)
            Close();
        else if (!IsDisposed)
            UpdateState();
    }
}
