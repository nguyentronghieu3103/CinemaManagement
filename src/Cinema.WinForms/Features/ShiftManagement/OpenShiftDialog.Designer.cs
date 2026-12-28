namespace Cinema.WinForms.Features.ShiftManagement;

partial class OpenShiftDialog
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
        lblTerminal = new Label();
        terminalHost = new Panel();
        terminalText = new TextBox();
        terminalPick = new ComboBox();
        lblShift = new Label();
        shiftHost = new Panel();
        shiftText = new TextBox();
        shiftPick = new ComboBox();
        lblOpeningCash = new Label();
        openingCash = new NumericUpDown();
        lblNote = new Label();
        note = new TextBox();
        actions = new FlowLayoutPanel();
        accept = new Button();
        cancel = new Button();
        layout.SuspendLayout();
        terminalHost.SuspendLayout();
        shiftHost.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)openingCash).BeginInit();
        actions.SuspendLayout();
        SuspendLayout();
        // 
        // layout
        // 
        layout.ColumnCount = 2;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.Controls.Add(lblTerminal, 0, 0);
        layout.Controls.Add(terminalHost, 1, 0);
        layout.Controls.Add(lblShift, 0, 1);
        layout.Controls.Add(shiftHost, 1, 1);
        layout.Controls.Add(lblOpeningCash, 0, 2);
        layout.Controls.Add(openingCash, 1, 2);
        layout.Controls.Add(lblNote, 0, 3);
        layout.Controls.Add(note, 1, 3);
        layout.Controls.Add(actions, 0, 4);
        layout.Dock = DockStyle.Fill;
        layout.Location = new Point(0, 0);
        layout.Name = "layout";
        layout.Padding = new Padding(12);
        layout.RowCount = 5;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        layout.Size = new Size(480, 265);
        layout.TabIndex = 0;
        // 
        // lblTerminal
        // 
        lblTerminal.Dock = DockStyle.Fill;
        lblTerminal.Location = new Point(15, 12);
        lblTerminal.Name = "lblTerminal";
        lblTerminal.Size = new Size(119, 36);
        lblTerminal.TabIndex = 0;
        lblTerminal.Text = "Quầy";
        lblTerminal.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // terminalHost
        // 
        terminalHost.Controls.Add(terminalText);
        terminalHost.Controls.Add(terminalPick);
        terminalHost.Dock = DockStyle.Fill;
        terminalHost.Location = new Point(140, 15);
        terminalHost.Name = "terminalHost";
        terminalHost.Size = new Size(325, 30);
        terminalHost.TabIndex = 1;
        // 
        // terminalText
        // 
        terminalText.Dock = DockStyle.Fill;
        terminalText.Location = new Point(0, 0);
        terminalText.MaxLength = 24;
        terminalText.Name = "terminalText";
        terminalText.Size = new Size(325, 27);
        terminalText.TabIndex = 0;
        // 
        // terminalPick
        // 
        terminalPick.Dock = DockStyle.Fill;
        terminalPick.DropDownStyle = ComboBoxStyle.DropDownList;
        terminalPick.Location = new Point(0, 0);
        terminalPick.Name = "terminalPick";
        terminalPick.Size = new Size(325, 28);
        terminalPick.TabIndex = 1;
        // 
        // lblShift
        // 
        lblShift.Dock = DockStyle.Fill;
        lblShift.Location = new Point(15, 48);
        lblShift.Name = "lblShift";
        lblShift.Size = new Size(119, 36);
        lblShift.TabIndex = 2;
        lblShift.Text = "Ca làm";
        lblShift.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // shiftHost
        // 
        shiftHost.Controls.Add(shiftText);
        shiftHost.Controls.Add(shiftPick);
        shiftHost.Dock = DockStyle.Fill;
        shiftHost.Location = new Point(140, 51);
        shiftHost.Name = "shiftHost";
        shiftHost.Size = new Size(325, 30);
        shiftHost.TabIndex = 3;
        // 
        // shiftText
        // 
        shiftText.Dock = DockStyle.Fill;
        shiftText.Location = new Point(0, 0);
        shiftText.MaxLength = 50;
        shiftText.Name = "shiftText";
        shiftText.Size = new Size(325, 27);
        shiftText.TabIndex = 0;
        shiftText.Text = "Ca bán";
        // 
        // shiftPick
        // 
        shiftPick.Dock = DockStyle.Fill;
        shiftPick.DropDownStyle = ComboBoxStyle.DropDownList;
        shiftPick.Location = new Point(0, 0);
        shiftPick.Name = "shiftPick";
        shiftPick.Size = new Size(325, 28);
        shiftPick.TabIndex = 1;
        // 
        // lblOpeningCash
        // 
        lblOpeningCash.Dock = DockStyle.Fill;
        lblOpeningCash.Location = new Point(15, 84);
        lblOpeningCash.Name = "lblOpeningCash";
        lblOpeningCash.Size = new Size(119, 36);
        lblOpeningCash.TabIndex = 4;
        lblOpeningCash.Text = "Quỹ đầu ca (đ)";
        lblOpeningCash.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // openingCash
        // 
        openingCash.Dock = DockStyle.Fill;
        openingCash.Location = new Point(140, 87);
        openingCash.Maximum = new decimal(new int[] { -1981284353, -1966660860, 0, 0 });
        openingCash.Name = "openingCash";
        openingCash.Size = new Size(325, 27);
        openingCash.TabIndex = 5;
        openingCash.ThousandsSeparator = true;
        // 
        // lblNote
        // 
        lblNote.Dock = DockStyle.Fill;
        lblNote.Location = new Point(15, 120);
        lblNote.Name = "lblNote";
        lblNote.Size = new Size(119, 93);
        lblNote.TabIndex = 6;
        lblNote.Text = "Ghi chú";
        lblNote.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // note
        // 
        note.Dock = DockStyle.Fill;
        note.Location = new Point(140, 123);
        note.MaxLength = 400;
        note.Multiline = true;
        note.Name = "note";
        note.Size = new Size(325, 87);
        note.TabIndex = 7;
        // 
        // actions
        // 
        layout.SetColumnSpan(actions, 2);
        actions.Controls.Add(accept);
        actions.Controls.Add(cancel);
        actions.Dock = DockStyle.Fill;
        actions.FlowDirection = FlowDirection.RightToLeft;
        actions.Location = new Point(15, 216);
        actions.Name = "actions";
        actions.Size = new Size(450, 34);
        actions.TabIndex = 8;
        // 
        // accept
        // 
        accept.AutoSize = true;
        accept.Location = new Point(372, 3);
        accept.Name = "accept";
        accept.Size = new Size(75, 30);
        accept.TabIndex = 0;
        accept.Text = "Mở ca";
        // 
        // cancel
        // 
        cancel.AutoSize = true;
        cancel.DialogResult = DialogResult.Cancel;
        cancel.Location = new Point(291, 3);
        cancel.Name = "cancel";
        cancel.Size = new Size(75, 30);
        cancel.TabIndex = 1;
        cancel.Text = "Quay lại";
        // 
        // OpenShiftDialog
        // 
        AcceptButton = accept;
        CancelButton = cancel;
        ClientSize = new Size(480, 265);
        Controls.Add(layout);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "OpenShiftDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Mở ca bán";
        layout.ResumeLayout(false);
        layout.PerformLayout();
        terminalHost.ResumeLayout(false);
        terminalHost.PerformLayout();
        shiftHost.ResumeLayout(false);
        shiftHost.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)openingCash).EndInit();
        actions.ResumeLayout(false);
        actions.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private TableLayoutPanel layout;
    private Label lblTerminal;
    private Panel terminalHost;
    private TextBox terminalText;
    private ComboBox terminalPick;
    private Label lblShift;
    private Panel shiftHost;
    private TextBox shiftText;
    private ComboBox shiftPick;
    private Label lblOpeningCash;
    private NumericUpDown openingCash;
    private Label lblNote;
    private TextBox note;
    private FlowLayoutPanel actions;
    private Button accept;
    private Button cancel;
}
