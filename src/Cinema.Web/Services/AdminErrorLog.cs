using System.Text;
using System.Text.Json;
using Cinema.Shared.DTOs;

namespace Cinema.Web.Services;

/// <summary>
/// Nhật ký lỗi cho màn hình Admin: giữ 1000 dòng gần nhất trong bộ nhớ và ghi thêm mỗi ngày một file JSON Lines
/// (App_Data/logs/errors-yyyyMMdd.jsonl) để xem lại sau khi khởi động lại server.
/// Đây là provider ILogger tự viết, không cần cài thêm gói Serilog.
/// </summary>
public sealed class AdminErrorLogStore(string directory)
{
    private const int Capacity = 1000;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly object gate = new();
    private readonly LinkedList<AdminErrorLogRow> recent = new();
    private long nextId = DateTime.UtcNow.Ticks;

    public string Directory => directory;

    public void Add(string level, string category, string message, Exception? exception, string? requestPath)
    {
        var row = new AdminErrorLogRow(Interlocked.Increment(ref nextId), DateTimeOffset.UtcNow, level, category,
            Truncate(message, 4000), exception is null ? null : Truncate(exception.ToString(), 16000), requestPath);
        lock (gate)
        {
            recent.AddFirst(row);
            if (recent.Count > Capacity)
                recent.RemoveLast();
            try
            {
                System.IO.Directory.CreateDirectory(directory);
                File.AppendAllText(FileFor(DateOnly.FromDateTime(row.OccurredAt.ToLocalTime().DateTime)),
                    JsonSerializer.Serialize(row, Json) + "\n", Encoding.UTF8);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Không ghi được file thì vẫn còn bản trong bộ nhớ; không được log lại ở đây (tránh vòng lặp).
            }
        }
    }

    /// <summary>date = null: lấy các lỗi gần nhất trong bộ nhớ; có date: đọc file của ngày đó (giờ máy chủ).</summary>
    public AdminErrorLogPage Query(DateOnly? date, string? level, string? search, int take)
    {
        take = Math.Clamp(take, 1, 500);
        List<AdminErrorLogRow> rows;
        lock (gate)
            rows = date is { } day ? ReadDay(day) : recent.ToList();

        IEnumerable<AdminErrorLogRow> filtered = rows;
        if (!string.IsNullOrWhiteSpace(level))
            filtered = filtered.Where(row => string.Equals(row.Level, level, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(search))
        {
            string text = search.Trim();
            filtered = filtered.Where(row => row.Message.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                                             row.Category.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                                             (row.RequestPath?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false));
        }
        var list = filtered.ToList();
        return new AdminErrorLogPage(list.Take(take).ToList(), list.Count);
    }

    private List<AdminErrorLogRow> ReadDay(DateOnly day)
    {
        string path = FileFor(day);
        if (!File.Exists(path))
            return [];
        var rows = new List<AdminErrorLogRow>();
        foreach (string line in File.ReadLines(path, Encoding.UTF8))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            try
            {
                if (JsonSerializer.Deserialize<AdminErrorLogRow>(line, Json) is { } row)
                    rows.Add(row);
            }
            catch (JsonException)
            {
                // Bỏ qua dòng hỏng (ví dụ server tắt giữa lúc ghi).
            }
        }
        rows.Reverse();
        return rows;
    }

    private string FileFor(DateOnly day) => Path.Combine(directory, $"errors-{day:yyyyMMdd}.jsonl");

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max] + "…";
}

/// <summary>Đưa mọi log mức Warning trở lên (kể cả ngoại lệ toàn cục) vào AdminErrorLogStore.</summary>
public sealed class AdminErrorLogProvider(AdminErrorLogStore store, IHttpContextAccessor accessor) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new StoreLogger(store, accessor, categoryName);

    public void Dispose()
    {
    }

    private sealed class StoreLogger(AdminErrorLogStore store, IHttpContextAccessor accessor, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning && logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;
            string? path = null;
            try
            {
                path = accessor.HttpContext?.Request.Path.Value;
            }
            catch (ObjectDisposedException)
            {
            }
            store.Add(logLevel.ToString(), category, formatter(state, exception), exception, path);
        }
    }
}
