using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Shifts;

/// <summary>Quản lý hoặc Admin đếm tiền trong két và nhập lý do để đóng ca thay nhân viên.</summary>
internal sealed partial class CloseShiftOnBehalfModal : Form
{
    private static readonly int[] Denominations = [500000, 200000, 100000, 50000, 20000, 10000, 5000, 2000, 1000];

    private readonly PosShiftDetail detail;
    private readonly NumericUpDown[] quantities;

    internal CloseShiftOnBehalfModal(PosShiftDetail detail)
    {
        InitializeComponent();
        this.detail = detail;
        // Cùng thứ tự với Denominations.
        quantities = [qty500000, qty200000, qty100000, qty50000, qty20000, qty10000, qty5000, qty2000, qty1000];
        Text = $"Đóng ca hộ - {detail.Shift.Employee}";
        info.Text = $"{detail.Shift.Label} · {detail.Shift.Terminal} · mở lúc {detail.Shift.OpenedAt.ToOffset(CinemaLocalTime.Offset):HH:mm dd/MM/yyyy}\n" +
            $"Đầu ca {ManagerUi.Money(detail.OpeningCash)} + thu {ManagerUi.Money(detail.CashSales)} − hoàn {ManagerUi.Money(detail.CashRefunds)}\n" +
            $"Tiền mặt phải có: {ManagerUi.Money(detail.ExpectedCash)}";

        foreach (var input in quantities)
        {
            input.ValueChanged += (_, _) => UpdateResult();
            input.TextChanged += (_, _) => UpdateResult();
            input.Enter += (_, _) => input.Select(0, input.Text.Length);
        }
        reason.TextChanged += (_, _) => UpdateResult();
        confirm.Click += (_, _) => Confirm();
        UpdateResult();
    }

    internal PosShiftCloseOnBehalf Input => new(detail.Version, detail.ExpectedCash,
        Denominations.Select((value, index) => new PosShiftCount(value, (int)quantities[index].Value)).ToArray(), reason.Text.Trim());

    private decimal Counted => Denominations.Select((value, index) => value * quantities[index].Value).Sum();

    private string DifferenceText
    {
        get
        {
            decimal difference = Counted - detail.ExpectedCash;
            return difference == 0 ? "khớp quỹ" : $"{(difference < 0 ? "thiếu" : "thừa")} {ManagerUi.Money(Math.Abs(difference))}";
        }
    }

    private void UpdateResult()
    {
        if (quantities is null)
            return;
        result.Text = $"Đếm được {ManagerUi.Money(Counted)} · {DifferenceText}";
        result.ForeColor = Counted == detail.ExpectedCash ? UiTheme.Success : UiTheme.Danger;
        confirm.Enabled = reason.Text.Trim().Length > 0;
    }

    private void Confirm()
    {
        if (MessageBox.Show(this, $"Đóng ca của {detail.Shift.Employee}?\n\nĐếm được {ManagerUi.Money(Counted)}, {DifferenceText}.",
                "Đóng ca hộ", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            DialogResult = DialogResult.OK;
    }
}
