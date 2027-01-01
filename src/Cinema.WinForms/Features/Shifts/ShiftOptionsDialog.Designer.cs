namespace Cinema.WinForms.Features.Shifts;

partial class ShiftOptionsDialog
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
        DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle2 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle3 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle4 = new DataGridViewCellStyle();
        layout = new TableLayoutPanel();
        templatesHeader = new Panel();
        lblTemplates = new Label();
        templatesActions = new FlowLayoutPanel();
        addTemplate = new Button();
        deleteTemplate = new Button();
        templates = new DataGridView();
        colTemplatesLabel = new DataGridViewTextBoxColumn();
        colTemplatesStart = new DataGridViewTextBoxColumn();
        colTemplatesEnd = new DataGridViewTextBoxColumn();
        colTemplatesActive = new DataGridViewCheckBoxColumn();
        terminalsHeader = new Panel();
        lblTerminals = new Label();
        terminalsActions = new FlowLayoutPanel();
        addTerminal = new Button();
        deleteTerminal = new Button();
        terminals = new DataGridView();
        colTerminalsCode = new DataGridViewTextBoxColumn();
        colTerminalsName = new DataGridViewTextBoxColumn();
        colTerminalsActive = new DataGridViewCheckBoxColumn();
        footer = new TableLayoutPanel();
        hint = new Label();
        buttons = new FlowLayoutPanel();
        save = new Button();
        cancel = new Button();
        layout.SuspendLayout();
        templatesHeader.SuspendLayout();
        templatesActions.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)templates).BeginInit();
        terminalsHeader.SuspendLayout();
        terminalsActions.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)terminals).BeginInit();
        footer.SuspendLayout();
        buttons.SuspendLayout();
        SuspendLayout();
        // 
        // layout
        // 
        layout.ColumnCount = 1;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        layout.Controls.Add(templatesHeader, 0, 0);
        layout.Controls.Add(templates, 0, 1);
        layout.Controls.Add(terminalsHeader, 0, 2);
        layout.Controls.Add(terminals, 0, 3);
        layout.Controls.Add(footer, 0, 4);
        layout.Dock = DockStyle.Fill;
        layout.Location = new Point(16, 16);
        layout.Name = "layout";
        layout.RowCount = 5;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
        layout.Size = new Size(748, 528);
        layout.TabIndex = 0;
        // 
        // templatesHeader
        // 
        templatesHeader.Controls.Add(lblTemplates);
        templatesHeader.Controls.Add(templatesActions);
        templatesHeader.Dock = DockStyle.Fill;
        templatesHeader.Location = new Point(3, 3);
        templatesHeader.Name = "templatesHeader";
        templatesHeader.Padding = new Padding(0, 4, 0, 2);
        templatesHeader.Size = new Size(742, 30);
        templatesHeader.TabIndex = 0;
        // 
        // lblTemplates
        // 
        lblTemplates.AutoSize = true;
        lblTemplates.Dock = DockStyle.Left;
        lblTemplates.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblTemplates.ForeColor = Color.FromArgb(15, 23, 42);
        lblTemplates.Location = new Point(0, 4);
        lblTemplates.Name = "lblTemplates";
        lblTemplates.Padding = new Padding(0, 4, 0, 0);
        lblTemplates.Size = new Size(120, 27);
        lblTemplates.TabIndex = 0;
        lblTemplates.Text = "CA LÀM MẪU";
        lblTemplates.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // templatesActions
        // 
        templatesActions.AutoSize = true;
        templatesActions.Controls.Add(addTemplate);
        templatesActions.Controls.Add(deleteTemplate);
        templatesActions.Dock = DockStyle.Right;
        templatesActions.Location = new Point(532, 4);
        templatesActions.Margin = new Padding(0);
        templatesActions.Name = "templatesActions";
        templatesActions.Size = new Size(210, 24);
        templatesActions.TabIndex = 1;
        templatesActions.WrapContents = false;
        // 
        // addTemplate
        // 
        addTemplate.BackColor = Color.White;
        addTemplate.Cursor = Cursors.Hand;
        addTemplate.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        addTemplate.FlatStyle = FlatStyle.Flat;
        addTemplate.Font = new Font("Segoe UI", 9F);
        addTemplate.ForeColor = Color.FromArgb(15, 23, 42);
        addTemplate.Location = new Point(3, 3);
        addTemplate.Name = "addTemplate";
        addTemplate.Size = new Size(106, 28);
        addTemplate.TabIndex = 0;
        addTemplate.Text = "+ Thêm ca";
        addTemplate.UseVisualStyleBackColor = false;
        // 
        // deleteTemplate
        // 
        deleteTemplate.BackColor = Color.White;
        deleteTemplate.Cursor = Cursors.Hand;
        deleteTemplate.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        deleteTemplate.FlatStyle = FlatStyle.Flat;
        deleteTemplate.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        deleteTemplate.ForeColor = Color.FromArgb(220, 38, 38);
        deleteTemplate.Location = new Point(115, 3);
        deleteTemplate.Name = "deleteTemplate";
        deleteTemplate.Size = new Size(92, 28);
        deleteTemplate.TabIndex = 1;
        deleteTemplate.Text = "Xóa ca";
        deleteTemplate.UseVisualStyleBackColor = false;
        // 
        // templates
        // 
        templates.AllowUserToResizeRows = false;
        templates.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        templates.BackgroundColor = Color.White;
        templates.BorderStyle = BorderStyle.None;
        templates.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        templates.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle1.BackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle1.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        dataGridViewCellStyle1.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle1.SelectionBackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle1.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle1.WrapMode = DataGridViewTriState.True;
        templates.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
        templates.ColumnHeadersHeight = 38;
        templates.Columns.AddRange(new DataGridViewColumn[] { colTemplatesLabel, colTemplatesStart, colTemplatesEnd, colTemplatesActive });
        dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle2.BackColor = Color.White;
        dataGridViewCellStyle2.Font = new Font("Segoe UI", 9.5F);
        dataGridViewCellStyle2.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle2.SelectionBackColor = Color.FromArgb(219, 234, 254);
        dataGridViewCellStyle2.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle2.WrapMode = DataGridViewTriState.False;
        templates.DefaultCellStyle = dataGridViewCellStyle2;
        templates.Dock = DockStyle.Fill;
        templates.EditMode = DataGridViewEditMode.EditOnEnter;
        templates.EnableHeadersVisualStyles = false;
        templates.Font = new Font("Segoe UI", 9.5F);
        templates.GridColor = Color.FromArgb(226, 232, 240);
        templates.Location = new Point(3, 39);
        templates.MultiSelect = false;
        templates.Name = "templates";
        templates.RowHeadersVisible = false;
        templates.RowHeadersWidth = 51;
        templates.RowTemplate.Height = 34;
        templates.SelectionMode = DataGridViewSelectionMode.CellSelect;
        templates.Size = new Size(742, 195);
        templates.TabIndex = 1;
        // 
        // colTemplatesLabel
        // 
        colTemplatesLabel.FillWeight = 140F;
        colTemplatesLabel.HeaderText = "Tên ca";
        colTemplatesLabel.MaxInputLength = 50;
        colTemplatesLabel.MinimumWidth = 6;
        colTemplatesLabel.Name = "colTemplatesLabel";
        // 
        // colTemplatesStart
        // 
        colTemplatesStart.FillWeight = 80F;
        colTemplatesStart.HeaderText = "Bắt đầu (HH:mm)";
        colTemplatesStart.MaxInputLength = 5;
        colTemplatesStart.MinimumWidth = 6;
        colTemplatesStart.Name = "colTemplatesStart";
        // 
        // colTemplatesEnd
        // 
        colTemplatesEnd.FillWeight = 80F;
        colTemplatesEnd.HeaderText = "Kết thúc (HH:mm)";
        colTemplatesEnd.MaxInputLength = 5;
        colTemplatesEnd.MinimumWidth = 6;
        colTemplatesEnd.Name = "colTemplatesEnd";
        // 
        // colTemplatesActive
        // 
        colTemplatesActive.FillWeight = 55F;
        colTemplatesActive.HeaderText = "Đang dùng";
        colTemplatesActive.MinimumWidth = 6;
        colTemplatesActive.Name = "colTemplatesActive";
        // 
        // terminalsHeader
        // 
        terminalsHeader.Controls.Add(lblTerminals);
        terminalsHeader.Controls.Add(terminalsActions);
        terminalsHeader.Dock = DockStyle.Fill;
        terminalsHeader.Location = new Point(3, 240);
        terminalsHeader.Name = "terminalsHeader";
        terminalsHeader.Padding = new Padding(0, 4, 0, 2);
        terminalsHeader.Size = new Size(742, 36);
        terminalsHeader.TabIndex = 2;
        // 
        // lblTerminals
        // 
        lblTerminals.AutoSize = true;
        lblTerminals.Dock = DockStyle.Left;
        lblTerminals.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblTerminals.ForeColor = Color.FromArgb(15, 23, 42);
        lblTerminals.Location = new Point(0, 4);
        lblTerminals.Name = "lblTerminals";
        lblTerminals.Padding = new Padding(0, 4, 0, 0);
        lblTerminals.Size = new Size(98, 27);
        lblTerminals.TabIndex = 0;
        lblTerminals.Text = "QUẦY BÁN";
        lblTerminals.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // terminalsActions
        // 
        terminalsActions.AutoSize = true;
        terminalsActions.Controls.Add(addTerminal);
        terminalsActions.Controls.Add(deleteTerminal);
        terminalsActions.Dock = DockStyle.Right;
        terminalsActions.Location = new Point(532, 4);
        terminalsActions.Margin = new Padding(0);
        terminalsActions.Name = "terminalsActions";
        terminalsActions.Size = new Size(210, 30);
        terminalsActions.TabIndex = 1;
        terminalsActions.WrapContents = false;
        // 
        // addTerminal
        // 
        addTerminal.BackColor = Color.White;
        addTerminal.Cursor = Cursors.Hand;
        addTerminal.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        addTerminal.FlatStyle = FlatStyle.Flat;
        addTerminal.Font = new Font("Segoe UI", 9F);
        addTerminal.ForeColor = Color.FromArgb(15, 23, 42);
        addTerminal.Location = new Point(3, 3);
        addTerminal.Name = "addTerminal";
        addTerminal.Size = new Size(106, 28);
        addTerminal.TabIndex = 0;
        addTerminal.Text = "+ Thêm quầy";
        addTerminal.UseVisualStyleBackColor = false;
        // 
        // deleteTerminal
        // 
        deleteTerminal.BackColor = Color.White;
        deleteTerminal.Cursor = Cursors.Hand;
        deleteTerminal.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
        deleteTerminal.FlatStyle = FlatStyle.Flat;
        deleteTerminal.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        deleteTerminal.ForeColor = Color.FromArgb(220, 38, 38);
        deleteTerminal.Location = new Point(115, 3);
        deleteTerminal.Name = "deleteTerminal";
        deleteTerminal.Size = new Size(92, 28);
        deleteTerminal.TabIndex = 1;
        deleteTerminal.Text = "Xóa quầy";
        deleteTerminal.UseVisualStyleBackColor = false;
        // 
        // terminals
        // 
        terminals.AllowUserToResizeRows = false;
        terminals.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        terminals.BackgroundColor = Color.White;
        terminals.BorderStyle = BorderStyle.None;
        terminals.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        terminals.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle3.BackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle3.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        dataGridViewCellStyle3.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle3.SelectionBackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle3.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle3.WrapMode = DataGridViewTriState.True;
        terminals.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle3;
        terminals.ColumnHeadersHeight = 38;
        terminals.Columns.AddRange(new DataGridViewColumn[] { colTerminalsCode, colTerminalsName, colTerminalsActive });
        dataGridViewCellStyle4.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle4.BackColor = Color.White;
        dataGridViewCellStyle4.Font = new Font("Segoe UI", 9.5F);
        dataGridViewCellStyle4.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle4.SelectionBackColor = Color.FromArgb(219, 234, 254);
        dataGridViewCellStyle4.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle4.WrapMode = DataGridViewTriState.False;
        terminals.DefaultCellStyle = dataGridViewCellStyle4;
        terminals.Dock = DockStyle.Fill;
        terminals.EditMode = DataGridViewEditMode.EditOnEnter;
        terminals.EnableHeadersVisualStyles = false;
        terminals.Font = new Font("Segoe UI", 9.5F);
        terminals.GridColor = Color.FromArgb(226, 232, 240);
        terminals.Location = new Point(3, 282);
        terminals.MultiSelect = false;
        terminals.Name = "terminals";
        terminals.RowHeadersVisible = false;
        terminals.RowHeadersWidth = 51;
        terminals.RowTemplate.Height = 34;
        terminals.SelectionMode = DataGridViewSelectionMode.CellSelect;
        terminals.Size = new Size(742, 195);
        terminals.TabIndex = 3;
        // 
        // colTerminalsCode
        // 
        colTerminalsCode.FillWeight = 80F;
        colTerminalsCode.HeaderText = "Mã quầy";
        colTerminalsCode.MaxInputLength = 24;
        colTerminalsCode.MinimumWidth = 6;
        colTerminalsCode.Name = "colTerminalsCode";
        // 
        // colTerminalsName
        // 
        colTerminalsName.FillWeight = 160F;
        colTerminalsName.HeaderText = "Tên quầy";
        colTerminalsName.MaxInputLength = 80;
        colTerminalsName.MinimumWidth = 6;
        colTerminalsName.Name = "colTerminalsName";
        // 
        // colTerminalsActive
        // 
        colTerminalsActive.FillWeight = 55F;
        colTerminalsActive.HeaderText = "Đang dùng";
        colTerminalsActive.MinimumWidth = 6;
        colTerminalsActive.Name = "colTerminalsActive";
        // 
        // footer
        // 
        footer.ColumnCount = 2;
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        footer.ColumnStyles.Add(new ColumnStyle());
        footer.Controls.Add(hint, 0, 0);
        footer.Controls.Add(buttons, 1, 0);
        footer.Dock = DockStyle.Fill;
        footer.Location = new Point(3, 483);
        footer.Name = "footer";
        footer.Padding = new Padding(0, 8, 0, 0);
        footer.RowCount = 1;
        footer.RowStyles.Add(new RowStyle());
        footer.Size = new Size(742, 42);
        footer.TabIndex = 4;
        // 
        // hint
        // 
        hint.Dock = DockStyle.Fill;
        hint.Font = new Font("Segoe UI", 8.5F);
        hint.ForeColor = Color.FromArgb(100, 116, 139);
        hint.Location = new Point(3, 8);
        hint.Name = "hint";
        hint.Size = new Size(524, 42);
        hint.TabIndex = 0;
        hint.Text = "Nhấp vào ô để sửa trực tiếp · Dùng nút Thêm / Xóa rồi bấm Lưu.";
        hint.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // buttons
        // 
        buttons.AutoSize = true;
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        buttons.FlowDirection = FlowDirection.RightToLeft;
        buttons.Location = new Point(530, 8);
        buttons.Margin = new Padding(0);
        buttons.Name = "buttons";
        buttons.Size = new Size(212, 42);
        buttons.TabIndex = 1;
        buttons.WrapContents = false;
        // 
        // save
        // 
        save.BackColor = Color.FromArgb(37, 99, 235);
        save.Cursor = Cursors.Hand;
        save.FlatAppearance.BorderSize = 0;
        save.FlatStyle = FlatStyle.Flat;
        save.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        save.ForeColor = Color.White;
        save.Location = new Point(99, 3);
        save.Name = "save";
        save.Size = new Size(110, 36);
        save.TabIndex = 0;
        save.Text = "Lưu";
        save.UseVisualStyleBackColor = false;
        // 
        // cancel
        // 
        cancel.BackColor = Color.White;
        cancel.Cursor = Cursors.Hand;
        cancel.DialogResult = DialogResult.Cancel;
        cancel.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        cancel.FlatStyle = FlatStyle.Flat;
        cancel.Font = new Font("Segoe UI", 9F);
        cancel.ForeColor = Color.FromArgb(15, 23, 42);
        cancel.Location = new Point(3, 3);
        cancel.Name = "cancel";
        cancel.Size = new Size(90, 36);
        cancel.TabIndex = 1;
        cancel.Text = "Đóng";
        cancel.UseVisualStyleBackColor = false;
        // 
        // ShiftOptionsDialog
        // 
        BackColor = Color.FromArgb(241, 245, 249);
        CancelButton = cancel;
        ClientSize = new Size(780, 560);
        Controls.Add(layout);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "ShiftOptionsDialog";
        Padding = new Padding(16);
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Ca làm & quầy bán";
        layout.ResumeLayout(false);
        templatesHeader.ResumeLayout(false);
        templatesHeader.PerformLayout();
        templatesActions.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)templates).EndInit();
        terminalsHeader.ResumeLayout(false);
        terminalsHeader.PerformLayout();
        terminalsActions.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)terminals).EndInit();
        footer.ResumeLayout(false);
        footer.PerformLayout();
        buttons.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private TableLayoutPanel layout;
    private Panel templatesHeader;
    private DataGridView templates;
    private Panel terminalsHeader;
    private DataGridView terminals;
    private TableLayoutPanel footer;
    private Label lblTemplates;
    private FlowLayoutPanel templatesActions;
    private Button addTemplate;
    private Button deleteTemplate;
    private DataGridViewTextBoxColumn colTemplatesLabel;
    private DataGridViewTextBoxColumn colTemplatesStart;
    private DataGridViewTextBoxColumn colTemplatesEnd;
    private DataGridViewCheckBoxColumn colTemplatesActive;
    private Label lblTerminals;
    private FlowLayoutPanel terminalsActions;
    private Button addTerminal;
    private Button deleteTerminal;
    private DataGridViewTextBoxColumn colTerminalsCode;
    private DataGridViewTextBoxColumn colTerminalsName;
    private DataGridViewCheckBoxColumn colTerminalsActive;
    private Label hint;
    private FlowLayoutPanel buttons;
    private Button save;
    private Button cancel;
}
