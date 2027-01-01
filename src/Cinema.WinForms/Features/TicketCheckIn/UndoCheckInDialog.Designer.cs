namespace Cinema.WinForms.Features.TicketCheckIn;

partial class UndoCheckInDialog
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
        note = new Label();
        lblReason = new Label();
        reason = new TextBox();
        actions = new FlowLayoutPanel();
        save = new Button();
        cancel = new Button();
        layout.SuspendLayout();
        actions.SuspendLayout();
        SuspendLayout();
        // 
        // note
        // 
        note.Dock = DockStyle.Fill;
        note.Location = new Point(15, 12);
        note.Name = "note";
        note.Size = new Size(410, 44);
        note.TabIndex = 0;
        note.Text = "Ghế A1, A2 sẽ trở lại \"chưa vào\" và khách quét lại được. Quản lý xem được thao tác này trong nhật ký.";
        note.TextAlign = ContentAlignment.MiddleLeft;
        note.UseMnemonic = false;
        // 
        // lblReason
        // 
        lblReason.Dock = DockStyle.Fill;
        lblReason.Location = new Point(15, 56);
        lblReason.Name = "lblReason";
        lblReason.Size = new Size(410, 26);
        lblReason.TabIndex = 1;
        lblReason.Text = "Lý do (bắt buộc)";
        lblReason.TextAlign = ContentAlignment.MiddleLeft;
        lblReason.UseMnemonic = false;
        // 
        // reason
        // 
        reason.AccessibleName = "Lý do hoàn tác";
        reason.Dock = DockStyle.Fill;
        reason.Location = new Point(15, 85);
        reason.MaxLength = 200;
        reason.Multiline = true;
        reason.Name = "reason";
        reason.Size = new Size(410, 70);
        reason.TabIndex = 2;
        // 
        // save
        // 
        save.AutoSize = true;
        save.DialogResult = DialogResult.OK;
        save.Location = new Point(328, 3);
        save.Name = "save";
        save.Size = new Size(79, 30);
        save.TabIndex = 0;
        save.Text = "Hoàn tác";
        // 
        // cancel
        // 
        cancel.AutoSize = true;
        cancel.DialogResult = DialogResult.Cancel;
        cancel.Location = new Point(247, 3);
        cancel.Name = "cancel";
        cancel.Size = new Size(75, 30);
        cancel.TabIndex = 1;
        cancel.Text = "Quay lại";
        // 
        // actions
        // 
        actions.Controls.Add(save);
        actions.Controls.Add(cancel);
        actions.Dock = DockStyle.Fill;
        actions.FlowDirection = FlowDirection.RightToLeft;
        actions.Location = new Point(15, 161);
        actions.Name = "actions";
        actions.Size = new Size(410, 34);
        actions.TabIndex = 3;
        // 
        // layout
        // 
        layout.ColumnCount = 1;
        layout.Controls.Add(note, 0, 0);
        layout.Controls.Add(lblReason, 0, 1);
        layout.Controls.Add(reason, 0, 2);
        layout.Controls.Add(actions, 0, 3);
        layout.Dock = DockStyle.Fill;
        layout.Location = new Point(0, 0);
        layout.Name = "layout";
        layout.Padding = new Padding(12);
        layout.RowCount = 4;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        layout.Size = new Size(440, 210);
        layout.TabIndex = 0;
        // 
        // UndoCheckInDialog
        // 
        AcceptButton = save;
        CancelButton = cancel;
        ClientSize = new Size(440, 210);
        Controls.Add(layout);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "UndoCheckInDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Hoàn tác vé qua cổng";
        actions.ResumeLayout(false);
        actions.PerformLayout();
        layout.ResumeLayout(false);
        layout.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private TableLayoutPanel layout;
    private Label note;
    private Label lblReason;
    private TextBox reason;
    private FlowLayoutPanel actions;
    private Button save;
    private Button cancel;
}
