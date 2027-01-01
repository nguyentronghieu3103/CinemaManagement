using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Inventory
{
    partial class UcFnBConcession
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Label lblSupplier;
        private System.Windows.Forms.ComboBox cboSupplier;
        private System.Windows.Forms.Button btnAddImport;
        private System.Windows.Forms.TabControl tabs;
        private System.Windows.Forms.TabPage tabMenu;
        private System.Windows.Forms.TabPage tabHist;
        private System.Windows.Forms.DataGridView gridMenu;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMCode;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMSupplier;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMCat;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMList;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMPromo;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMPos;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMStock;
        private System.Windows.Forms.DataGridViewButtonColumn colMEdit;
        private System.Windows.Forms.DataGridView gridHist;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHCode;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHTime;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHSupplier;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHItem;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHQty;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHTotal;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHBy;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHUnitCost;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHNote;
        private System.Windows.Forms.DataGridViewButtonColumn colHEdit;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHKind;
        private System.Windows.Forms.Panel pnlHistFilter;
        private System.Windows.Forms.TextBox txtHistSearch;
        private System.Windows.Forms.ComboBox cboHistKind;
        private System.Windows.Forms.Label lblHistFrom;
        private System.Windows.Forms.DateTimePicker dtpHistFrom;
        private System.Windows.Forms.Label lblHistTo;
        private System.Windows.Forms.DateTimePicker dtpHistTo;
        private System.Windows.Forms.Button btnHistClear;
        private System.Windows.Forms.Label lblHistCount;
        private System.Windows.Forms.TableLayoutPanel tlpTotals;
        private System.Windows.Forms.Label lblPurchasedCaption;
        private System.Windows.Forms.Label lblPurchased;
        private System.Windows.Forms.Label lblSoldCaption;
        private System.Windows.Forms.Label lblSold;
        private System.Windows.Forms.Label lblStockValueCaption;
        private System.Windows.Forms.Label lblStockValue;
        private System.Windows.Forms.Label lblProfitCaption;
        private System.Windows.Forms.Label lblProfit;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblSupplier = new System.Windows.Forms.Label();
            this.cboSupplier = new System.Windows.Forms.ComboBox();
            this.btnAddImport = new System.Windows.Forms.Button();
            this.tabs = new System.Windows.Forms.TabControl();
            this.tabMenu = new System.Windows.Forms.TabPage();
            this.tabHist = new System.Windows.Forms.TabPage();
            this.gridMenu = new System.Windows.Forms.DataGridView();
            this.colMCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMSupplier = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMCat = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMList = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMPromo = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMPos = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMStock = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMEdit = new System.Windows.Forms.DataGridViewButtonColumn();
            this.gridHist = new System.Windows.Forms.DataGridView();
            this.colHCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHTime = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHSupplier = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHItem = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHQty = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHTotal = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHBy = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHUnitCost = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHNote = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHEdit = new System.Windows.Forms.DataGridViewButtonColumn();
            this.colHKind = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlHistFilter = new System.Windows.Forms.Panel();
            this.txtHistSearch = new System.Windows.Forms.TextBox();
            this.cboHistKind = new System.Windows.Forms.ComboBox();
            this.lblHistFrom = new System.Windows.Forms.Label();
            this.dtpHistFrom = new System.Windows.Forms.DateTimePicker();
            this.lblHistTo = new System.Windows.Forms.Label();
            this.dtpHistTo = new System.Windows.Forms.DateTimePicker();
            this.btnHistClear = new System.Windows.Forms.Button();
            this.lblHistCount = new System.Windows.Forms.Label();
            this.pnlHistFilter.SuspendLayout();
            this.tlpTotals = new System.Windows.Forms.TableLayoutPanel();
            this.lblPurchasedCaption = new System.Windows.Forms.Label();
            this.lblPurchased = new System.Windows.Forms.Label();
            this.lblSoldCaption = new System.Windows.Forms.Label();
            this.lblSold = new System.Windows.Forms.Label();
            this.lblStockValueCaption = new System.Windows.Forms.Label();
            this.lblStockValue = new System.Windows.Forms.Label();
            this.lblProfitCaption = new System.Windows.Forms.Label();
            this.lblProfit = new System.Windows.Forms.Label();
            this.tlpTotals.SuspendLayout();
            this.tabs.SuspendLayout();
            this.tabMenu.SuspendLayout();
            this.tabHist.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.gridMenu)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.gridHist)).BeginInit();
            this.SuspendLayout();
            // 
            // UcFnBConcession
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = UiTheme.MainBg;
            this.Controls.Add(this.tabs);
            this.Controls.Add(this.tlpTotals);
            this.Controls.Add(this.btnAddImport);
            this.Controls.Add(this.cboSupplier);
            this.Controls.Add(this.lblSupplier);
            this.Controls.Add(this.lblSubtitle);
            this.Controls.Add(this.lblTitle);
            this.Name = "UcFnBConcession";
            this.Size = new System.Drawing.Size(1100, 760);
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 18F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = UiTheme.TextMain;
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Text = "Qu\u1EA3n l\u00FD B\u1EAFp n\u01B0\u1EDBc && T\u1ED3n kho (F&&B)";
            // 
            // lblSubtitle
            // 
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblSubtitle.ForeColor = UiTheme.TextMuted;
            this.lblSubtitle.Location = new System.Drawing.Point(2, 34);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Text = "Danh m\u1EE5c t\u00E1ch bi\u1EC7t theo 3 nh\u00E0 cung c\u1EA5p c\u1ED1 \u0111\u1ECBnh. \u0110i\u1EC1u ch\u1EC9nh gi\u00E1 b\u00E1n POS v\u00E0 t\u1EA1o phi\u1EBFu nh\u1EADp h\u00E0ng.";
            // 
            // lblSupplier
            // 
            this.lblSupplier.AutoSize = true;
            this.lblSupplier.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblSupplier.ForeColor = UiTheme.TextMain;
            this.lblSupplier.Location = new System.Drawing.Point(0, 62);
            this.lblSupplier.Name = "lblSupplier";
            this.lblSupplier.Text = "Nh\u00E0 cung c\u1EA5p:";
            // 
            // cboSupplier
            // 
            this.cboSupplier.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboSupplier.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.cboSupplier.Location = new System.Drawing.Point(110, 58);
            this.cboSupplier.Name = "cboSupplier";
            this.cboSupplier.Size = new System.Drawing.Size(300, 25);
            this.cboSupplier.TabIndex = 1;
            // 
            // btnAddImport
            // 
            this.btnAddImport.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnAddImport.BackColor = UiTheme.Primary;
            this.btnAddImport.FlatAppearance.BorderSize = 0;
            this.btnAddImport.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAddImport.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnAddImport.ForeColor = UiTheme.CardBg;
            this.btnAddImport.Location = new System.Drawing.Point(900, 52);
            this.btnAddImport.Name = "btnAddImport";
            this.btnAddImport.Size = new System.Drawing.Size(180, 36);
            this.btnAddImport.TabIndex = 2;
            this.btnAddImport.Text = "+ T\u1EA1o Phi\u1EBFu Nh\u1EADp H\u00E0ng";
            this.btnAddImport.UseVisualStyleBackColor = false;
            // 
            // tlpTotals
            // 
            this.tlpTotals.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tlpTotals.BackColor = UiTheme.CardBg;
            this.tlpTotals.ColumnCount = 4;
            this.tlpTotals.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpTotals.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpTotals.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpTotals.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpTotals.Controls.Add(this.lblPurchasedCaption, 0, 0);
            this.tlpTotals.Controls.Add(this.lblSoldCaption, 1, 0);
            this.tlpTotals.Controls.Add(this.lblStockValueCaption, 2, 0);
            this.tlpTotals.Controls.Add(this.lblProfitCaption, 3, 0);
            this.tlpTotals.Controls.Add(this.lblPurchased, 0, 1);
            this.tlpTotals.Controls.Add(this.lblSold, 1, 1);
            this.tlpTotals.Controls.Add(this.lblStockValue, 2, 1);
            this.tlpTotals.Controls.Add(this.lblProfit, 3, 1);
            this.tlpTotals.Location = new System.Drawing.Point(0, 96);
            this.tlpTotals.Name = "tlpTotals";
            this.tlpTotals.Padding = new System.Windows.Forms.Padding(8, 6, 8, 6);
            this.tlpTotals.RowCount = 2;
            this.tlpTotals.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 42F));
            this.tlpTotals.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 58F));
            this.tlpTotals.Size = new System.Drawing.Size(1080, 66);
            this.tlpTotals.TabIndex = 4;
            // 
            // lblPurchasedCaption
            // 
            this.lblPurchasedCaption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblPurchasedCaption.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblPurchasedCaption.ForeColor = UiTheme.TextMuted;
            this.lblPurchasedCaption.Name = "lblPurchasedCaption";
            this.lblPurchasedCaption.Text = "T\u1ED5ng ti\u1EC1n nh\u1EADp";
            this.lblPurchasedCaption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // lblPurchased
            // 
            this.lblPurchased.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblPurchased.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
            this.lblPurchased.ForeColor = UiTheme.TextMain;
            this.lblPurchased.Name = "lblPurchased";
            this.lblPurchased.Text = "\u2014";
            this.lblPurchased.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // lblSoldCaption
            // 
            this.lblSoldCaption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblSoldCaption.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblSoldCaption.ForeColor = UiTheme.TextMuted;
            this.lblSoldCaption.Name = "lblSoldCaption";
            this.lblSoldCaption.Text = "T\u1ED5ng ti\u1EC1n b\u00E1n (\u0111\u00E3 tr\u1EEB ho\u00E0n)";
            this.lblSoldCaption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // lblSold
            // 
            this.lblSold.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblSold.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
            this.lblSold.ForeColor = UiTheme.Primary;
            this.lblSold.Name = "lblSold";
            this.lblSold.Text = "\u2014";
            this.lblSold.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // lblStockValueCaption
            // 
            this.lblStockValueCaption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblStockValueCaption.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblStockValueCaption.ForeColor = UiTheme.TextMuted;
            this.lblStockValueCaption.Name = "lblStockValueCaption";
            this.lblStockValueCaption.Text = "H\u00E0ng c\u00F2n trong kho (gi\u00E1 nh\u1EADp)";
            this.lblStockValueCaption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // lblStockValue
            // 
            this.lblStockValue.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblStockValue.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
            this.lblStockValue.ForeColor = UiTheme.TextMain;
            this.lblStockValue.Name = "lblStockValue";
            this.lblStockValue.Text = "\u2014";
            this.lblStockValue.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // lblProfitCaption
            // 
            this.lblProfitCaption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblProfitCaption.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblProfitCaption.ForeColor = UiTheme.TextMuted;
            this.lblProfitCaption.Name = "lblProfitCaption";
            this.lblProfitCaption.Text = "L\u1EDDi = B\u00E1n \u2212 Nh\u1EADp + C\u00F2n kho";
            this.lblProfitCaption.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // lblProfit
            // 
            this.lblProfit.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblProfit.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
            this.lblProfit.ForeColor = UiTheme.Success;
            this.lblProfit.Name = "lblProfit";
            this.lblProfit.Text = "\u2014";
            this.lblProfit.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // tabs
            // 
            this.tabs.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tabs.Controls.Add(this.tabMenu);
            this.tabs.Controls.Add(this.tabHist);
            this.tabs.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.tabs.Location = new System.Drawing.Point(0, 172);
            this.tabs.Name = "tabs";
            this.tabs.Padding = new System.Drawing.Point(14, 7);
            this.tabs.SelectedIndex = 0;
            this.tabs.Size = new System.Drawing.Size(1080, 540);
            this.tabs.TabIndex = 3;
            // 
            // tabMenu
            // 
            this.tabMenu.BackColor = UiTheme.MainBg;
            this.tabMenu.Controls.Add(this.gridMenu);
            this.tabMenu.Location = new System.Drawing.Point(4, 34);
            this.tabMenu.Name = "tabMenu";
            this.tabMenu.Padding = new System.Windows.Forms.Padding(3);
            this.tabMenu.Size = new System.Drawing.Size(1072, 502);
            this.tabMenu.TabIndex = 0;
            this.tabMenu.Text = "Th\u1EF1c \u0110\u01A1n && Gi\u00E1 B\u00E1n";
            // 
            // tabHist
            // 
            this.tabHist.BackColor = UiTheme.MainBg;
            this.tabHist.Controls.Add(this.gridHist);
            this.tabHist.Controls.Add(this.pnlHistFilter);
            this.tabHist.Location = new System.Drawing.Point(4, 34);
            this.tabHist.Name = "tabHist";
            this.tabHist.Padding = new System.Windows.Forms.Padding(3);
            this.tabHist.Size = new System.Drawing.Size(1072, 502);
            this.tabHist.TabIndex = 1;
            this.tabHist.Text = "L\u1ECBch S\u1EED Nh\u1EADp H\u00E0ng";
            // 
            // gridMenu
            // 
            this.gridMenu.AllowUserToAddRows = false;
            this.gridMenu.AllowUserToResizeRows = false;
            this.gridMenu.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.gridMenu.BackgroundColor = UiTheme.CardBg;
            this.gridMenu.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.gridMenu.ColumnHeadersHeight = 38;
            this.gridMenu.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { this.colMCode, this.colMName, this.colMSupplier, this.colMCat, this.colMList, this.colMPromo, this.colMPos, this.colMStock, this.colMEdit });
            this.gridMenu.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridMenu.EnableHeadersVisualStyles = false;
            this.gridMenu.GridColor = UiTheme.Border;
            this.gridMenu.MultiSelect = false;
            this.gridMenu.Name = "gridMenu";
            this.gridMenu.ReadOnly = true;
            this.gridMenu.RowHeadersVisible = false;
            this.gridMenu.RowTemplate.Height = 36;
            this.gridMenu.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.gridMenu.TabIndex = 0;
            this.colMCode.HeaderText = "M\u00E3"; this.colMCode.Name = "colMCode"; this.colMCode.ReadOnly = true; this.colMCode.FillWeight = 45;
            this.colMName.HeaderText = "T\u00EAn M\u00F3n"; this.colMName.Name = "colMName"; this.colMName.ReadOnly = true; this.colMName.FillWeight = 140;
            this.colMSupplier.HeaderText = "Nh\u00E0 Cung C\u1EA5p"; this.colMSupplier.Name = "colMSupplier"; this.colMSupplier.ReadOnly = true; this.colMSupplier.FillWeight = 120;
            this.colMCat.HeaderText = "Ph\u00E2n Lo\u1EA1i"; this.colMCat.Name = "colMCat"; this.colMCat.ReadOnly = true; this.colMCat.FillWeight = 70;
            this.colMList.HeaderText = "Gi\u00E1 Ni\u00EAm Y\u1EBFt"; this.colMList.Name = "colMList"; this.colMList.ReadOnly = true; this.colMList.FillWeight = 80;
            this.colMPromo.HeaderText = "Khuy\u1EBFn M\u00E3i"; this.colMPromo.Name = "colMPromo"; this.colMPromo.ReadOnly = true; this.colMPromo.FillWeight = 70;
            this.colMPos.HeaderText = "Gi\u00E1 Thu POS"; this.colMPos.Name = "colMPos"; this.colMPos.ReadOnly = true; this.colMPos.FillWeight = 80;
            this.colMStock.HeaderText = "T\u1ED3n Kho"; this.colMStock.Name = "colMStock"; this.colMStock.ReadOnly = true; this.colMStock.FillWeight = 55;
            this.colMEdit.HeaderText = "Thao T\u00E1c"; this.colMEdit.Name = "colMEdit"; this.colMEdit.ReadOnly = true; this.colMEdit.Text = "S\u1EEDa Gi\u00E1"; this.colMEdit.UseColumnTextForButtonValue = true; this.colMEdit.FillWeight = 65;
            // 
            // pnlHistFilter
            // 
            this.pnlHistFilter.BackColor = UiTheme.MainBg;
            this.pnlHistFilter.Controls.Add(this.txtHistSearch);
            this.pnlHistFilter.Controls.Add(this.cboHistKind);
            this.pnlHistFilter.Controls.Add(this.lblHistFrom);
            this.pnlHistFilter.Controls.Add(this.dtpHistFrom);
            this.pnlHistFilter.Controls.Add(this.lblHistTo);
            this.pnlHistFilter.Controls.Add(this.dtpHistTo);
            this.pnlHistFilter.Controls.Add(this.btnHistClear);
            this.pnlHistFilter.Controls.Add(this.lblHistCount);
            this.pnlHistFilter.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHistFilter.Location = new System.Drawing.Point(3, 3);
            this.pnlHistFilter.Name = "pnlHistFilter";
            this.pnlHistFilter.Size = new System.Drawing.Size(1066, 42);
            this.pnlHistFilter.TabIndex = 1;
            // 
            // txtHistSearch
            // 
            this.txtHistSearch.Location = new System.Drawing.Point(4, 8);
            this.txtHistSearch.Name = "txtHistSearch";
            this.txtHistSearch.PlaceholderText = "T\u00ECm m\u00F3n, m\u00E3 phi\u1EBFu, NCC, l\u00FD do\u2026";
            this.txtHistSearch.Size = new System.Drawing.Size(230, 24);
            this.txtHistSearch.TabIndex = 0;
            // 
            // cboHistKind
            // 
            this.cboHistKind.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboHistKind.Location = new System.Drawing.Point(242, 8);
            this.cboHistKind.Name = "cboHistKind";
            this.cboHistKind.Size = new System.Drawing.Size(150, 25);
            this.cboHistKind.TabIndex = 1;
            // 
            // lblHistFrom
            // 
            this.lblHistFrom.Location = new System.Drawing.Point(400, 8);
            this.lblHistFrom.Name = "lblHistFrom";
            this.lblHistFrom.Size = new System.Drawing.Size(30, 25);
            this.lblHistFrom.TabIndex = 2;
            this.lblHistFrom.Text = "T\u1EEB";
            this.lblHistFrom.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // dtpHistFrom
            // 
            this.dtpHistFrom.Checked = false;
            this.dtpHistFrom.CustomFormat = "dd/MM/yyyy";
            this.dtpHistFrom.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpHistFrom.Location = new System.Drawing.Point(434, 8);
            this.dtpHistFrom.Name = "dtpHistFrom";
            this.dtpHistFrom.ShowCheckBox = true;
            this.dtpHistFrom.Size = new System.Drawing.Size(130, 24);
            this.dtpHistFrom.TabIndex = 3;
            // 
            // lblHistTo
            // 
            this.lblHistTo.Location = new System.Drawing.Point(568, 8);
            this.lblHistTo.Name = "lblHistTo";
            this.lblHistTo.Size = new System.Drawing.Size(36, 25);
            this.lblHistTo.TabIndex = 4;
            this.lblHistTo.Text = "\u0110\u1EBFn";
            this.lblHistTo.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // dtpHistTo
            // 
            this.dtpHistTo.Checked = false;
            this.dtpHistTo.CustomFormat = "dd/MM/yyyy";
            this.dtpHistTo.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpHistTo.Location = new System.Drawing.Point(608, 8);
            this.dtpHistTo.Name = "dtpHistTo";
            this.dtpHistTo.ShowCheckBox = true;
            this.dtpHistTo.Size = new System.Drawing.Size(130, 24);
            this.dtpHistTo.TabIndex = 5;
            // 
            // btnHistClear
            // 
            this.btnHistClear.BackColor = UiTheme.CardBg;
            this.btnHistClear.FlatAppearance.BorderColor = UiTheme.Border;
            this.btnHistClear.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnHistClear.Location = new System.Drawing.Point(748, 6);
            this.btnHistClear.Name = "btnHistClear";
            this.btnHistClear.Size = new System.Drawing.Size(80, 29);
            this.btnHistClear.TabIndex = 6;
            this.btnHistClear.Text = "X\u00F3a l\u1ECDc";
            this.btnHistClear.UseVisualStyleBackColor = false;
            // 
            // lblHistCount
            // 
            this.lblHistCount.ForeColor = UiTheme.TextMuted;
            this.lblHistCount.Location = new System.Drawing.Point(836, 8);
            this.lblHistCount.Name = "lblHistCount";
            this.lblHistCount.Size = new System.Drawing.Size(226, 25);
            this.lblHistCount.TabIndex = 7;
            this.lblHistCount.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // gridHist
            // 
            this.gridHist.AllowUserToAddRows = false;
            this.gridHist.AllowUserToResizeRows = false;
            this.gridHist.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.gridHist.BackgroundColor = UiTheme.CardBg;
            this.gridHist.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.gridHist.ColumnHeadersHeight = 38;
            this.gridHist.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { this.colHCode, this.colHTime, this.colHKind, this.colHSupplier, this.colHItem, this.colHQty, this.colHUnitCost, this.colHTotal, this.colHBy, this.colHNote, this.colHEdit });
            this.gridHist.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridHist.EnableHeadersVisualStyles = false;
            this.gridHist.GridColor = UiTheme.Border;
            this.gridHist.MultiSelect = false;
            this.gridHist.Name = "gridHist";
            this.gridHist.ReadOnly = true;
            this.gridHist.RowHeadersVisible = false;
            this.gridHist.RowTemplate.Height = 36;
            this.gridHist.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.gridHist.TabIndex = 0;
            this.colHCode.HeaderText = "M\u00E3 Phi\u1EBFu"; this.colHCode.Name = "colHCode"; this.colHCode.ReadOnly = true; this.colHCode.FillWeight = 130;
            this.colHTime.HeaderText = "Th\u1EDDi Gian"; this.colHTime.Name = "colHTime"; this.colHTime.ReadOnly = true; this.colHTime.FillWeight = 105;
            this.colHSupplier.HeaderText = "Nh\u00E0 Cung C\u1EA5p"; this.colHSupplier.Name = "colHSupplier"; this.colHSupplier.ReadOnly = true; this.colHSupplier.FillWeight = 120;
            this.colHKind.HeaderText = "Lo\u1EA1i"; this.colHKind.Name = "colHKind"; this.colHKind.ReadOnly = true; this.colHKind.FillWeight = 115;
            this.colHItem.HeaderText = "M\u1EB7t H\u00E0ng"; this.colHItem.Name = "colHItem"; this.colHItem.ReadOnly = true;
            this.colHQty.HeaderText = "S\u1ED1 L\u01B0\u1EE3ng"; this.colHQty.Name = "colHQty"; this.colHQty.ReadOnly = true; this.colHQty.FillWeight = 85;
            this.colHTotal.HeaderText = "Ti\u1EC1n Nh\u1EADp"; this.colHTotal.Name = "colHTotal"; this.colHTotal.ReadOnly = true; this.colHTotal.FillWeight = 115;
            this.colHBy.HeaderText = "Ng\u01B0\u1EDDi T\u1EA1o"; this.colHBy.Name = "colHBy"; this.colHBy.ReadOnly = true; this.colHBy.FillWeight = 85;
            this.colHUnitCost.HeaderText = "Gi\u00E1 Nh\u1EADp"; this.colHUnitCost.Name = "colHUnitCost"; this.colHUnitCost.ReadOnly = true; this.colHUnitCost.FillWeight = 80;
            this.colHNote.HeaderText = "Ghi ch\u00FA"; this.colHNote.Name = "colHNote"; this.colHNote.ReadOnly = true; this.colHNote.FillWeight = 80;
            this.colHEdit.HeaderText = "Thao T\u00E1c"; this.colHEdit.Name = "colHEdit"; this.colHEdit.ReadOnly = true; this.colHEdit.FillWeight = 85;
            this.pnlHistFilter.ResumeLayout(false);
            this.pnlHistFilter.PerformLayout();
            this.tlpTotals.ResumeLayout(false);
            this.tabs.ResumeLayout(false);
            this.tabMenu.ResumeLayout(false);
            this.tabHist.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.gridMenu)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.gridHist)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
