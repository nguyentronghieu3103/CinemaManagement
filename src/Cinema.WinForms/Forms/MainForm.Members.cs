using System.Net;
using System.Text.Json;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;

namespace Cinema.WinForms.Forms;

public partial class MainForm
{
    private CancellationTokenSource? memberLoad;
    private Control? memberPageBeforeEdit;
    private int? editingMemberId;

    private void WireMemberEvents()
    {
        memberListView.PageRequested += async (search, tier, active, page, size, debounce) =>
            await LoadMembersAsync(search, tier, active, page, size, debounce);
        memberListView.DetailsRequested += ShowMemberDetails;
        memberListView.EditRequested += member => ShowMemberEdit(member, memberListView);
        memberListView.RegistrationRequested += (_, _) =>
        {
            memberLoad?.Cancel();
            memberRegistrationView.ResetDraft();
            memberRegistrationView.SetSaving(false);
            memberListView.Hide();
            memberRegistrationView.Show();
        };
        memberDetailsView.BackRequested += (_, _) => ShowMemberList();
        memberDetailsView.EditRequested += member => ShowMemberEdit(member, memberDetailsView);
        memberDetailsView.HistoryRequested += async (id, purchases, page) => await LoadMemberHistoryAsync(id, purchases, page);
        memberEditView.CancelRequested += (_, _) => CloseMemberEdit();
        memberRegistrationView.BackRequested += (_, _) => ShowMemberList();
        memberRegistrationView.SaveRequested += async input => await RegisterMemberAsync(input);
        memberEditView.SaveRequested += async input => await SaveMemberAsync(input);
    }

    private void NavMembers_Click(object? sender, EventArgs e) => ShowMemberList();

    private void ShowMemberList()
    {
        activeTicketSalesView.Hide();
        HideCheckInViews();
        HideOrderViews();
        shiftHandoverView.Hide();
        shiftManagementView.Hide();
        HideMemberViews();
        memberListView.Show();
        lblOperator.Text = operatorDisplayName ?? PreviewOperator;
        SelectNavigationItem(navMembers);
        memberListView.RequestPage(1);
    }

    private Task LoadMembersAsync(string search, string? tier, bool? active, int page, int size, bool debounce)
    {
        if (!memberListView.Visible)
            return Task.CompletedTask;
        if (posApi is null)
        {
            memberListView.ShowMessage("Đăng nhập để tra cứu thành viên.");
            return Task.CompletedTask;
        }
        memberListView.ShowMessage("Đang tải danh sách thành viên…");
        return RunMemberRequestAsync(async ct =>
        {
            if (debounce)
                await Task.Delay(250, ct);
            var result = await posApi.GetMembersAsync(search, tier, active, page, size, ct);
            ct.ThrowIfCancellationRequested();
            memberListView.ShowPage(result);
        }, memberListView.ShowMessage);
    }

    private void ShowMemberDetails(PosMemberProfile member)
    {
        memberListView.Hide();
        memberRegistrationView.Hide();
        memberEditView.Hide();
        memberDetailsView.ShowFor(member);
        memberDetailsView.Show();
        memberDetailsView.RequestHistory();
    }

    private Task LoadMemberHistoryAsync(int id, bool purchases, int page)
    {
        if (posApi is null || !memberDetailsView.Visible)
            return Task.CompletedTask;
        memberDetailsView.ShowHistoryMessage("Đang tải lịch sử…");
        return RunMemberRequestAsync(async ct =>
        {
            var result = await posApi.GetMemberActivityAsync(id, purchases, page, ct);
            ct.ThrowIfCancellationRequested();
            memberDetailsView.ShowHistoryPage(result);
        }, memberDetailsView.ShowHistoryMessage);
    }

    private void ShowMemberEdit(PosMemberProfile member, Control sourceView)
    {
        memberLoad?.Cancel();
        editingMemberId = member.MemberId;
        memberPageBeforeEdit = sourceView;
        memberEditView.ShowFor(member);
        memberEditView.SetSaving(false);
        sourceView.Hide();
        memberEditView.Show();
        memberEditView.FocusName();
    }

    private void CloseMemberEdit()
    {
        memberLoad?.Cancel();
        memberEditView.Hide();
        memberPageBeforeEdit?.Show();
        if (memberPageBeforeEdit == memberDetailsView)
            memberDetailsView.RequestHistory();
        editingMemberId = null;
        memberPageBeforeEdit = null;
    }

    private async Task RegisterMemberAsync(PosMemberRegistration input)
    {
        if (posApi is null || !memberRegistrationView.Visible)
            return;
        memberRegistrationView.SetSaving(true);
        await RunMemberRequestAsync(async ct =>
        {
            var saved = await posApi.RegisterMemberAsync(input, ct);
            ct.ThrowIfCancellationRequested();
            ShowMemberDetails(saved);
        }, message =>
        {
            memberRegistrationView.SetSaving(false);
            ShowMemberError(message);
        });
    }

    private async Task SaveMemberAsync(PosMemberEdit input)
    {
        if (posApi is null || editingMemberId is not int id || !memberEditView.Visible)
            return;
        memberEditView.SetSaving(true);
        await RunMemberRequestAsync(async ct =>
        {
            var saved = await posApi.EditMemberAsync(id, input, ct);
            ct.ThrowIfCancellationRequested();
            editingMemberId = null;
            memberPageBeforeEdit = null;
            ShowMemberDetails(saved);
        }, message =>
        {
            memberEditView.SetSaving(false);
            ShowMemberError(message);
        });
    }

    private void ShowMemberError(string message) =>
        MessageBox.Show(this, message, "Thành viên", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private async Task RunMemberRequestAsync(Func<CancellationToken, Task> load, Action<string> showError)
    {
        memberLoad?.Cancel();
        using var request = new CancellationTokenSource();
        memberLoad = request;
        try
        {
            await load(request.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException or PosPaymentApiException)
        {
            if (!request.IsCancellationRequested)
                showError(ex switch
                {
                    PosPaymentApiException problem => problem.Message,
                    HttpRequestException { StatusCode: HttpStatusCode.Unauthorized } => "Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.",
                    HttpRequestException { StatusCode: HttpStatusCode.Forbidden } => "Tài khoản chưa được Quản lý cấp quyền cho chức năng này.",
                    HttpRequestException { StatusCode: HttpStatusCode.NotFound } => "Không tìm thấy hồ sơ thành viên.",
                    _ => "Chưa xử lý được dữ liệu thành viên. Vui lòng thử lại."
                });
        }
        finally
        {
            if (ReferenceEquals(memberLoad, request))
                memberLoad = null;
        }
    }

    private void HideMemberViews()
    {
        memberLoad?.Cancel();
        memberRegistrationView.Hide();
        memberEditView.Hide();
        memberDetailsView.Hide();
        memberListView.Hide();
        editingMemberId = null;
        memberPageBeforeEdit = null;
    }
}
