using System.Text.Json;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Features.Orders;
using Cinema.WinForms.Features.TicketSales;

namespace Cinema.WinForms.Forms;

public partial class MainForm
{
    private CancellationTokenSource? orderLoad;
    private bool orderWriting;

    private void WireOrderEvents()
    {
        orderListView.SearchRequested += async () => await LoadOrdersAsync();
        orderListView.DetailsRequested += async id => await ReadOrderAsync(id, false);
        orderListView.VnpayLookupRequested += search =>
        {
            if (posApi is null)
                return;
            using var dialog = new VnpayLookupDialog(posApi, search);
            dialog.ShowDialog(this);
        };
        orderListView.PayoutRequested += async id => await ReadOrderAsync(id, true);
        orderDetailsView.BackRequested += async (_, _) => await ShowOrderListAsync();
        orderDetailsView.RefundRequested += async id => await ReadOrderAsync(id, true);
        orderDetailsView.DeliveredRequested += async id =>
            await WriteOrderAsync((api, ct) => api.MarkProductsDeliveredAsync(id, ct), false);
        saleCompletionView.DeliveredRequested += async sale => await DeliverSaleAsync(sale);
        refundRequestView.BackRequested += async id => await ReadOrderAsync(id, false);
        refundRequestView.RefreshRequested += async id => await ReadOrderAsync(id, true);
        refundRequestView.RequestSubmitted += async (id, input) =>
            await WriteOrderAsync((api, ct) => api.RequestRefundAsync(id, input, ct), true);
        refundRequestView.PayoutSubmitted += async (id, input) =>
            await WriteOrderAsync((api, ct) => api.SettleRefundAsync(id, input, ct), true);
    }

    /// <summary>Ghi nhận giao bắp nước ngay ở màn hình bán xong, khỏi phải mở lại hóa đơn.</summary>
    private async Task DeliverSaleAsync(CompletedSale sale)
    {
        if (posApi is null || sale.DeliveryOrderId is not int id)
            return;
        bool done = false;
        try
        {
            await posApi.MarkProductsDeliveredAsync(id, CancellationToken.None);
            done = true;
        }
        catch (Exception ex) when (ex is PosPaymentApiException or HttpRequestException or JsonException or OperationCanceledException)
        {
            if (!IsDisposed)
                ShowOrderError(ex is PosPaymentApiException ? ex.Message : "Chưa ghi nhận được giao bắp nước. Vui lòng bấm lại.");
        }
        if (!IsDisposed)
            saleCompletionView.FinishDelivery(sale, done);
    }

    private void HideOrderViews()
    {
        orderLoad?.Cancel();
        refundRequestView.Hide();
        orderDetailsView.Hide();
        orderListView.Hide();
    }

    private async void NavInvoices_Click(object? sender, EventArgs e) => await ShowOrderListAsync();

    private async Task ShowOrderListAsync()
    {
        activeTicketSalesView.Hide();
        HideCheckInViews();
        shiftHandoverView.Hide();
        shiftManagementView.Hide();
        HideMemberViews();
        HideOrderViews();
        orderListView.Show();
        lblOperator.Text = operatorDisplayName ?? PreviewOperator;
        SelectNavigationItem(navInvoices);
        await LoadOrdersAsync();
    }

    private async Task LoadOrdersAsync()
    {
        if (!orderListView.Visible)
            return;
        if (posApi is null)
        {
            orderListView.SetLoading(false, "Đăng nhập để xem hóa đơn.");
            return;
        }
        orderListView.SetLoading(true);
        await WithOrderRequestAsync(async (api, ct) =>
        {
            var page = await api.ListOrdersAsync(orderListView.Query, ct);
            if (!ct.IsCancellationRequested)
                orderListView.ShowOrders(page);
        }, error => orderListView.SetLoading(false, error));
    }

    private async Task ReadOrderAsync(int id, bool showRefund)
    {
        if (orderWriting)
            return;
        orderDetailsView.SetBusy(true);
        refundRequestView.SetBusy(true);
        await WithOrderRequestAsync(async (api, ct) =>
        {
            var order = await api.GetOrderAsync(id, ct);
            if (!ct.IsCancellationRequested)
                PresentOrder(order, showRefund);
        }, ShowOrderError);
        if (!IsDisposed && !orderWriting && orderLoad is null)
        {
            orderDetailsView.SetBusy(false);
            refundRequestView.SetBusy(false);
        }
    }

    private async Task WriteOrderAsync(Func<InternalPosApiClient, CancellationToken, Task<PosOrderDetail>> write, bool showRefund)
    {
        if (orderWriting)
            return;
        orderWriting = true;
        orderDetailsView.SetBusy(true);
        refundRequestView.SetBusy(true);
        try
        {
            await WithOrderRequestAsync(async (api, ct) =>
            {
                var order = await write(api, ct);
                if (!ct.IsCancellationRequested)
                    PresentOrder(order, showRefund);
            }, ShowOrderError);
        }
        finally
        {
            orderWriting = false;
            if (!IsDisposed && orderLoad is null)
            {
                orderDetailsView.SetBusy(false);
                refundRequestView.SetBusy(false);
            }
        }
    }

    private void PresentOrder(PosOrderDetail order, bool showRefund)
    {
        orderListView.Hide();
        if (showRefund)
        {
            orderDetailsView.Hide();
            refundRequestView.ShowFor(order);
            refundRequestView.Show();
        }
        else
        {
            refundRequestView.Hide();
            orderDetailsView.ShowFor(order);
            orderDetailsView.Show();
        }
    }

    private async Task WithOrderRequestAsync(Func<InternalPosApiClient, CancellationToken, Task> work, Action<string> showError)
    {
        if (posApi is null)
            return;
        orderLoad?.Cancel();
        using var request = new CancellationTokenSource();
        orderLoad = request;
        try
        {
            await work(posApi, request.Token);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
        }
        catch (Exception ex) when (ex is PosPaymentApiException or HttpRequestException or JsonException or OperationCanceledException)
        {
            if (!request.IsCancellationRequested && !IsDisposed)
                showError(ex is PosPaymentApiException ? ex.Message : "Không tải được dữ liệu hóa đơn từ máy chủ.");
        }
        finally
        {
            if (orderLoad == request)
                orderLoad = null;
        }
    }

    private void ShowOrderError(string error) =>
        MessageBox.Show(this, error, "Hóa đơn & Hủy vé", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
