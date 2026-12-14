using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.ShowtimeManagement
{
    partial class UcScheduleCoordinator
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Label lblSelectedShowtime;
        private System.Windows.Forms.Panel toolbar;
        private System.Windows.Forms.Label lblDate;
        private System.Windows.Forms.DateTimePicker dtpDate;
        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.TabControl tabs;
        private System.Windows.Forms.TabPage tabTl;
        private System.Windows.Forms.TabPage tabPrice;
        private System.Windows.Forms.Panel tl;
        private System.Windows.Forms.Label lblR1; private System.Windows.Forms.Label lblR2; private System.Windows.Forms.Label lblR3;
        private System.Windows.Forms.Panel lineR1; private System.Windows.Forms.Panel lineR2; private System.Windows.Forms.Panel lineR3;
        private System.Windows.Forms.Label t08; private System.Windows.Forms.Label t09; private System.Windows.Forms.Label t10; private System.Windows.Forms.Label t11; private System.Windows.Forms.Label t12; private System.Windows.Forms.Label t13; private System.Windows.Forms.Label t14; private System.Windows.Forms.Label t15; private System.Windows.Forms.Label t16; private System.Windows.Forms.Label t17; private System.Windows.Forms.Label t18; private System.Windows.Forms.Label t19; private System.Windows.Forms.Label t20; private System.Windows.Forms.Label t21; private System.Windows.Forms.Label t22; private System.Windows.Forms.Label t23; private System.Windows.Forms.Label t24;
        private System.Windows.Forms.Panel v08; private System.Windows.Forms.Panel v09; private System.Windows.Forms.Panel v10; private System.Windows.Forms.Panel v11; private System.Windows.Forms.Panel v12; private System.Windows.Forms.Panel v13; private System.Windows.Forms.Panel v14; private System.Windows.Forms.Panel v15; private System.Windows.Forms.Panel v16; private System.Windows.Forms.Panel v17; private System.Windows.Forms.Panel v18; private System.Windows.Forms.Panel v19; private System.Windows.Forms.Panel v20; private System.Windows.Forms.Panel v21; private System.Windows.Forms.Panel v22; private System.Windows.Forms.Panel v23; private System.Windows.Forms.Panel v24;
        private System.Windows.Forms.Panel block1; private System.Windows.Forms.Label block1Lbl;
        private System.Windows.Forms.Panel block2; private System.Windows.Forms.Label block2Lbl;
        private System.Windows.Forms.DataGridView gridPrice;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCode;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRoom;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMovie;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTime;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStd;
        private System.Windows.Forms.DataGridViewTextBoxColumn colVip;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCouple;
        private System.Windows.Forms.DataGridViewTextBoxColumn colExtra;
        private System.Windows.Forms.DataGridViewButtonColumn colEdit;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblSelectedShowtime = new System.Windows.Forms.Label();
            this.toolbar = new System.Windows.Forms.Panel();
            this.lblDate = new System.Windows.Forms.Label();
            this.dtpDate = new System.Windows.Forms.DateTimePicker();
            this.btnAdd = new System.Windows.Forms.Button();
            this.tabs = new System.Windows.Forms.TabControl();
            this.tabTl = new System.Windows.Forms.TabPage();
            this.tabPrice = new System.Windows.Forms.TabPage();
            this.tl = new System.Windows.Forms.Panel();
            this.lblR1 = new System.Windows.Forms.Label(); this.lblR2 = new System.Windows.Forms.Label(); this.lblR3 = new System.Windows.Forms.Label();
            this.lineR1 = new System.Windows.Forms.Panel(); this.lineR2 = new System.Windows.Forms.Panel(); this.lineR3 = new System.Windows.Forms.Panel();
            this.t08 = new System.Windows.Forms.Label(); this.t09 = new System.Windows.Forms.Label(); this.t10 = new System.Windows.Forms.Label(); this.t11 = new System.Windows.Forms.Label(); this.t12 = new System.Windows.Forms.Label(); this.t13 = new System.Windows.Forms.Label(); this.t14 = new System.Windows.Forms.Label(); this.t15 = new System.Windows.Forms.Label(); this.t16 = new System.Windows.Forms.Label(); this.t17 = new System.Windows.Forms.Label(); this.t18 = new System.Windows.Forms.Label(); this.t19 = new System.Windows.Forms.Label(); this.t20 = new System.Windows.Forms.Label(); this.t21 = new System.Windows.Forms.Label(); this.t22 = new System.Windows.Forms.Label(); this.t23 = new System.Windows.Forms.Label(); this.t24 = new System.Windows.Forms.Label();
            this.v08 = new System.Windows.Forms.Panel(); this.v09 = new System.Windows.Forms.Panel(); this.v10 = new System.Windows.Forms.Panel(); this.v11 = new System.Windows.Forms.Panel(); this.v12 = new System.Windows.Forms.Panel(); this.v13 = new System.Windows.Forms.Panel(); this.v14 = new System.Windows.Forms.Panel(); this.v15 = new System.Windows.Forms.Panel(); this.v16 = new System.Windows.Forms.Panel(); this.v17 = new System.Windows.Forms.Panel(); this.v18 = new System.Windows.Forms.Panel(); this.v19 = new System.Windows.Forms.Panel(); this.v20 = new System.Windows.Forms.Panel(); this.v21 = new System.Windows.Forms.Panel(); this.v22 = new System.Windows.Forms.Panel(); this.v23 = new System.Windows.Forms.Panel(); this.v24 = new System.Windows.Forms.Panel();
            this.block1 = new System.Windows.Forms.Panel(); this.block1Lbl = new System.Windows.Forms.Label();
            this.block2 = new System.Windows.Forms.Panel(); this.block2Lbl = new System.Windows.Forms.Label();
            this.gridPrice = new System.Windows.Forms.DataGridView();
            this.colCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRoom = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMovie = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colTime = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStd = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colVip = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCouple = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colExtra = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colEdit = new System.Windows.Forms.DataGridViewButtonColumn();
            this.toolbar.SuspendLayout();
            this.tabs.SuspendLayout();
            this.tabTl.SuspendLayout();
            this.tabPrice.SuspendLayout();
            this.tl.SuspendLayout();
            this.block1.SuspendLayout();
            this.block2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.gridPrice)).BeginInit();
            this.SuspendLayout();
            // 
            // UcScheduleCoordinator
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = UiTheme.MainBg;
            this.Controls.Add(this.tabs);
            this.Controls.Add(this.toolbar);
            this.Controls.Add(this.lblSelectedShowtime);
            this.Controls.Add(this.lblSubtitle);
            this.Controls.Add(this.lblTitle);
            this.Name = "UcScheduleCoordinator";
            this.Size = new System.Drawing.Size(1100, 760);
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 18F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = UiTheme.TextMain;
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Text = "\u0110i\u1EC1u ph\u1ED1i L\u1ECBch chi\u1EBFu && C\u1EA5u h\u00ECnh gi\u00E1";
            // 
            // lblSubtitle
            // 
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblSubtitle.ForeColor = UiTheme.TextMuted;
            this.lblSubtitle.Location = new System.Drawing.Point(2, 34);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Text = "T\u1EF1 \u0111\u1ED9ng t\u00EDnh 20 ph\u00FAt d\u1ECDn r\u1EA1p ch\u1ED1ng tr\u00F9ng gi\u1EDD. Thi\u1EBFt l\u1EADp gi\u00E1 ri\u00EAng cho t\u1EEBng su\u1EA5t.";
            // 
            // toolbar
            // 
            this.toolbar.Controls.Add(this.btnAdd);
            this.toolbar.Controls.Add(this.dtpDate);
            this.toolbar.Controls.Add(this.lblDate);
            this.toolbar.Location = new System.Drawing.Point(0, 64);
            this.toolbar.Name = "toolbar";
            this.toolbar.Size = new System.Drawing.Size(1080, 42);
            this.toolbar.TabIndex = 2;
            // 
            // lblDate
            // 
            this.lblDate.AutoSize = true;
            this.lblDate.ForeColor = UiTheme.TextMain;
            this.lblDate.Location = new System.Drawing.Point(0, 11);
            this.lblDate.Name = "lblDate";
            this.lblDate.Text = "Ng\u00E0y h\u1EA1ch to\u00E1n:";
            // 
            // dtpDate
            // 
            this.dtpDate.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpDate.Location = new System.Drawing.Point(115, 7);
            this.dtpDate.Name = "dtpDate";
            this.dtpDate.Size = new System.Drawing.Size(150, 25);
            this.dtpDate.TabIndex = 1;
            // 
            // btnAdd
            // 
            this.btnAdd.BackColor = UiTheme.Primary;
            this.btnAdd.FlatAppearance.BorderSize = 0;
            this.btnAdd.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAdd.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnAdd.ForeColor = UiTheme.CardBg;
            this.btnAdd.Location = new System.Drawing.Point(270, 4);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(140, 36);
            this.btnAdd.TabIndex = 2;
            this.btnAdd.Text = "+ X\u1EBFp Su\u1EA5t M\u1EDBi";
            this.btnAdd.UseVisualStyleBackColor = false;
            //
            // lblSelectedShowtime
            //
            this.lblSelectedShowtime.Anchor = System.Windows.Forms.AnchorStyles.Top |
                System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.lblSelectedShowtime.AutoEllipsis = true;
            this.lblSelectedShowtime.Font = UiTheme.H2;
            this.lblSelectedShowtime.ForeColor = UiTheme.TextMain;
            this.lblSelectedShowtime.Location = new System.Drawing.Point(0, 111);
            this.lblSelectedShowtime.Name = "lblSelectedShowtime";
            this.lblSelectedShowtime.Size = new System.Drawing.Size(1080, 32);
            this.lblSelectedShowtime.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblSelectedShowtime.UseMnemonic = false;
            // 
            // tabs
            // 
            this.tabs.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tabs.Controls.Add(this.tabTl);
            this.tabs.Controls.Add(this.tabPrice);
            this.tabs.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.tabs.Location = new System.Drawing.Point(0, 149);
            this.tabs.Name = "tabs";
            this.tabs.Padding = new System.Drawing.Point(14, 7);
            this.tabs.SelectedIndex = 0;
            this.tabs.Size = new System.Drawing.Size(1080, 490);
            this.tabs.TabIndex = 3;
            // 
            // tabTl
            // 
            this.tabTl.BackColor = UiTheme.MainBg;
            this.tabTl.Controls.Add(this.tl);
            this.tabTl.Location = new System.Drawing.Point(4, 34);
            this.tabTl.Name = "tabTl";
            this.tabTl.Size = new System.Drawing.Size(1072, 452);
            this.tabTl.TabIndex = 0;
            this.tabTl.Text = "L\u1ECBch Timeline";
            // 
            // tabPrice
            // 
            this.tabPrice.BackColor = UiTheme.MainBg;
            this.tabPrice.Controls.Add(this.gridPrice);
            this.tabPrice.Location = new System.Drawing.Point(4, 34);
            this.tabPrice.Name = "tabPrice";
            this.tabPrice.Size = new System.Drawing.Size(1072, 452);
            this.tabPrice.TabIndex = 1;
            this.tabPrice.Text = "B\u1EA3ng Gi\u00E1 && Ph\u1EE5 Thu";
            // 
            // tl
            // 
            this.tl.AutoScroll = true;
            this.tl.BackColor = UiTheme.CardBg;
            this.tl.Paint += UiTheme.DrawCardBorder;
            this.tl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tl.Location = new System.Drawing.Point(0, 0);
            this.tl.Name = "tl";
            this.tl.Size = new System.Drawing.Size(1072, 452);
            this.tl.TabIndex = 0;
            this.tl.Controls.Add(this.block2);
            this.tl.Controls.Add(this.block1);
            this.tl.Controls.Add(this.lineR3); this.tl.Controls.Add(this.lineR2); this.tl.Controls.Add(this.lineR1);
            this.tl.Controls.Add(this.lblR3); this.tl.Controls.Add(this.lblR2); this.tl.Controls.Add(this.lblR1);
            this.tl.Controls.Add(this.v24); this.tl.Controls.Add(this.v23); this.tl.Controls.Add(this.v22); this.tl.Controls.Add(this.v21); this.tl.Controls.Add(this.v20); this.tl.Controls.Add(this.v19); this.tl.Controls.Add(this.v18); this.tl.Controls.Add(this.v17); this.tl.Controls.Add(this.v16); this.tl.Controls.Add(this.v15); this.tl.Controls.Add(this.v14); this.tl.Controls.Add(this.v13); this.tl.Controls.Add(this.v12); this.tl.Controls.Add(this.v11); this.tl.Controls.Add(this.v10); this.tl.Controls.Add(this.v09); this.tl.Controls.Add(this.v08);
            this.tl.Controls.Add(this.t24); this.tl.Controls.Add(this.t23); this.tl.Controls.Add(this.t22); this.tl.Controls.Add(this.t21); this.tl.Controls.Add(this.t20); this.tl.Controls.Add(this.t19); this.tl.Controls.Add(this.t18); this.tl.Controls.Add(this.t17); this.tl.Controls.Add(this.t16); this.tl.Controls.Add(this.t15); this.tl.Controls.Add(this.t14); this.tl.Controls.Add(this.t13); this.tl.Controls.Add(this.t12); this.tl.Controls.Add(this.t11); this.tl.Controls.Add(this.t10); this.tl.Controls.Add(this.t09); this.tl.Controls.Add(this.t08);
            this.SetupTime(this.t08, this.v08, "08:00", 80);
            this.SetupTime(this.t09, this.v09, "09:00", 140);
            this.SetupTime(this.t10, this.v10, "10:00", 200);
            this.SetupTime(this.t11, this.v11, "11:00", 260);
            this.SetupTime(this.t12, this.v12, "12:00", 320);
            this.SetupTime(this.t13, this.v13, "13:00", 380);
            this.SetupTime(this.t14, this.v14, "14:00", 440);
            this.SetupTime(this.t15, this.v15, "15:00", 500);
            this.SetupTime(this.t16, this.v16, "16:00", 560);
            this.SetupTime(this.t17, this.v17, "17:00", 620);
            this.SetupTime(this.t18, this.v18, "18:00", 680);
            this.SetupTime(this.t19, this.v19, "19:00", 740);
            this.SetupTime(this.t20, this.v20, "20:00", 800);
            this.SetupTime(this.t21, this.v21, "21:00", 860);
            this.SetupTime(this.t22, this.v22, "22:00", 920);
            this.SetupTime(this.t23, this.v23, "23:00", 980);
            this.SetupTime(this.t24, this.v24, "24:00", 1040);
            this.SetupRoom(this.lblR1, this.lineR1, "Ph\u00F2ng 01 (2D)", 52);
            this.SetupRoom(this.lblR2, this.lineR2, "Ph\u00F2ng 02 (3D)", 130);
            this.SetupRoom(this.lblR3, this.lineR3, "Ph\u00F2ng 03 (2D)", 208);
            this.block1.BackColor = UiTheme.Primary;
            this.block1.Controls.Add(this.block1Lbl);
            this.block1.Location = new System.Drawing.Point(140, 60);
            this.block1.Name = "block1";
            this.block1.Size = new System.Drawing.Size(190, 48);
            this.block1.TabIndex = 50;
            this.block1Lbl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.block1Lbl.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.block1Lbl.ForeColor = UiTheme.CardBg;
            this.block1Lbl.Padding = new System.Windows.Forms.Padding(6, 4, 0, 0);
            this.block1Lbl.Text = "Dune: Part Two\r\n09:00-12:06 (+20p)";
            this.block2.BackColor = UiTheme.Amber;
            this.block2.Controls.Add(this.block2Lbl);
            this.block2.Location = new System.Drawing.Point(440, 138);
            this.block2.Name = "block2";
            this.block2.Size = new System.Drawing.Size(160, 48);
            this.block2.TabIndex = 51;
            this.block2Lbl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.block2Lbl.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
            this.block2Lbl.ForeColor = UiTheme.TextMain;
            this.block2Lbl.Padding = new System.Windows.Forms.Padding(6, 4, 0, 0);
            this.block2Lbl.Text = "Mai\r\n14:00-16:31 (+20p)";
            // 
            // gridPrice
            // 
            this.gridPrice.AllowUserToAddRows = false;
            this.gridPrice.AllowUserToResizeRows = false;
            this.gridPrice.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.gridPrice.BackgroundColor = UiTheme.CardBg;
            this.gridPrice.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.gridPrice.ColumnHeadersHeight = 38;
            this.gridPrice.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colCode, this.colRoom, this.colMovie, this.colTime, this.colStd, this.colVip, this.colCouple, this.colExtra, this.colEdit});
            this.gridPrice.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridPrice.EnableHeadersVisualStyles = false;
            this.gridPrice.GridColor = UiTheme.Border;
            this.gridPrice.MultiSelect = false;
            this.gridPrice.Name = "gridPrice";
            this.gridPrice.ReadOnly = true;
            this.gridPrice.RowHeadersVisible = false;
            this.gridPrice.RowTemplate.Height = 34;
            this.gridPrice.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.gridPrice.TabIndex = 0;
            this.colCode.HeaderText = "M\u00E3 Su\u1EA5t"; this.colCode.Name = "colCode"; this.colCode.ReadOnly = true;
            this.colRoom.HeaderText = "Ph\u00F2ng"; this.colRoom.Name = "colRoom"; this.colRoom.ReadOnly = true;
            this.colMovie.HeaderText = "Phim"; this.colMovie.Name = "colMovie"; this.colMovie.ReadOnly = true;
            this.colTime.HeaderText = "Gi\u1EDD Chi\u1EBFu"; this.colTime.Name = "colTime"; this.colTime.ReadOnly = true;
            this.colStd.HeaderText = "Gi\u00E1 Gh\u1EBF Th\u01B0\u1EDDng"; this.colStd.Name = "colStd"; this.colStd.ReadOnly = true;
            this.colVip.HeaderText = "Gi\u00E1 Gh\u1EBF VIP"; this.colVip.Name = "colVip"; this.colVip.ReadOnly = true;
            this.colCouple.HeaderText = "Gi\u00E1 Gh\u1EBF \u0110\u00F4i"; this.colCouple.Name = "colCouple"; this.colCouple.ReadOnly = true;
            this.colExtra.HeaderText = "Ph\u1EE5 Thu"; this.colExtra.Name = "colExtra"; this.colExtra.ReadOnly = true;
            this.colEdit.HeaderText = ""; this.colEdit.Name = "colEdit"; this.colEdit.ReadOnly = true; this.colEdit.Text = "\u0110\u1ECBnh Gi\u00E1 Ngay"; this.colEdit.UseColumnTextForButtonValue = true; this.colEdit.FlatStyle = System.Windows.Forms.FlatStyle.Flat; this.colEdit.DefaultCellStyle.BackColor = UiTheme.MainBg; this.colEdit.DefaultCellStyle.ForeColor = UiTheme.Primary; this.colEdit.DefaultCellStyle.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.toolbar.ResumeLayout(false);
            this.toolbar.PerformLayout();
            this.tabs.ResumeLayout(false);
            this.tabTl.ResumeLayout(false);
            this.tabPrice.ResumeLayout(false);
            this.tl.ResumeLayout(false);
            this.tl.PerformLayout();
            this.block1.ResumeLayout(false);
            this.block2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.gridPrice)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private void SetupTime(System.Windows.Forms.Label lbl, System.Windows.Forms.Panel line, string text, int x)
        {
            lbl.AutoSize = true;
            lbl.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            lbl.ForeColor = UiTheme.TextMuted;
            lbl.Location = new System.Drawing.Point(x - 15, 10);
            lbl.Name = "t" + text.Replace(":", "");
            lbl.Text = text;
            line.BackColor = UiTheme.Border;
            line.Location = new System.Drawing.Point(x, 30);
            line.Name = "v" + text.Replace(":", "");
            line.Size = new System.Drawing.Size(1, 280);
        }

        private void SetupRoom(System.Windows.Forms.Label lbl, System.Windows.Forms.Panel line, string text, int y)
        {
            lbl.AutoSize = true;
            lbl.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            lbl.ForeColor = UiTheme.TextMain;
            lbl.Location = new System.Drawing.Point(10, y + 14);
            lbl.Name = "lbl" + text.Replace(" ", "").Replace("(", "").Replace(")", "");
            lbl.Text = text;
            line.BackColor = UiTheme.Border;
            line.Location = new System.Drawing.Point(80, y + 58);
            line.Name = "line" + text.Replace(" ", "").Replace("(", "").Replace(")", "");
            line.Size = new System.Drawing.Size(980, 1);
        }
    }
}
