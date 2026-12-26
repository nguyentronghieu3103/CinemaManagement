using System.Text.Json;
using Cinema.Shared.DTOs;
using Cinema.WinForms.ApiClients;
using Cinema.WinForms.Controls;

namespace Cinema.WinForms.Features.Orders;

/// <summary>Khách báo đã trả VNPAY mà không có vé: tra trạng thái để trả lời. Chỉ xem, đối soát vẫn do Admin làm.</summary>
internal sealed class VnpayLookupDialog : Form
{
    private readonly InternalPosApiClient api;
    private readonly TextBox search = new()
    {
        Dock = DockStyle.Fill, MaxLength = 100, Margin = new Padding(0, 6, 8, 0), Font = UiTheme.Body,
        PlaceholderText = "Số điện thoại, mã đơn hoặc mã giao dịch VNPAY"
    };
    private readonly Button find = UiTheme.PrimaryButton("Tra cứu");
    private readonly Label status = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = UiTheme.TextMuted, UseMnemonic = false,
        Text = "Khách lẻ tại quầy không lưu số điện thoại, hãy tra bằng mã đơn hoặc mã giao dịch VNPAY."
    };
    private readonly DataGridView grid = UiTheme.Grid();
    private CancellationTokenSource? request;

    internal VnpayLookupDialog(InternalPosApiClient api, string initialSearch)
    {
        this.api = api;
        Text = "Tra giao dịch VNPAY";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1000, 480);
        MinimumSize = new Size(800, 360);
        MinimizeBox = ShowInTaskbar = false;
        BackColor = UiTheme.MainBg;
        search.Text = initialSearch;

        grid.Dock = DockStyle.Fill;
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        foreach (var (name, header, weight) in new[]
        {
            ("time", "Thời gian", 70), ("order", "Đơn hàng", 105), ("customer", "Khách", 95), ("showtime", "Suất chiếu", 95),
            ("amount", "Số tiền", 60), ("bank", "Mã VNPAY", 65), ("state", "Trạng thái", 90), ("detail", "Trả lời khách", 200)
        })
            grid.Columns[grid.Columns.Add(name, header)].FillWeight = weight;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 3 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        find.Dock = DockStyle.Fill;
        layout.Controls.Add(search, 0, 0);
        layout.Controls.Add(find, 1, 0);
        layout.Controls.Add(status, 0, 1);
        layout.SetColumnSpan(status, 2);
        layout.Controls.Add(grid, 0, 2);
        layout.SetColumnSpan(grid, 2);
        Controls.Add(layout);
        AcceptButton = find;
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
                grid.Rows[index].Cells["state"].Style.ForeColor = item.State switch
                {
                    PosVnpayLookupState.AwaitingAdmin => UiTheme.Danger,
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
        PosVnpayLookupState.AwaitingAdmin => "Chờ Admin đối soát",
        PosVnpayLookupState.Refunded => "Đã hoàn",
        _ => "Chưa thu"
    };
}
