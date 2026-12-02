using System;
using System.Windows.Forms;

namespace Cinema.WinForms.Features.Reports
{
    public partial class UcDashboard : UserControl
    {
        public UcDashboard()
        {
            InitializeComponent();
            SetupRuntime();
        }

        private void SetupRuntime()
        {
            lblKpi4Value.Hide();
            lnkKpi4Desc.Top = lblKpi4Value.Top;
            lnkKpi4Desc.Text = "Mở danh sách yêu cầu";
            lnkKpi4Desc.Click += (_, _) => RefundQueueRequested?.Invoke();

            // Z-order: higher index docks first; Fill docks last (index 0)
            Controls.SetChildIndex(pnlHeader, 2);
            Controls.SetChildIndex(tlpKpi, 1);
            Controls.SetChildIndex(tlpBottom, 0);
        }

        internal event Action? RefundQueueRequested;
    }
}
