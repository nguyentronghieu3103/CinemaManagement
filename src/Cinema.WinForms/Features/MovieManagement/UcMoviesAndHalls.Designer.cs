using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.MovieManagement
{
    partial class UcMoviesAndHalls
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Label lblDate;
        private System.Windows.Forms.DateTimePicker dtpDate;
        private System.Windows.Forms.Panel movieCard;
        private System.Windows.Forms.Label lblMovieCardTitle;
        private System.Windows.Forms.DataGridView gridMovies;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCode;
        private System.Windows.Forms.DataGridViewTextBoxColumn colName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDur;
        private System.Windows.Forms.DataGridViewTextBoxColumn colGenre;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAge;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRange;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStatus;
        private System.Windows.Forms.Label lblHalls;
        private System.Windows.Forms.TableLayoutPanel tlpHalls;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblDate = new System.Windows.Forms.Label();
            this.dtpDate = new System.Windows.Forms.DateTimePicker();
            this.movieCard = new System.Windows.Forms.Panel();
            this.lblMovieCardTitle = new System.Windows.Forms.Label();
            this.gridMovies = new System.Windows.Forms.DataGridView();
            this.colCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDur = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colGenre = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAge = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRange = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblHalls = new System.Windows.Forms.Label();
            this.tlpHalls = new System.Windows.Forms.TableLayoutPanel();
            this.movieCard.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.gridMovies)).BeginInit();
            this.tlpHalls.SuspendLayout();
            this.SuspendLayout();
            // 
            // UcMoviesAndHalls
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = UiTheme.MainBg;
            this.Controls.Add(this.tlpHalls);
            this.Controls.Add(this.lblHalls);
            this.Controls.Add(this.movieCard);
            this.Controls.Add(this.dtpDate);
            this.Controls.Add(this.lblDate);
            this.Controls.Add(this.lblSubtitle);
            this.Controls.Add(this.lblTitle);
            this.Name = "UcMoviesAndHalls";
            this.Size = new System.Drawing.Size(1100, 760);
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 18F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = UiTheme.TextMain;
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(320, 32);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Danh m\u1EE5c Phim && Ph\u00F2ng chi\u1EBFu";
            // 
            // lblSubtitle
            // 
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblSubtitle.ForeColor = UiTheme.TextMuted;
            this.lblSubtitle.Location = new System.Drawing.Point(2, 34);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(480, 15);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "D\u1EEF li\u1EC7u master do Admin h\u1EC7 th\u1ED1ng b\u00E0n giao. Qu\u1EA3n l\u00FD theo d\u00F5i \u0111\u1EC3 \u0111i\u1EC1u ph\u1ED1i su\u1EA5t chi\u1EBFu.";
            // 
            // lblDate
            // 
            this.lblDate.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblDate.AutoSize = true;
            this.lblDate.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblDate.ForeColor = UiTheme.TextMain;
            this.lblDate.Location = new System.Drawing.Point(760, 10);
            this.lblDate.Name = "lblDate";
            this.lblDate.Size = new System.Drawing.Size(96, 15);
            this.lblDate.TabIndex = 2;
            this.lblDate.Text = "Ng\u00E0y h\u1EA1ch to\u00E1n:";
            // 
            // dtpDate
            // 
            this.dtpDate.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.dtpDate.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpDate.Location = new System.Drawing.Point(862, 6);
            this.dtpDate.Name = "dtpDate";
            this.dtpDate.Size = new System.Drawing.Size(150, 23);
            this.dtpDate.TabIndex = 3;
            // 
            // movieCard
            // 
            this.movieCard.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.movieCard.BackColor = UiTheme.CardBg;
            this.movieCard.Paint += UiTheme.DrawCardBorder;
            this.movieCard.Controls.Add(this.gridMovies);
            this.movieCard.Controls.Add(this.lblMovieCardTitle);
            this.movieCard.Location = new System.Drawing.Point(0, 68);
            this.movieCard.Name = "movieCard";
            this.movieCard.Size = new System.Drawing.Size(1080, 250);
            this.movieCard.TabIndex = 4;
            // 
            // lblMovieCardTitle
            // 
            this.lblMovieCardTitle.AutoSize = true;
            this.lblMovieCardTitle.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
            this.lblMovieCardTitle.ForeColor = UiTheme.TextMain;
            this.lblMovieCardTitle.Location = new System.Drawing.Point(12, 10);
            this.lblMovieCardTitle.Name = "lblMovieCardTitle";
            this.lblMovieCardTitle.Size = new System.Drawing.Size(230, 25);
            this.lblMovieCardTitle.TabIndex = 0;
            this.lblMovieCardTitle.Text = "Danh m\u1EE5c phim (Admin c\u1EA5p)";
            // 
            // gridMovies
            // 
            this.gridMovies.AllowUserToAddRows = false;
            this.gridMovies.AllowUserToResizeRows = false;
            this.gridMovies.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.gridMovies.BackgroundColor = UiTheme.CardBg;
            this.gridMovies.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.gridMovies.ColumnHeadersHeight = 38;
            this.gridMovies.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colCode,
            this.colName,
            this.colDur,
            this.colGenre,
            this.colAge,
            this.colRange,
            this.colStatus});
            this.gridMovies.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gridMovies.EnableHeadersVisualStyles = false;
            this.gridMovies.GridColor = UiTheme.Border;
            this.gridMovies.Location = new System.Drawing.Point(12, 42);
            this.gridMovies.MultiSelect = false;
            this.gridMovies.Name = "gridMovies";
            this.gridMovies.ReadOnly = true;
            this.gridMovies.RowHeadersVisible = false;
            this.gridMovies.RowTemplate.Height = 34;
            this.gridMovies.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.gridMovies.Size = new System.Drawing.Size(1052, 190);
            this.gridMovies.TabIndex = 1;
            // 
            // colCode
            // 
            this.colCode.HeaderText = "M\u00E3";
            this.colCode.Name = "colCode";
            this.colCode.ReadOnly = true;
            this.colCode.FillWeight = 55F;
            // 
            // colName
            // 
            this.colName.HeaderText = "T\u00EAn Phim";
            this.colName.Name = "colName";
            this.colName.ReadOnly = true;
            this.colName.FillWeight = 160F;
            // 
            // colDur
            // 
            this.colDur.HeaderText = "Th\u1EDDi L\u01B0\u1EE3ng";
            this.colDur.Name = "colDur";
            this.colDur.ReadOnly = true;
            this.colDur.FillWeight = 80F;
            // 
            // colGenre
            // 
            this.colGenre.HeaderText = "Th\u1EC3 Lo\u1EA1i";
            this.colGenre.Name = "colGenre";
            this.colGenre.ReadOnly = true;
            this.colGenre.FillWeight = 120F;
            // 
            // colAge
            // 
            this.colAge.HeaderText = "\u0110\u1ED9 Tu\u1ED5i";
            this.colAge.Name = "colAge";
            this.colAge.ReadOnly = true;
            this.colAge.FillWeight = 70F;
            // 
            // colRange
            // 
            this.colRange.HeaderText = "Th\u1EDDi Gian Chi\u1EBFu H\u1EE3p L\u1EC7";
            this.colRange.Name = "colRange";
            this.colRange.ReadOnly = true;
            this.colRange.FillWeight = 150F;
            // 
            // colStatus
            // 
            this.colStatus.HeaderText = "Tr\u1EA1ng Th\u00E1i";
            this.colStatus.Name = "colStatus";
            this.colStatus.ReadOnly = true;
            this.colStatus.FillWeight = 90F;
            // 
            // lblHalls
            // 
            this.lblHalls.AutoSize = true;
            this.lblHalls.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
            this.lblHalls.ForeColor = UiTheme.TextMain;
            this.lblHalls.Location = new System.Drawing.Point(0, 335);
            this.lblHalls.Name = "lblHalls";
            this.lblHalls.Size = new System.Drawing.Size(290, 25);
            this.lblHalls.TabIndex = 5;
            this.lblHalls.Text = "Danh s\u00E1ch ph\u00F2ng v\u1EADt l\u00FD && S\u01A1 \u0111\u1ED3 gh\u1EBF";
            // 
            // tlpHalls
            // 
            this.tlpHalls.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tlpHalls.ColumnCount = 4;
            this.tlpHalls.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpHalls.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpHalls.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpHalls.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpHalls.Location = new System.Drawing.Point(0, 370);
            this.tlpHalls.Name = "tlpHalls";
            this.tlpHalls.RowCount = 1;
            this.tlpHalls.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpHalls.Size = new System.Drawing.Size(1080, 170);
            this.tlpHalls.TabIndex = 6;
            // 
            this.movieCard.ResumeLayout(false);
            this.movieCard.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.gridMovies)).EndInit();
            this.tlpHalls.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
