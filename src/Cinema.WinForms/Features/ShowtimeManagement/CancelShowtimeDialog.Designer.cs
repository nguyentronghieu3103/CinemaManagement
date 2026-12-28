namespace Cinema.WinForms.Features.ShowtimeManagement;

partial class CancelShowtimeDialog
{
    /// <summary>
    /// Biến cần cho Designer.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    /// Giải phóng các tài nguyên đang dùng.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Bố cục màn hình. Hãy sửa bằng cửa sổ Design, không sửa tay phần này.
    /// </summary>
    private void InitializeComponent()
    {
        layout = new TableLayoutPanel();
        showtimeInfo = new Label();
        lblReason = new Label();
        reason = new TextBox();
        error = new Label();
        actions = new FlowLayoutPanel();
        save = new Button();
        back = new Button();
        layout.SuspendLayout();
        actions.SuspendLayout();
        SuspendLayout();
        // 
        // showtimeInfo
        // 
        showtimeInfo.Dock = DockStyle.Fill;
        showtimeInfo.Location = new Point(15, 12);
        showtimeInfo.Name = "showtimeInfo";
        showtimeInfo.Size = new Size(450, 46);
        showtimeInfo.TabIndex = 0;
        showtimeInfo.Text = "Tên phim · Phòng chiếu · 19:30 01/01/2027";
        showtimeInfo.TextAlign = ContentAlignment.MiddleLeft;
        showtimeInfo.UseMnemonic = false;
        // 
        // lblReason
        // 
        lblReason.Dock = DockStyle.Fill;
        lblReason.Location = new Point(15, 58);
        lblReason.Name = "lblReason";
        lblReason.Size = new Size(450, 26);
        lblReason.TabIndex = 1;
        lblReason.Text = "Lý do hủy, khách sẽ đọc được trong email (tối đa 400 ký tự) *";
        lblReason.TextAlign = ContentAlignment.MiddleLeft;
        lblReason.UseMnemonic = false;
        // 
        // reason
        // 
        reason.AccessibleName = "Lý do hủy suất";
        reason.Dock = DockStyle.Fill;
        reason.Location = new Point(15, 87);
        reason.MaxLength = 400;
        reason.Multiline = true;
        reason.Name = "reason";
        reason.ScrollBars = ScrollBars.Vertical;
        reason.Size = new Size(450, 100);
        reason.TabIndex = 2;
        // 
        // error
        // 
        error.AutoSize = true;
        error.Font = new Font("Segoe UI", 8.5F);
        error.ForeColor = Color.FromArgb(220, 38, 38);
        error.Location = new Point(0, 0);
        error.Margin = new Padding(0, 0, 0, 4);
        error.Name = "error";
        error.Size = new Size(100, 23);
        error.TabIndex = 3;
        error.UseMnemonic = false;
        error.Visible = false;
        // 
        // save
        // 
        save.AutoSize = true;
        save.Location = new Point(366, 3);
        save.Name = "save";
        save.Size = new Size(81, 31);
        save.TabIndex = 0;
        save.Text = "Hủy suất";
        // 
        // back
        // 
        back.AutoSize = true;
        back.DialogResult = DialogResult.Cancel;
        back.Location = new Point(283, 3);
        back.Name = "back";
        back.Size = new Size(77, 31);
        back.TabIndex = 1;
        back.Text = "Quay lại";
        // 
        // actions
        // 
        actions.Controls.Add(save);
        actions.Controls.Add(back);
        actions.Dock = DockStyle.Fill;
        actions.FlowDirection = FlowDirection.RightToLeft;
        actions.Location = new Point(15, 217);
        actions.Name = "actions";
        actions.Size = new Size(450, 38);
        actions.TabIndex = 4;
        // 
        // layout
        // 
        layout.ColumnCount = 1;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.Controls.Add(showtimeInfo, 0, 0);
        layout.Controls.Add(lblReason, 0, 1);
        layout.Controls.Add(reason, 0, 2);
        layout.Controls.Add(error, 0, 3);
        layout.Controls.Add(actions, 0, 4);
        layout.Dock = DockStyle.Fill;
        layout.Location = new Point(0, 0);
        layout.Name = "layout";
        layout.Padding = new Padding(12);
        layout.RowCount = 5;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        layout.Size = new Size(480, 270);
        layout.TabIndex = 0;
        // 
        // CancelShowtimeDialog
        // 
        AcceptButton = save;
        CancelButton = back;
        ClientSize = new Size(480, 270);
        Controls.Add(layout);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "CancelShowtimeDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Hủy suất chiếu";
        actions.ResumeLayout(false);
        actions.PerformLayout();
        layout.ResumeLayout(false);
        layout.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private TableLayoutPanel layout;
    private Label showtimeInfo;
    private Label lblReason;
    private TextBox reason;
    private Label error;
    private FlowLayoutPanel actions;
    private Button save;
    private Button back;
}
