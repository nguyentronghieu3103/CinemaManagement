using Cinema.Shared.DTOs;
using Cinema.WinForms.Features.Admin;
using Cinema.WinForms.ApiClients;

namespace Cinema.WinForms.Forms;

/// <summary>Không gian làm việc riêng cho tài khoản Admin.</summary>
public sealed class AdminForm : Form
{
    internal AdminForm(InternalUser user, InternalPosApiClient posApi, Action<Form> requestLogout)
    {
        Text = "Quản trị hệ thống - STORYLINE CINEMA";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1050, 700);
        Size = new Size(1280, 820);

        var console = new UcAdminConsole(posApi.CreateAdminClient()) { Dock = DockStyle.Fill };
        Controls.Add(console);
        FormClosed += (_, _) => { };
    }
}
