using System;
using System.Windows.Forms;

namespace Cinema.WinForms.Features.Shifts
{
    public partial class RejectShiftModal : Form
    {
        public RejectShiftModal()
        {
            InitializeComponent();
            SetupRuntime();
        }

        private void SetupRuntime()
        {
            txtReason.MaxLength = 500;
            btnSend.Enabled = false;
            txtReason.TextChanged += (_, _) => btnSend.Enabled = !string.IsNullOrWhiteSpace(txtReason.Text);
            btnSend.Click += (_, _) => DialogResult = DialogResult.OK;
        }

        internal string Reason => txtReason.Text.Trim();
    }
}
