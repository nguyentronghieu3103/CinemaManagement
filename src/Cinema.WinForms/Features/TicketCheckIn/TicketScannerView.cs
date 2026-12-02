using System.Diagnostics;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.TicketCheckIn;

public partial class TicketScannerView : UserControl
{
    private const string CameraIdle = "Bật camera để quét QR hoặc nhập mã vé bên dưới.";
    private const string CameraUnavailable = "Không nhận được hình từ camera. Kiểm tra quyền camera hoặc nhập mã vé.";
    private readonly System.Windows.Forms.Timer cameraTimer = new() { Interval = 100 };
    private TicketQrCamera? camera;
    private CancellationTokenSource? cameraCancellation;
    private Bitmap? previewImage;
    private long lastPreviewAt;
    private bool checkingTicket;

    public TicketScannerView()
    {
        InitializeComponent();
        checkInHeader.ChangeSessionRequested += (_, _) => ChangeSessionRequested?.Invoke(this, EventArgs.Empty);
        checkInHeader.HistoryRequested += (_, _) => HistoryRequested?.Invoke(this, EventArgs.Empty);
        cameraTimer.Tick += CameraTimer_Tick;
        Disposed += (_, _) =>
        {
            StopCamera();
            cameraTimer.Dispose();
        };
    }

    internal event EventHandler? ChangeSessionRequested;
    internal event Action<string>? CheckRequested;
    internal event EventHandler? HistoryRequested;

    internal bool HandleHistoryShortcut(Keys keyData) => checkInHeader.HandleHistoryShortcut(keyData);

    internal void ShowFor(PosCheckInSession session)
    {
        checkInHeader.SetSession(session);
        txtTicketCode.Clear();
        lblCameraStatus.Text = CameraIdle;
        SetBusy(false);
        pnlViewport.AutoScrollPosition = Point.Empty;
    }

    internal void FocusInput() => txtTicketCode.Select();

    internal void ShowError(string message)
    {
        lblCameraStatus.Text = message;
        txtTicketCode.SelectAll();
    }

    internal void SetBusy(bool busy)
    {
        checkingTicket = busy;
        btnCheck.Enabled = !busy;
        txtTicketCode.ReadOnly = busy;
        btnCheck.Text = busy ? "Đang kiểm tra…" : "Kiểm tra";
        UpdateCameraButton();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible && cameraCancellation is not null)
        {
            StopCamera();
            if (!Disposing && !IsDisposed)
                lblCameraStatus.Text = CameraIdle;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateScrollSize();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateScrollSize();
    }

    private void UpdateScrollSize()
    {
        Size minimumSize = LogicalToDeviceUnits(new Size(688, 504));
        layoutPage.MinimumSize = minimumSize;
        pnlViewport.AutoScrollMinSize = minimumSize;
    }

    private async void BtnCamera_Click(object? sender, EventArgs e)
    {
        if (cameraCancellation is not null)
        {
            StopCamera();
            lblCameraStatus.Text = CameraIdle;
            return;
        }

        using var scan = new TicketQrCamera();
        using var cancellation = new CancellationTokenSource();
        camera = scan;
        cameraCancellation = cancellation;
        lastPreviewAt = Stopwatch.GetTimestamp();
        lblCameraStatus.Text = "Đang mở camera…";
        UpdateCameraButton();
        cameraTimer.Start();
        try
        {
            await Task.Run(() => scan.CaptureAsync(cancellation.Token), cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            Trace.TraceWarning("Ticket webcam failed: {0}", ex);
            if (!cancellation.IsCancellationRequested && Visible && !Disposing && !IsDisposed)
                ShowError(CameraUnavailable);
        }
        finally
        {
            camera = null;
            cameraCancellation = null;
            if (!Disposing && !IsDisposed)
            {
                cameraTimer.Stop();
                SetPreview(null);
                UpdateCameraButton();
            }
        }
    }

    private void CameraTimer_Tick(object? sender, EventArgs e)
    {
        if (camera?.TakeFrame() is not { } frame)
        {
            if (Stopwatch.GetElapsedTime(lastPreviewAt) >= TimeSpan.FromSeconds(6))
            {
                StopCamera();
                ShowError(CameraUnavailable);
            }
            return;
        }

        lastPreviewAt = Stopwatch.GetTimestamp();
        SetPreview(frame.Preview);
        if (frame.Code is null)
        {
            lblCameraStatus.Text = "Đưa mã QR trên vé vào vùng camera.";
            return;
        }

        if (frame.Code.Length <= 200)
            txtTicketCode.Text = frame.Code;
        RequestCheck(frame.Code);
    }

    private void StopCamera()
    {
        if (cameraCancellation is not { IsCancellationRequested: false } cancellation)
            return;

        cancellation.Cancel();
        camera?.Dispose();
        cameraTimer.Stop();
        SetPreview(null);
        UpdateCameraButton();
    }

    private void SetPreview(Bitmap? image)
    {
        var previous = previewImage;
        previewImage = image;
        if (!Disposing && !IsDisposed)
        {
            picCameraPreview.Image = image;
            picCameraPreview.Visible = image is not null;
            lblCameraIcon.Visible = image is null;
        }
        previous?.Dispose();
    }

    private void UpdateCameraButton()
    {
        if (Disposing || IsDisposed)
            return;

        bool stopping = cameraCancellation?.IsCancellationRequested == true;
        btnCamera.Enabled = !checkingTicket && !stopping;
        btnCamera.Text = stopping ? "Đang tắt camera…" : cameraCancellation is null ? "Bật camera" : "Tắt camera";
        btnCamera.AccessibleName = btnCamera.Text;
    }

    private void BtnCheck_Click(object? sender, EventArgs e) => RequestCheck(txtTicketCode.Text.Trim());

    private void RequestCheck(string code)
    {
        if (checkingTicket)
            return;

        StopCamera();
        if (code.Length == 0 || code.Length > 200)
        {
            ShowError("Nhập hoặc quét mã vé có từ 1 đến 200 ký tự.");
            txtTicketCode.Select();
            return;
        }

        lblCameraStatus.Text = "Đang kiểm tra mã vé…";
        CheckRequested?.Invoke(code);
    }

    private void TxtTicketCode_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyData == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            btnCheck.PerformClick();
        }
    }
}
