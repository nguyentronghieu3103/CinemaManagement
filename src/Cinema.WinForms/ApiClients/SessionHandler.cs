using System.Net;
using System.Net.Sockets;
using Cinema.Shared.DTOs;

namespace Cinema.WinForms.ApiClients;

/// <summary>
/// Khi máy chủ báo phiên đã hết (401), mời đăng nhập lại rồi gửi lại đúng yêu cầu đó.
/// 401 được trả trước khi máy chủ xử lý, nên gửi lại không làm một thao tác chạy hai lần.
/// </summary>
internal sealed class SessionHandler(HttpMessageHandler inner) : DelegatingHandler(inner)
{
    private static readonly AsyncLocal<bool> Background = new();
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(15);

    /// <summary>Thời gian chờ riêng của một yêu cầu; không đặt thì chờ 15 giây.</summary>
    internal static readonly HttpRequestOptionsKey<TimeSpan> TimeoutOption = new("Cinema.RequestTimeout");

    private readonly Lock gate = new();
    private Func<Task<bool>>? relogin;
    private Task<bool>? pending;
    private int session;

    /// <summary>Chạy thao tác tự làm mới: không gia hạn phiên và không bật cửa sổ đăng nhập.</summary>
    internal static async Task InBackgroundAsync(Func<Task> operation)
    {
        Background.Value = true;
        await operation();
    }

    /// <summary>Hàm mời đăng nhập lại; null khi không còn màn hình làm việc.</summary>
    internal void SetRelogin(Func<Task<bool>>? prompt)
    {
        lock (gate)
            relogin = prompt;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        bool background = Background.Value;
        if (background)
            request.Headers.TryAddWithoutValidation(InternalSession.BackgroundHeader, "1");
        string path = request.RequestUri?.AbsolutePath ?? string.Empty;
        bool canRelogin = !background && path.StartsWith("/api/internal/", StringComparison.OrdinalIgnoreCase) &&
            !path.StartsWith("/api/internal/auth/", StringComparison.OrdinalIgnoreCase);

        for (int attempt = 0; ; attempt++)
        {
            int sentWith = Volatile.Read(ref session);
            var response = await SendOnceAsync(request, ct).ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.Unauthorized || !canRelogin || attempt == 2)
                return response;
            try
            {
                if (!await ReloginAsync(sentWith).WaitAsync(ct).ConfigureAwait(false))
                    return response;
            }
            catch
            {
                response.Dispose();
                throw;
            }
            response.Dispose();
        }
    }

    /// <summary>Giới hạn thời gian từng lần gửi, để lúc chờ người dùng gõ mật khẩu không bị tính là quá hạn.</summary>
    private async Task<HttpResponseMessage> SendOnceAsync(HttpRequestMessage request, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(request.Options.TryGetValue(TimeoutOption, out var longer) ? longer : RequestTimeout);
        // Khi F5 cả hai dự án, Web có thể vẫn đang khởi tạo SQL trước khi mở cổng.
        var uri = request.RequestUri!;
        bool startupRequest = uri.IsLoopback &&
            ((request.Method == HttpMethod.Get && uri.AbsolutePath == "/api/customer/branding/logo") ||
             (request.Method == HttpMethod.Post && uri.AbsolutePath == "/api/internal/auth/login"));
        HttpResponseMessage response;
        while (true)
        {
            try
            {
                response = await base.SendAsync(request, timeout.Token).ConfigureAwait(false);
                break;
            }
            catch (HttpRequestException ex) when (startupRequest &&
                ex.InnerException is SocketException { SocketErrorCode: SocketError.ConnectionRefused })
            {
                // Kết nối bị từ chối trước khi gửi dữ liệu. Dùng chung hạn 15 giây.
                await Task.Delay(400, timeout.Token).ConfigureAwait(false);
            }
        }
        try
        {
            await response.Content.LoadIntoBufferAsync(timeout.Token).ConfigureAwait(false);
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    /// <summary>Nhiều yêu cầu cùng gặp 401 thì chỉ hiện một cửa sổ đăng nhập.</summary>
    private Task<bool> ReloginAsync(int sentWith)
    {
        lock (gate)
        {
            if (session != sentWith)
                return Task.FromResult(true);
            if (relogin is not { } prompt)
                return Task.FromResult(false);
            return pending ??= Task.Run(async () =>
            {
                bool renewed = false;
                try
                {
                    renewed = await prompt().ConfigureAwait(false);
                }
                finally
                {
                    lock (gate)
                    {
                        if (renewed)
                            session++;
                        pending = null;
                    }
                }
                return renewed;
            });
        }
    }
}
