namespace Cinema.WinForms.Controls;

partial class TicketSalesProgressBar
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        layout = new TableLayoutPanel();
        lblStep1 = new Label();
        lblStep2 = new Label();
        lblStep3 = new Label();
        lblStep4 = new Label();
        lblStep5 = new Label();
        layout.SuspendLayout();
        SuspendLayout();
        // 
        // layout
        // 
        layout.ColumnCount = 5;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        layout.Controls.Add(lblStep1, 0, 0);
        layout.Controls.Add(lblStep2, 1, 0);
        layout.Controls.Add(lblStep3, 2, 0);
        layout.Controls.Add(lblStep4, 3, 0);
        layout.Controls.Add(lblStep5, 4, 0);
        layout.Dock = DockStyle.Fill;
        layout.Location = new Point(0, 0);
        layout.Margin = new Padding(0);
        layout.Name = "layout";
        layout.RowCount = 1;
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Size = new Size(1100, 46);
        layout.TabIndex = 0;
        // 
        // lblStep1
        // 
        lblStep1.BackColor = Color.FromArgb(37, 99, 235);
        lblStep1.Dock = DockStyle.Fill;
        lblStep1.ForeColor = Color.White;
        lblStep1.Location = new Point(0, 0);
        lblStep1.Margin = new Padding(0, 0, 6, 0);
        lblStep1.Name = "lblStep1";
        lblStep1.Size = new Size(214, 46);
        lblStep1.TabIndex = 0;
        lblStep1.Text = "1. Chọn suất chiếu";
        lblStep1.TextAlign = ContentAlignment.MiddleCenter;
        lblStep1.UseMnemonic = false;
        // 
        // lblStep2
        // 
        lblStep2.BackColor = Color.FromArgb(226, 232, 240);
        lblStep2.Dock = DockStyle.Fill;
        lblStep2.ForeColor = Color.FromArgb(51, 65, 85);
        lblStep2.Location = new Point(220, 0);
        lblStep2.Margin = new Padding(0, 0, 6, 0);
        lblStep2.Name = "lblStep2";
        lblStep2.Size = new Size(214, 46);
        lblStep2.TabIndex = 1;
        lblStep2.Text = "2. Chọn ghế";
        lblStep2.TextAlign = ContentAlignment.MiddleCenter;
        lblStep2.UseMnemonic = false;
        // 
        // lblStep3
        // 
        lblStep3.BackColor = Color.FromArgb(226, 232, 240);
        lblStep3.Dock = DockStyle.Fill;
        lblStep3.ForeColor = Color.FromArgb(51, 65, 85);
        lblStep3.Location = new Point(440, 0);
        lblStep3.Margin = new Padding(0, 0, 6, 0);
        lblStep3.Name = "lblStep3";
        lblStep3.Size = new Size(214, 46);
        lblStep3.TabIndex = 2;
        lblStep3.Text = "3. Chọn bắp nước";
        lblStep3.TextAlign = ContentAlignment.MiddleCenter;
        lblStep3.UseMnemonic = false;
        // 
        // lblStep4
        // 
        lblStep4.BackColor = Color.FromArgb(226, 232, 240);
        lblStep4.Dock = DockStyle.Fill;
        lblStep4.ForeColor = Color.FromArgb(51, 65, 85);
        lblStep4.Location = new Point(660, 0);
        lblStep4.Margin = new Padding(0, 0, 6, 0);
        lblStep4.Name = "lblStep4";
        lblStep4.Size = new Size(214, 46);
        lblStep4.TabIndex = 3;
        lblStep4.Text = "4. Thanh toán";
        lblStep4.TextAlign = ContentAlignment.MiddleCenter;
        lblStep4.UseMnemonic = false;
        // 
        // lblStep5
        // 
        lblStep5.BackColor = Color.FromArgb(226, 232, 240);
        lblStep5.Dock = DockStyle.Fill;
        lblStep5.ForeColor = Color.FromArgb(51, 65, 85);
        lblStep5.Location = new Point(880, 0);
        lblStep5.Margin = new Padding(0, 0, 0, 0);
        lblStep5.Name = "lblStep5";
        lblStep5.Size = new Size(220, 46);
        lblStep5.TabIndex = 4;
        lblStep5.Text = "5. Hoàn tất & in vé";
        lblStep5.TextAlign = ContentAlignment.MiddleCenter;
        lblStep5.UseMnemonic = false;
        // 
        // TicketSalesProgressBar
        // 
        AutoScaleMode = AutoScaleMode.None;
        Controls.Add(layout);
        Margin = new Padding(0);
        Name = "TicketSalesProgressBar";
        Size = new Size(1100, 46);
        TabStop = false;
        layout.ResumeLayout(false);
        ResumeLayout(false);
    }

    private TableLayoutPanel layout;
    private Label lblStep1;
    private Label lblStep2;
    private Label lblStep3;
    private Label lblStep4;
    private Label lblStep5;
}
