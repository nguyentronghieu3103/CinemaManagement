namespace Cinema.WinForms.Features.Administration;

partial class AuditLogView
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
        listCard = new Panel();
        grid = new DataGridView();
        colTime = new DataGridViewTextBoxColumn();
        colActor = new DataGridViewTextBoxColumn();
        colAction = new DataGridViewTextBoxColumn();
        colEntity = new DataGridViewTextBoxColumn();
        pager = new FlowLayoutPanel();
        next = new Button();
        pageLabel = new Label();
        prev = new Button();
        dateBar = new FlowLayoutPanel();
        lblFrom = new Label();
        from = new DateTimePicker();
        hintLblFrom = new Label();
        to = new DateTimePicker();
        refreshStatus = new Label();
        toolbar = new FlowLayoutPanel();
        action = new ComboBox();
        user = new TextBox();
        filter = new Button();
        refresh = new Button();
        splitter = new Splitter();
        detailCard = new Panel();
        lblDetailCard = new Label();
        fields = new TableLayoutPanel();
        lblActorValue = new Label();
        actorValue = new Label();
        lblActionValue = new Label();
        actionValue = new Label();
        lblEntityValue = new Label();
        entityValue = new Label();
        lblTimeValue = new Label();
        timeValue = new Label();
        lblDetails = new Label();
        details = new TextBox();
        Body.SuspendLayout();
        listCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pager.SuspendLayout();
        dateBar.SuspendLayout();
        toolbar.SuspendLayout();
        detailCard.SuspendLayout();
        fields.SuspendLayout();
        SuspendLayout();
        // 
        // Body
        // 
        Body.Controls.Add(listCard);
        Body.Controls.Add(splitter);
        Body.Controls.Add(detailCard);
        Body.Size = new Size(1232, 603);
        // 
        // listCard
        // 
        listCard.BackColor = Color.White;
        listCard.Controls.Add(grid);
        listCard.Controls.Add(pager);
        listCard.Controls.Add(dateBar);
        listCard.Controls.Add(toolbar);
        listCard.Dock = DockStyle.Fill;
        listCard.Location = new Point(0, 0);
        listCard.Name = "listCard";
        listCard.Padding = new Padding(18, 16, 18, 16);
        listCard.Size = new Size(880, 603);
        listCard.TabIndex = 0;
        // 
        // grid
        // 
        grid.AllowUserToAddRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle1.BackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle1.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        dataGridViewCellStyle1.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle1.SelectionBackColor = Color.FromArgb(241, 245, 249);
        dataGridViewCellStyle1.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle1.WrapMode = DataGridViewTriState.True;
        grid.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
        grid.ColumnHeadersHeight = 38;
        grid.Columns.AddRange(new DataGridViewColumn[] { colTime, colActor, colAction, colEntity });
        dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleLeft;
        dataGridViewCellStyle2.BackColor = Color.White;
        dataGridViewCellStyle2.Font = new Font("Segoe UI", 9.5F);
        dataGridViewCellStyle2.ForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle2.SelectionBackColor = Color.FromArgb(219, 234, 254);
        dataGridViewCellStyle2.SelectionForeColor = Color.FromArgb(15, 23, 42);
        dataGridViewCellStyle2.WrapMode = DataGridViewTriState.False;
        grid.DefaultCellStyle = dataGridViewCellStyle2;
        grid.Dock = DockStyle.Fill;
        grid.EnableHeadersVisualStyles = false;
        grid.Font = new Font("Segoe UI", 9.5F);
        grid.GridColor = Color.FromArgb(226, 232, 240);
        grid.Location = new Point(18, 112);
        grid.MultiSelect = false;
        grid.Name = "grid";
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.RowHeadersWidth = 51;
        grid.RowTemplate.Height = 34;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.Size = new Size(844, 431);
        grid.TabIndex = 0;
        // 
        // colTime
        // 
        colTime.FillWeight = 80F;
        colTime.HeaderText = "Giờ";
        colTime.MinimumWidth = 6;
        colTime.Name = "colTime";
        colTime.ReadOnly = true;
        // 
        // colActor
        // 
        colActor.FillWeight = 70F;
        colActor.HeaderText = "Người dùng";
        colActor.MinimumWidth = 6;
        colActor.Name = "colActor";
        colActor.ReadOnly = true;
        // 
        // colAction
        // 
        colAction.FillWeight = 90F;
        colAction.HeaderText = "Hành động";
        colAction.MinimumWidth = 6;
        colAction.Name = "colAction";
        colAction.ReadOnly = true;
        // 
        // colEntity
        // 
        colEntity.FillWeight = 120F;
        colEntity.HeaderText = "Đối tượng";
        colEntity.MinimumWidth = 6;
        colEntity.Name = "colEntity";
        colEntity.ReadOnly = true;
        // 
        // pager
        // 
        pager.Controls.Add(next);
        pager.Controls.Add(pageLabel);
        pager.Controls.Add(prev);
        pager.Dock = DockStyle.Bottom;
        pager.FlowDirection = FlowDirection.RightToLeft;
        pager.Location = new Point(18, 543);
        pager.Name = "pager";
        pager.Padding = new Padding(0, 6, 0, 0);
        pager.Size = new Size(844, 44);
        pager.TabIndex = 1;
        // 
        // next
        // 
        next.BackColor = Color.White;
        next.Cursor = Cursors.Hand;
        next.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        next.FlatStyle = FlatStyle.Flat;
        next.Font = new Font("Segoe UI", 9F);
        next.ForeColor = Color.FromArgb(15, 23, 42);
        next.Location = new Point(796, 6);
        next.Margin = new Padding(0, 0, 8, 0);
        next.Name = "next";
        next.Size = new Size(40, 36);
        next.TabIndex = 0;
        next.Text = "›";
        next.UseVisualStyleBackColor = false;
        // 
        // pageLabel
        // 
        pageLabel.AutoSize = true;
        pageLabel.ForeColor = Color.FromArgb(100, 116, 139);
        pageLabel.Location = new Point(788, 16);
        pageLabel.Margin = new Padding(8, 10, 8, 0);
        pageLabel.Name = "pageLabel";
        pageLabel.Size = new Size(0, 21);
        pageLabel.TabIndex = 1;
        // 
        // prev
        // 
        prev.BackColor = Color.White;
        prev.Cursor = Cursors.Hand;
        prev.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        prev.FlatStyle = FlatStyle.Flat;
        prev.Font = new Font("Segoe UI", 9F);
        prev.ForeColor = Color.FromArgb(15, 23, 42);
        prev.Location = new Point(732, 6);
        prev.Margin = new Padding(0, 0, 8, 0);
        prev.Name = "prev";
        prev.Size = new Size(40, 36);
        prev.TabIndex = 2;
        prev.Text = "‹";
        prev.UseVisualStyleBackColor = false;
        // 
        // dateBar
        // 
        dateBar.BackColor = Color.Transparent;
        dateBar.Controls.Add(lblFrom);
        dateBar.Controls.Add(from);
        dateBar.Controls.Add(hintLblFrom);
        dateBar.Controls.Add(to);
        dateBar.Controls.Add(refreshStatus);
        dateBar.Dock = DockStyle.Top;
        dateBar.Location = new Point(18, 64);
        dateBar.Name = "dateBar";
        dateBar.Padding = new Padding(0, 0, 0, 8);
        dateBar.Size = new Size(844, 48);
        dateBar.TabIndex = 2;
        dateBar.WrapContents = false;
        // 
        // lblFrom
        // 
        lblFrom.AutoSize = true;
        lblFrom.ForeColor = Color.FromArgb(100, 116, 139);
        lblFrom.Location = new Point(0, 10);
        lblFrom.Margin = new Padding(0, 10, 6, 0);
        lblFrom.Name = "lblFrom";
        lblFrom.Size = new Size(65, 21);
        lblFrom.TabIndex = 0;
        lblFrom.Text = "Từ ngày";
        // 
        // from
        // 
        from.Checked = false;
        from.CustomFormat = "dd/MM/yyyy";
        from.Font = new Font("Segoe UI", 9.5F);
        from.Format = DateTimePickerFormat.Custom;
        from.Location = new Point(71, 6);
        from.Margin = new Padding(0, 6, 12, 0);
        from.Name = "from";
        from.ShowCheckBox = true;
        from.Size = new Size(140, 29);
        from.TabIndex = 1;
        // 
        // hintLblFrom
        // 
        hintLblFrom.AutoSize = true;
        hintLblFrom.ForeColor = Color.FromArgb(100, 116, 139);
        hintLblFrom.Location = new Point(223, 10);
        hintLblFrom.Margin = new Padding(0, 10, 6, 0);
        hintLblFrom.Name = "hintLblFrom";
        hintLblFrom.Size = new Size(76, 21);
        hintLblFrom.TabIndex = 2;
        hintLblFrom.Text = "Đến ngày";
        // 
        // to
        // 
        to.Checked = false;
        to.CustomFormat = "dd/MM/yyyy";
        to.Font = new Font("Segoe UI", 9.5F);
        to.Format = DateTimePickerFormat.Custom;
        to.Location = new Point(305, 6);
        to.Margin = new Padding(0, 6, 12, 0);
        to.Name = "to";
        to.ShowCheckBox = true;
        to.Size = new Size(140, 29);
        to.TabIndex = 3;
        // 
        // refreshStatus
        // 
        refreshStatus.AutoSize = true;
        refreshStatus.Font = new Font("Segoe UI", 8.5F);
        refreshStatus.ForeColor = Color.FromArgb(100, 116, 139);
        refreshStatus.Location = new Point(465, 10);
        refreshStatus.Margin = new Padding(8, 10, 0, 0);
        refreshStatus.Name = "refreshStatus";
        refreshStatus.Size = new Size(0, 20);
        refreshStatus.TabIndex = 4;
        // 
        // toolbar
        // 
        toolbar.BackColor = Color.Transparent;
        toolbar.Controls.Add(action);
        toolbar.Controls.Add(user);
        toolbar.Controls.Add(filter);
        toolbar.Controls.Add(refresh);
        toolbar.Dock = DockStyle.Top;
        toolbar.Location = new Point(18, 16);
        toolbar.Name = "toolbar";
        toolbar.Padding = new Padding(0, 0, 0, 8);
        toolbar.Size = new Size(844, 48);
        toolbar.TabIndex = 3;
        toolbar.WrapContents = false;
        // 
        // action
        // 
        action.DropDownStyle = ComboBoxStyle.DropDownList;
        action.Font = new Font("Segoe UI", 9.5F);
        action.Location = new Point(0, 4);
        action.Margin = new Padding(0, 4, 8, 0);
        action.MaxDropDownItems = 20;
        action.Name = "action";
        action.Size = new Size(230, 29);
        action.TabIndex = 0;
        // 
        // user
        // 
        user.Location = new Point(238, 6);
        user.Margin = new Padding(0, 6, 8, 0);
        user.MaxLength = 100;
        user.Name = "user";
        user.PlaceholderText = "Tên hoặc tài khoản";
        user.Size = new Size(190, 29);
        user.TabIndex = 1;
        // 
        // filter
        // 
        filter.BackColor = Color.FromArgb(37, 99, 235);
        filter.Cursor = Cursors.Hand;
        filter.FlatAppearance.BorderSize = 0;
        filter.FlatStyle = FlatStyle.Flat;
        filter.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        filter.ForeColor = Color.White;
        filter.Location = new Point(436, 0);
        filter.Margin = new Padding(0, 0, 8, 0);
        filter.Name = "filter";
        filter.Size = new Size(70, 36);
        filter.TabIndex = 2;
        filter.Text = "Lọc";
        filter.UseVisualStyleBackColor = false;
        // 
        // refresh
        // 
        refresh.BackColor = Color.White;
        refresh.Cursor = Cursors.Hand;
        refresh.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
        refresh.FlatStyle = FlatStyle.Flat;
        refresh.Font = new Font("Segoe UI", 9F);
        refresh.ForeColor = Color.FromArgb(15, 23, 42);
        refresh.Location = new Point(514, 0);
        refresh.Margin = new Padding(0, 0, 8, 0);
        refresh.Name = "refresh";
        refresh.Size = new Size(95, 36);
        refresh.TabIndex = 3;
        refresh.Text = "Làm mới";
        refresh.UseVisualStyleBackColor = false;
        // 
        // splitter
        // 
        splitter.BackColor = Color.FromArgb(241, 245, 249);
        splitter.Cursor = Cursors.VSplit;
        splitter.Dock = DockStyle.Right;
        splitter.Location = new Point(880, 0);
        splitter.MinExtra = 360;
        splitter.MinSize = 300;
        splitter.Name = "splitter";
        splitter.Size = new Size(12, 603);
        splitter.TabIndex = 1;
        splitter.TabStop = false;
        // 
        // detailCard
        // 
        detailCard.BackColor = Color.White;
        detailCard.Controls.Add(lblDetailCard);
        detailCard.Controls.Add(fields);
        detailCard.Dock = DockStyle.Right;
        detailCard.Location = new Point(892, 0);
        detailCard.Name = "detailCard";
        detailCard.Padding = new Padding(18, 50, 18, 16);
        detailCard.Size = new Size(340, 603);
        detailCard.TabIndex = 2;
        // 
        // lblDetailCard
        // 
        lblDetailCard.AutoSize = true;
        lblDetailCard.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblDetailCard.ForeColor = Color.FromArgb(15, 23, 42);
        lblDetailCard.Location = new Point(18, 18);
        lblDetailCard.Name = "lblDetailCard";
        lblDetailCard.Size = new Size(168, 23);
        lblDetailCard.TabIndex = 0;
        lblDetailCard.Text = "CHI TIẾT THAO TÁC";
        lblDetailCard.UseMnemonic = false;
        // 
        // fields
        // 
        fields.AutoSize = true;
        fields.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        fields.BackColor = Color.Transparent;
        fields.ColumnCount = 1;
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        fields.Controls.Add(lblActorValue, 0, 0);
        fields.Controls.Add(actorValue, 0, 1);
        fields.Controls.Add(lblActionValue, 0, 2);
        fields.Controls.Add(actionValue, 0, 3);
        fields.Controls.Add(lblEntityValue, 0, 4);
        fields.Controls.Add(entityValue, 0, 5);
        fields.Controls.Add(lblTimeValue, 0, 6);
        fields.Controls.Add(timeValue, 0, 7);
        fields.Controls.Add(lblDetails, 0, 8);
        fields.Controls.Add(details, 0, 9);
        fields.Dock = DockStyle.Top;
        fields.Location = new Point(18, 50);
        fields.Name = "fields";
        fields.RowCount = 10;
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.RowStyles.Add(new RowStyle());
        fields.Size = new Size(304, 512);
        fields.TabIndex = 1;
        // 
        // lblActorValue
        // 
        lblActorValue.AutoSize = true;
        lblActorValue.Font = new Font("Segoe UI", 8.5F);
        lblActorValue.ForeColor = Color.FromArgb(100, 116, 139);
        lblActorValue.Location = new Point(0, 8);
        lblActorValue.Margin = new Padding(0, 8, 0, 2);
        lblActorValue.Name = "lblActorValue";
        lblActorValue.Size = new Size(116, 20);
        lblActorValue.TabIndex = 0;
        lblActorValue.Text = "Người thực hiện";
        lblActorValue.UseMnemonic = false;
        // 
        // actorValue
        // 
        actorValue.AutoSize = true;
        actorValue.Dock = DockStyle.Top;
        actorValue.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        actorValue.ForeColor = Color.FromArgb(15, 23, 42);
        actorValue.Location = new Point(0, 30);
        actorValue.Margin = new Padding(0, 0, 0, 2);
        actorValue.Name = "actorValue";
        actorValue.Size = new Size(304, 23);
        actorValue.TabIndex = 1;
        actorValue.Text = "—";
        // 
        // lblActionValue
        // 
        lblActionValue.AutoSize = true;
        lblActionValue.Font = new Font("Segoe UI", 8.5F);
        lblActionValue.ForeColor = Color.FromArgb(100, 116, 139);
        lblActionValue.Location = new Point(0, 63);
        lblActionValue.Margin = new Padding(0, 8, 0, 2);
        lblActionValue.Name = "lblActionValue";
        lblActionValue.Size = new Size(83, 20);
        lblActionValue.TabIndex = 2;
        lblActionValue.Text = "Hành động";
        lblActionValue.UseMnemonic = false;
        // 
        // actionValue
        // 
        actionValue.AutoSize = true;
        actionValue.Dock = DockStyle.Top;
        actionValue.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        actionValue.ForeColor = Color.FromArgb(15, 23, 42);
        actionValue.Location = new Point(0, 85);
        actionValue.Margin = new Padding(0, 0, 0, 2);
        actionValue.Name = "actionValue";
        actionValue.Size = new Size(304, 23);
        actionValue.TabIndex = 3;
        actionValue.Text = "—";
        // 
        // lblEntityValue
        // 
        lblEntityValue.AutoSize = true;
        lblEntityValue.Font = new Font("Segoe UI", 8.5F);
        lblEntityValue.ForeColor = Color.FromArgb(100, 116, 139);
        lblEntityValue.Location = new Point(0, 118);
        lblEntityValue.Margin = new Padding(0, 8, 0, 2);
        lblEntityValue.Name = "lblEntityValue";
        lblEntityValue.Size = new Size(77, 20);
        lblEntityValue.TabIndex = 4;
        lblEntityValue.Text = "Đối tượng";
        lblEntityValue.UseMnemonic = false;
        // 
        // entityValue
        // 
        entityValue.AutoSize = true;
        entityValue.Dock = DockStyle.Top;
        entityValue.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        entityValue.ForeColor = Color.FromArgb(15, 23, 42);
        entityValue.Location = new Point(0, 140);
        entityValue.Margin = new Padding(0, 0, 0, 2);
        entityValue.Name = "entityValue";
        entityValue.Size = new Size(304, 23);
        entityValue.TabIndex = 5;
        entityValue.Text = "—";
        // 
        // lblTimeValue
        // 
        lblTimeValue.AutoSize = true;
        lblTimeValue.Font = new Font("Segoe UI", 8.5F);
        lblTimeValue.ForeColor = Color.FromArgb(100, 116, 139);
        lblTimeValue.Location = new Point(0, 173);
        lblTimeValue.Margin = new Padding(0, 8, 0, 2);
        lblTimeValue.Name = "lblTimeValue";
        lblTimeValue.Size = new Size(71, 20);
        lblTimeValue.TabIndex = 6;
        lblTimeValue.Text = "Thời gian";
        lblTimeValue.UseMnemonic = false;
        // 
        // timeValue
        // 
        timeValue.AutoSize = true;
        timeValue.Dock = DockStyle.Top;
        timeValue.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        timeValue.ForeColor = Color.FromArgb(15, 23, 42);
        timeValue.Location = new Point(0, 195);
        timeValue.Margin = new Padding(0, 0, 0, 2);
        timeValue.Name = "timeValue";
        timeValue.Size = new Size(304, 23);
        timeValue.TabIndex = 7;
        timeValue.Text = "—";
        // 
        // lblDetails
        // 
        lblDetails.AutoSize = true;
        lblDetails.Font = new Font("Segoe UI", 8.5F);
        lblDetails.ForeColor = Color.FromArgb(100, 116, 139);
        lblDetails.Location = new Point(0, 228);
        lblDetails.Margin = new Padding(0, 8, 0, 2);
        lblDetails.Name = "lblDetails";
        lblDetails.Size = new Size(106, 20);
        lblDetails.TabIndex = 8;
        lblDetails.Text = "Dữ liệu chi tiết";
        lblDetails.UseMnemonic = false;
        // 
        // details
        // 
        details.BackColor = Color.FromArgb(241, 245, 249);
        details.BorderStyle = BorderStyle.None;
        details.Dock = DockStyle.Top;
        details.Font = new Font("Segoe UI", 9.5F);
        details.Location = new Point(0, 250);
        details.Margin = new Padding(0, 0, 0, 2);
        details.Multiline = true;
        details.Name = "details";
        details.ReadOnly = true;
        details.ScrollBars = ScrollBars.Vertical;
        details.Size = new Size(304, 260);
        details.TabIndex = 9;
        // 
        // AuditLogView
        // 
        Name = "AuditLogView";
        PageTitle = "Nhật ký hoạt động (Audit log)";
        Size = new Size(1232, 651);
        Body.ResumeLayout(false);
        listCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pager.ResumeLayout(false);
        pager.PerformLayout();
        dateBar.ResumeLayout(false);
        dateBar.PerformLayout();
        toolbar.ResumeLayout(false);
        toolbar.PerformLayout();
        detailCard.ResumeLayout(false);
        detailCard.PerformLayout();
        fields.ResumeLayout(false);
        fields.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel listCard;
    private Splitter splitter;
    private Panel detailCard;
    private DataGridView grid;
    private FlowLayoutPanel pager;
    private FlowLayoutPanel dateBar;
    private FlowLayoutPanel toolbar;
    private DataGridViewTextBoxColumn colTime;
    private DataGridViewTextBoxColumn colActor;
    private DataGridViewTextBoxColumn colAction;
    private DataGridViewTextBoxColumn colEntity;
    private Button next;
    private Label pageLabel;
    private Button prev;
    private Label lblFrom;
    private DateTimePicker from;
    private Label hintLblFrom;
    private DateTimePicker to;
    private Label refreshStatus;
    private ComboBox action;
    private TextBox user;
    private Button filter;
    private Button refresh;
    private Label lblDetailCard;
    private TableLayoutPanel fields;
    private Label lblActorValue;
    private Label actorValue;
    private Label lblActionValue;
    private Label actionValue;
    private Label lblEntityValue;
    private Label entityValue;
    private Label lblTimeValue;
    private Label timeValue;
    private Label lblDetails;
    private TextBox details;
}
