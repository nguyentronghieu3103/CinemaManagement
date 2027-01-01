namespace Cinema.WinForms.Features.Administration;

partial class OperationWaitDialog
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
        message = new Label();
        bar = new ProgressBar();
        SuspendLayout();
        // 
        // message
        // 
        message.ForeColor = Color.FromArgb(15, 23, 42);
        message.Location = new Point(22, 18);
        message.Name = "message";
        message.Size = new Size(396, 58);
        message.TabIndex = 0;
        message.UseMnemonic = false;
        // 
        // bar
        // 
        bar.Location = new Point(22, 86);
        bar.Name = "bar";
        bar.Size = new Size(396, 18);
        bar.Style = ProgressBarStyle.Marquee;
        bar.TabIndex = 1;
        // 
        // OperationWaitDialog
        // 
        BackColor = Color.White;
        ClientSize = new Size(440, 130);
        Controls.Add(message);
        Controls.Add(bar);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        KeyPreview = true;
        Name = "OperationWaitDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Đang xử lý";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label message;
    private ProgressBar bar;
}
