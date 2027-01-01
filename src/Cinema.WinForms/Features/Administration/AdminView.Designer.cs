namespace Cinema.WinForms.Features.Administration;

partial class AdminView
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

    #region Component Designer generated code

    /// <summary>
    /// Khung chung: tiêu đề, ngày và vùng nội dung. Sửa ở đây thì mọi màn hình Admin đổi theo.
    /// </summary>
    private void InitializeComponent()
    {
        Body = new Panel();
        pageHeader = new Panel();
        lblPageTitle = new Label();
        lblPageDate = new Label();
        pageHeader.SuspendLayout();
        SuspendLayout();
        // 
        // Body
        // 
        Body.BackColor = Color.FromArgb(241, 245, 249);
        Body.Dock = DockStyle.Fill;
        Body.Location = new Point(0, 48);
        Body.Name = "Body";
        Body.Size = new Size(1200, 652);
        Body.TabIndex = 0;
        // 
        // lblPageTitle
        // 
        lblPageTitle.AutoSize = true;
        lblPageTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblPageTitle.ForeColor = Color.FromArgb(15, 23, 42);
        lblPageTitle.Location = new Point(0, 6);
        lblPageTitle.Name = "lblPageTitle";
        lblPageTitle.Size = new Size(0, 30);
        lblPageTitle.TabIndex = 0;
        lblPageTitle.UseMnemonic = false;
        // 
        // lblPageDate
        // 
        lblPageDate.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblPageDate.AutoSize = true;
        lblPageDate.Font = new Font("Segoe UI", 8.5F);
        lblPageDate.ForeColor = Color.FromArgb(100, 116, 139);
        lblPageDate.Location = new Point(1115, 12);
        lblPageDate.Name = "lblPageDate";
        lblPageDate.Size = new Size(85, 20);
        lblPageDate.TabIndex = 1;
        lblPageDate.Text = "01/01/2026";
        // 
        // pageHeader
        // 
        pageHeader.BackColor = Color.FromArgb(241, 245, 249);
        pageHeader.Controls.Add(lblPageTitle);
        pageHeader.Controls.Add(lblPageDate);
        pageHeader.Dock = DockStyle.Top;
        pageHeader.Location = new Point(0, 0);
        pageHeader.Name = "pageHeader";
        pageHeader.Size = new Size(1200, 48);
        pageHeader.TabIndex = 1;
        // 
        // AdminView
        // 
        BackColor = Color.FromArgb(241, 245, 249);
        Controls.Add(Body);
        Controls.Add(pageHeader);
        Font = new Font("Segoe UI", 9.5F);
        Name = "AdminView";
        Size = new Size(1200, 700);
        pageHeader.ResumeLayout(false);
        pageHeader.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    /// <summary>Vùng nội dung bên dưới tiêu đề, nơi các màn hình con đặt thẻ và lưới của mình.</summary>
    protected Panel Body;
    private Panel pageHeader;
    private Label lblPageTitle;
    private Label lblPageDate;
}
