using System.Diagnostics;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.Features.TicketCheckIn;

public partial class TicketScannerView : UserControl
{
    private const string CameraIdle = "Bật camera để quét QR hoặc nhập mã vé bên dưới.";
    private const string CameraUnavailable = "Không nhận được hình từ camera. Kiểm tra quyền camera hoặc nhập mã vé.";
    private static readonly TimeSpan MessageTime = TimeSpan.FromSeconds(5);
    private readonly System.Windows.Forms.Timer cameraTimer = new() { Interval = 100 };
    private TicketQrCamera? camera;
    private CancellationTokenSource? cameraCancellation;
    private Bitmap? previewImage;
    private long lastPreviewAt;
    private long messageShownAt;
    private string? recentCode;
    private bool cameraWanted;
    private bool checkingTicket;

    public TicketScannerView()
    {
        InitializeComponent();
        checkInHeader.ChangeSessionRequested += (_, _) => ChangeSessionRequested?.Invoke(this, EventArgs.Empty);
        checkInHeader.HistoryRequested += (_, _) => HistoryRequested?.Invoke(this, EventArgs.Empty);
        cameraTimer.Tick += CameraTimer_Tick;
        Disposed += (_, _) =>
        {
            cameraWanted = false;
            StopCamera();
            cameraTimer.Dispose();
        };
    }

    internal event EventHandler? ChangeSessionRequested;
    internal event Action<string>? CheckRequested;
    internal event EventHandler? HistoryRequested;

    /// <summary>Nhân viên đang quét bằng camera, kể cả lúc camera tạm tắt để kiểm tra vé.</summary>
    internal bool UsesCamera => cameraWanted;

    internal bool HandleHistoryShortcut(Keys keyData) => checkInHeader.HandleHistoryShortcut(keyData);

    internal void ShowFor(PosCheckInSession session)
    {
        checkInHeader.SetSession(session);
        txtTicketCode.Clear();
        messageShownAt = 0;
        lblCameraStatus.Text = CameraIdle;
        SetBusy(false);
        pnlViewport.AutoScrollPosition = Point.Empty;
    }

    internal void UpdateSession(PosCheckInSession session) => checkInHeader.SetSession(session);

    internal void FocusInput() => txtTicketCode.Select();

    internal void ShowError(string message)
    {
        ShowNotice(message);
        txtTicketCode.SelectAll();
    }

    /// <summary>Camera cập nhật dòng trạng thái liên tục, nên giữ thông báo này vài giây để kịp đọc.</summary>
    internal void ShowNotice(string message)
    {
        lblCameraStatus.Text = message;
        messageShownAt = Stopwatch.GetTimestamp();
    }

    /// <summary>Rời màn hình soát vé: tắt camera và không tự bật lại.</summary>
    internal void TurnOffCamera()
    {
        cameraWanted = false;
        recentCode = null;
        StopCamera();
    }

    internal void SetBusy(bool busy)
    {
        checkingTicket = busy;
        btnCheck.Enabled = !busy;
        txtTicketCode.ReadOnly = busy;
        btnCheck.Text = busy ? "Đang kiểm tra…" : "Kiểm tra";
        UpdateCameraButton();
        ResumeCamera();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
            ResumeCamera();
        else if (cameraCancellation is not null)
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

    private void BtnCamera_Click(object? sender, EventArgs e)
    {
        if (cameraCancellation is not null)
        {
            TurnOffCamera();
            lblCameraStatus.Text = CameraIdle;
            return;
        }

        cameraWanted = true;
        messageShownAt = 0;
        ResumeCamera();
    }

    /// <summary>Camera tắt trong lúc kiểm tra một vé. Nhân viên đã bật thì xong vé đó camera tự bật lại.</summary>
    private async void ResumeCamera()
    {
        if (!cameraWanted || checkingTicket || !Visible || cameraCancellation is not null || Disposing || IsDisposed)
            return;

        using var scan = new TicketQrCamera(recentCode);
        using var cancellation = new CancellationTokenSource();
        camera = scan;
        cameraCancellation = cancellation;
        lastPreviewAt = Stopwatch.GetTimestamp();
        ShowStatus("Đang mở camera…");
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
            if (!cancellation.IsCancellationRequested)
            {
                cameraWanted = false;
                if (Visible && !Disposing && !IsDisposed)
                    ShowError(CameraUnavailable);
            }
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
                ResumeCamera();
            }
        }
    }

    private void ShowStatus(string text)
    {
        if (messageShownAt == 0 || Stopwatch.GetElapsedTime(messageShownAt) >= MessageTime)
            lblCameraStatus.Text = text;
    }

    private void CameraTimer_Tick(object? sender, EventArgs e)
    {
        if (camera?.TakeFrame() is not { } frame)
        {
            if (Stopwatch.GetElapsedTime(lastPreviewAt) >= TimeSpan.FromSeconds(6))
            {
                TurnOffCamera();
                ShowError(CameraUnavailable);
            }
            return;
        }

        lastPreviewAt = Stopwatch.GetTimestamp();
        SetPreview(frame.Preview);
        if (frame.Code is null)
        {
            ShowStatus(frame.Repeated ? "Mã này vừa kiểm tra xong. Mời khách tiếp theo."
                : "Đưa mã QR trên vé vào vùng camera.");
            return;
        }

        if (frame.Code.Length <= 200)
            txtTicketCode.Text = frame.Code;
        recentCode = frame.Code;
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
            ResumeCamera();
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
