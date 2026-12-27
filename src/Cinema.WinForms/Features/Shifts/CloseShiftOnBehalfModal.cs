using Cinema.Shared;
using Cinema.Shared.DTOs;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Shifts;

/// <summary>Quản lý hoặc Admin đếm tiền trong két và nhập lý do để đóng ca thay nhân viên.</summary>
internal sealed class CloseShiftOnBehalfModal : Form
{
    private static readonly int[] Denominations = [500000, 200000, 100000, 50000, 20000, 10000, 5000, 2000, 1000];

    private readonly PosShiftDetail detail;
    private readonly NumericUpDown[] quantities;
    private readonly Label result = new() { AutoSize = true, Font = UiTheme.H3 };
    private readonly TextBox reason = new() { MaxLength = 500, PlaceholderText = "Ví dụ: nhân viên về quên bàn giao ca" };
    private readonly Button confirm = UiTheme.DangerOutlineButton("Đóng ca hộ");

    internal CloseShiftOnBehalfModal(PosShiftDetail detail)
    {
        this.detail = detail;
        Text = $"Đóng ca hộ - {detail.Shift.Employee}";
        Font = UiTheme.Body;
        BackColor = UiTheme.CardBg;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(560, 500);

        var info = new Label
        {
            Bounds = new Rectangle(20, 10, 520, 72),
            Text = $"{detail.Shift.Label} · {detail.Shift.Terminal} · mở lúc {detail.Shift.OpenedAt.ToOffset(CinemaLocalTime.Offset):HH:mm dd/MM/yyyy}\n" +
                   $"Đầu ca {ManagerUi.Money(detail.OpeningCash)} + thu {ManagerUi.Money(detail.CashSales)} − hoàn {ManagerUi.Money(detail.CashRefunds)}\n" +
                   $"Tiền mặt phải có: {ManagerUi.Money(detail.ExpectedCash)}"
        };
        Controls.Add(info);
        quantities = Denominations.Select((value, index) =>
        {
            int left = 20 + index % 3 * 178, top = 88 + index / 3 * 66;
            Controls.Add(new Label { Text = $"Số tờ {ManagerUi.Money(value)}", AutoSize = true, Location = new Point(left, top) });
            var input = new NumericUpDown
            {
                Bounds = new Rectangle(left, top + 22, 160, 26), Maximum = 1_000_000, ThousandsSeparator = true, TabIndex = index
            };
            input.ValueChanged += (_, _) => UpdateResult();
            input.TextChanged += (_, _) => UpdateResult();
            input.Enter += (_, _) => input.Select(0, input.Text.Length);
            Controls.Add(input);
            return input;
        }).ToArray();

        result.Location = new Point(20, 294);
        var reasonLabel = new Label { Text = "Lý do đóng hộ:", AutoSize = true, Location = new Point(20, 330) };
        reason.SetBounds(20, 352, 520, 26);
        reason.TabIndex = 20;
        reason.TextChanged += (_, _) => UpdateResult();
        var note = new Label
        {
            Bounds = new Rectangle(20, 388, 520, 44), ForeColor = UiTheme.TextMuted,
            Text = "Ca sẽ được đối soát xong ngay và không mở lại được. Nhân viên thấy lý do và chênh lệch, Admin xem được trong nhật ký."
        };
        confirm.SetBounds(290, 446, 130, 36);
        confirm.TabIndex = 21;
        confirm.Click += (_, _) => Confirm();
        var back = UiTheme.SecondaryButton("Hủy thao tác");
        back.SetBounds(430, 446, 110, 36);
        back.TabIndex = 22;
        back.DialogResult = DialogResult.Cancel;
        CancelButton = back;
        Controls.AddRange([result, reasonLabel, reason, note, confirm, back]);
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
