using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.AuditoriumManagement;

/// <summary>
/// Hộp thoại thêm phòng (đủ thông số sinh ghế) hoặc sửa phòng (tên, 3D, hoạt động/bảo trì, và kích thước nếu chưa có suất).
/// Chỉ đóng khi máy chủ lưu thành công, nên nhập sai thì sửa tiếp ngay trên thông tin đã nhập.
/// </summary>
internal sealed partial class AuditoriumDialog : Form
{
    private readonly bool creating;

    // Khoảng VIP người dùng muốn; ô nhập được thu theo số hàng nhưng tăng lại số hàng thì trở về khoảng này.
    private int wantedVipFrom = 4;
    private int wantedVipTo = 8;
    private bool fittingRows;

    internal AuditoriumDialog(ManagerAuditoriumRow? room, string suggestedCode, Func<AuditoriumDialog, Task> submit)
    {
        InitializeComponent();
        creating = room is null;
        code.Text = suggestedCode;
        Text = creating ? "Thêm phòng chiếu" : $"Sửa phòng {room!.Code}";
        ok.Text = creating ? "Tạo phòng" : "Lưu";
        if (creating)
        {
            name.Text = suggestedCode.Length > 1 ? "Phòng " + suggestedCode[1..] : "";
            isActive.Visible = false;
            rows.Value = 10;
            columns.Value = 12;
            sweetboxRows.Value = 1;
            FitSpecialRows();
            rows.ValueChanged += (_, _) => FitSpecialRows();
            columns.ValueChanged += (_, _) => FitSpecialRows();
            sweetboxRows.ValueChanged += (_, _) => FitSpecialRows();
            vipFrom.ValueChanged += (_, _) =>
            {
                if (fittingRows)
                    return;
                wantedVipFrom = (int)vipFrom.Value;
                FitSpecialRows();
            };
            vipTo.ValueChanged += (_, _) =>
            {
                if (!fittingRows)
                    wantedVipTo = (int)vipTo.Value;
            };
        }
        else
        {
            // Sửa phòng không đổi mã, hàng VIP và ghế đôi: ẩn các dòng đó và thu cửa sổ lại.
            foreach (Control control in new Control[] { lblCode, rowCode, lblVipFrom, rowVipFrom, lblVipTo, vipTo, lblSweetboxRows, rowSweetboxRows })
                control.Visible = false;
            ClientSize = new Size(ClientSize.Width, ClientSize.Height - 120);
            name.Text = room!.Name;
            hintRows.Text = room.HasShowtimes ? "phòng đã có suất chiếu, không đổi được" : "ghế đôi vẫn nằm ở cuối phòng";
            hintColumns.Visible = !room.HasShowtimes;
            rows.Value = room.Rows;
            columns.Value = room.Columns;
            rows.Enabled = columns.Enabled = !room.HasShowtimes;
            supports3D.Checked = room.Supports3D;
            isActive.Checked = room.IsActive;
        }

        bool saving = false;
        FormClosing += (_, e) => e.Cancel |= saving;
        ok.Click += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(name.Text))
            {
                FormUi.Info(this, "Cần nhập tên phòng.");
                return;
            }
            saving = true;
            buttons.Enabled = false;
            bool saved = await ManagerUi.RunAsync(this, () => submit(this));
            saving = false;
            buttons.Enabled = true;
            if (saved)
                DialogResult = DialogResult.OK;
        };
    }

    /// <summary>Giữ hàng ghế đôi và hàng VIP nằm gọn trong phòng: VIP luôn ở trước ghế đôi, "từ hàng" = 0 là không có VIP.</summary>
    private void FitSpecialRows()
    {
        if (fittingRows)
            return;
        fittingRows = true;
        sweetboxRows.Maximum = columns.Value < 2 ? 0 : rows.Value - 1;
        int last = (int)(rows.Value - sweetboxRows.Value);
        int from = wantedVipFrom <= last ? wantedVipFrom : 0;
        vipTo.Minimum = 0;
        vipFrom.Maximum = vipTo.Maximum = last;
        vipFrom.Value = from;
        vipTo.Value = from == 0 ? 0 : Math.Clamp(wantedVipTo, from, last);
        vipTo.Minimum = from;
        vipTo.Enabled = from > 0;
        fittingRows = false;
    }

    internal ManagerAuditoriumInput CreateInput => new("", name.Text.Trim(), supports3D.Checked,
        (short)rows.Value, (short)columns.Value, (short)vipFrom.Value, (short)vipTo.Value, (short)sweetboxRows.Value);

    internal ManagerAuditoriumUpdateInput UpdateInput => new(name.Text.Trim(), supports3D.Checked, isActive.Checked,
        (short)rows.Value, (short)columns.Value);
}
