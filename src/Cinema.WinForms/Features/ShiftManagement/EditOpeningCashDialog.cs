using Cinema.Shared;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.ShiftManagement;

/// <summary>Nhập lại quỹ đầu ca khi lúc mở ca gõ nhầm.</summary>
internal sealed partial class EditOpeningCashDialog : Form
{
    internal EditOpeningCashDialog(decimal current)
    {
        InitializeComponent();
        amount.Value = current;
        currentCash.Text = AuditoriumSeat.FormatPrice(current);

        save.Click += (_, _) =>
        {
            if (!PosShiftRules.IsValidOpeningCash(amount.Value))
            {
                MessageBox.Show(this, PosShiftRules.OpeningCashError, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                amount.Focus();
                return;
            }
            DialogResult = DialogResult.OK;
        };
        Shown += (_, _) =>
        {
            amount.Focus();
            amount.Select(0, amount.Text.Length);
        };
    }

    internal decimal Amount => amount.Value;
}
