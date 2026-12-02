using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Refunds
{
    partial class FrmApprovalQueue
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Panel card;
        private System.Windows.Forms.DataGridView gridQueue;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTicket;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMovie;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSeat;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRefund;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReason;
        private System.Windows.Forms.Button btnApprove;
        private System.Windows.Forms.Button btnReject;
        private System.Windows.Forms.Button btnClose;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            lblTitle = new Label();
            lblSubtitle = new Label();
            card = new Panel();
            gridQueue = new DataGridView();
            colTicket = new DataGridViewTextBoxColumn();
            colMovie = new DataGridViewTextBoxColumn();
            colSeat = new DataGridViewTextBoxColumn();
            colRefund = new DataGridViewTextBoxColumn();
            colReason = new DataGridViewTextBoxColumn();
            btnApprove = new Button();
            btnReject = new Button();
            btnClose = new Button();
            card.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)gridQueue).BeginInit();
            SuspendLayout();
            // 
            // lblTitle
            // 
            lblTitle.AutoSize = true;
            lblTitle.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblTitle.ForeColor = Color.FromArgb(15, 23, 42);
            lblTitle.Location = new Point(24, 18);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(428, 37);
            lblTitle.TabIndex = 7;
            lblTitle.Text = "Hàng đợi duyệt hủy vé khẩn cấp";
            // 
            // lblSubtitle
            // 
            lblSubtitle.AutoSize = true;
            lblSubtitle.Font = new Font("Segoe UI", 9F);
            lblSubtitle.ForeColor = Color.FromArgb(100, 116, 139);
            lblSubtitle.Location = new Point(24, 61);
            lblSubtitle.Name = "lblSubtitle";
            lblSubtitle.Size = new Size(359, 20);
            lblSubtitle.TabIndex = 6;
            lblSubtitle.Text = "Kiểm tra lý do hủy và xử lý hoàn tiền cho khách hàng.";
            // 
            // card
            // 
            card.BackColor = Color.White;
            card.Controls.Add(gridQueue);
            card.Location = new Point(24, 84);
            card.Name = "card";
            card.Size = new Size(932, 360);
            card.TabIndex = 2;
            // 
            // gridQueue
            // 
            gridQueue.AllowUserToAddRows = false;
            gridQueue.AllowUserToResizeRows = false;
            gridQueue.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridQueue.BackgroundColor = Color.White;
            gridQueue.BorderStyle = BorderStyle.None;
            gridQueue.ColumnHeadersHeight = 40;
            gridQueue.Columns.AddRange(new DataGridViewColumn[] { colTicket, colMovie, colSeat, colRefund, colReason });
            gridQueue.Dock = DockStyle.Fill;
            gridQueue.EnableHeadersVisualStyles = false;
            gridQueue.GridColor = Color.FromArgb(226, 232, 240);
            gridQueue.Location = new Point(0, 0);
            gridQueue.MultiSelect = false;
            gridQueue.Name = "gridQueue";
            gridQueue.ReadOnly = true;
            gridQueue.RowHeadersVisible = false;
            gridQueue.RowHeadersWidth = 51;
            gridQueue.RowTemplate.Height = 36;
            gridQueue.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridQueue.Size = new Size(932, 360);
            gridQueue.TabIndex = 0;
            // 
            // colTicket
            // 
            colTicket.FillWeight = 14F;
            colTicket.HeaderText = "Mã vé";
            colTicket.MinimumWidth = 6;
            colTicket.Name = "colTicket";
            colTicket.ReadOnly = true;
            // 
            // colMovie
            // 
            colMovie.FillWeight = 28F;
            colMovie.HeaderText = "Tên phim";
            colMovie.MinimumWidth = 6;
            colMovie.Name = "colMovie";
            colMovie.ReadOnly = true;
            // 
            // colSeat
            // 
            colSeat.FillWeight = 10F;
            colSeat.HeaderText = "Ghế";
            colSeat.MinimumWidth = 6;
            colSeat.Name = "colSeat";
            colSeat.ReadOnly = true;
            // 
            // colRefund
            // 
            colRefund.FillWeight = 16F;
            colRefund.HeaderText = "Số tiền hoàn";
            colRefund.MinimumWidth = 6;
            colRefund.Name = "colRefund";
            colRefund.ReadOnly = true;
            // 
            // colReason
            // 
            colReason.FillWeight = 32F;
            colReason.HeaderText = "Lý do hủy";
            colReason.MinimumWidth = 6;
            colReason.Name = "colReason";
            colReason.ReadOnly = true;
            // 
            // btnApprove
            // 
            btnApprove.BackColor = Color.FromArgb(37, 99, 235);
            btnApprove.FlatAppearance.BorderSize = 0;
            btnApprove.FlatStyle = FlatStyle.Flat;
            btnApprove.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnApprove.ForeColor = Color.White;
            btnApprove.Location = new Point(534, 462);
            btnApprove.Name = "btnApprove";
            btnApprove.Size = new Size(190, 36);
            btnApprove.TabIndex = 3;
            btnApprove.Text = "✔ Chấp Thuận Hoàn Tiền";
            btnApprove.UseVisualStyleBackColor = false;
            // 
            // btnReject
            // 
            btnReject.BackColor = Color.White;
            btnReject.FlatAppearance.BorderColor = Color.FromArgb(220, 38, 38);
            btnReject.FlatStyle = FlatStyle.Flat;
            btnReject.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnReject.ForeColor = Color.FromArgb(220, 38, 38);
            btnReject.Location = new Point(732, 462);
            btnReject.Name = "btnReject";
            btnReject.Size = new Size(120, 36);
            btnReject.TabIndex = 4;
            btnReject.Text = "✖ Từ Chối";
            btnReject.UseVisualStyleBackColor = false;
            // 
            // btnClose
            // 
            btnClose.BackColor = Color.White;
            btnClose.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
            btnClose.FlatStyle = FlatStyle.Flat;
            btnClose.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnClose.ForeColor = Color.FromArgb(100, 116, 139);
            btnClose.Location = new Point(860, 462);
            btnClose.Name = "btnClose";
            btnClose.Size = new Size(96, 36);
            btnClose.TabIndex = 5;
            btnClose.Text = "Đóng";
            btnClose.UseVisualStyleBackColor = false;
            // 
            // FrmApprovalQueue
            // 
            AutoScaleDimensions = new SizeF(9F, 21F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(241, 245, 249);
            ClientSize = new Size(980, 520);
            Controls.Add(btnClose);
            Controls.Add(btnReject);
            Controls.Add(btnApprove);
            Controls.Add(card);
            Controls.Add(lblSubtitle);
            Controls.Add(lblTitle);
            Font = new Font("Segoe UI", 9.5F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "FrmApprovalQueue";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Danh sách duyệt hủy vé";
            card.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)gridQueue).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
