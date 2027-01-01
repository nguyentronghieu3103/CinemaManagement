using System.Text.Json;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Orders;

/// <summary>Khách báo đã trả VNPAY mà không có vé: tra trạng thái để trả lời. Chỉ xem, đối soát do Quản lý làm.</summary>
internal sealed partial class VnpayLookupDialog : Form
{
    private readonly InternalPosApiClient api;
    private CancellationTokenSource? request;

    internal VnpayLookupDialog(InternalPosApiClient api, string initialSearch)
    {
        InitializeComponent();
        this.api = api;
        search.Text = initialSearch;

        find.Click += async (_, _) => await FindAsync();
        Shown += async (_, _) =>
        {
            search.Focus();
            if (search.TextLength > 0)
                await FindAsync();
        };
        FormClosed += (_, _) => request?.Cancel();
    }

    private async Task FindAsync()
    {
        string term = search.Text.Trim();
        if (term.Length < 4)
        {
            status.Text = "Nhập ít nhất 4 ký tự của số điện thoại, mã đơn hoặc mã giao dịch VNPAY.";
            return;
        }
        using var operation = new CancellationTokenSource();
        request = operation;
        find.Enabled = false;
        grid.Rows.Clear();
        status.Text = "Đang tra cứu…";
        try
        {
            var items = await api.LookupVnpayAsync(term, operation.Token);
            if (operation.IsCancellationRequested)
                return;
            foreach (var item in items)
            {
                int index = grid.Rows.Add(item.CreatedAt.ToString("HH:mm dd/MM/yyyy"), item.OrderCode,
                    item.Phone is null ? item.Customer ?? "Khách lẻ" : $"{item.Customer}\n{item.Phone}", item.Showtime ?? "—",
                    OrderDisplay.Money(item.Amount), item.GatewayReference ?? "—", StateText(item.State), item.Detail);
                grid.Rows[index].Cells[colState.Index].Style.ForeColor = item.State switch
                {
                    PosVnpayLookupState.AwaitingReview => UiTheme.Danger,
                    PosVnpayLookupState.Paid or PosVnpayLookupState.Refunded => UiTheme.Success,
                    _ => UiTheme.TextMain
                };
            }
            grid.ClearSelection();
            status.Text = items.Length == 0 ? "Không có giao dịch VNPAY nào khớp." : $"{items.Length} giao dịch, mới nhất ở trên.";
        }
        catch (OperationCanceledException) when (operation.IsCancellationRequested)
        {
        }
        catch (Exception ex) when (ex is PosPaymentApiException or HttpRequestException or JsonException or OperationCanceledException)
        {
            status.Text = ex is PosPaymentApiException ? ex.Message : "Không tra được giao dịch từ máy chủ. Hãy thử lại.";
        }
        finally
        {
            request = null;
            if (!IsDisposed)
                find.Enabled = true;
        }
    }

    private static string StateText(string state) => state switch
    {
        PosVnpayLookupState.Paid => "Đã thu, có hóa đơn",
        PosVnpayLookupState.Waiting => "Đang chờ khách trả",
        PosVnpayLookupState.AwaitingReview => "Chờ Quản lý đối soát",
        PosVnpayLookupState.Refunded => "Đã hoàn",
        _ => "Chưa thu"
    };
}
