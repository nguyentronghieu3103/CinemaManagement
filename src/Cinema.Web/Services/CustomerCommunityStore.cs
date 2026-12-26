using System.Text.Json;
using Cinema.BLL.Services;
using Cinema.Shared;

namespace Cinema.Web.Services;

public sealed record CustomerReviewItem(
    string Id,
    int MovieId,
    int UserAccountId,
    string Author,
    int Rating,
    string Content,
    string CreatedAt);

public sealed class CustomerCommunityStore : IMovieReviewSource
{
    private sealed class StoreData
    {
        public Dictionary<string, List<int>> FavoritesByUser { get; set; } = new();
        public Dictionary<string, List<CustomerReviewItem>> ReviewsByMovie { get; set; } = new();
    }

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _filePath;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private StoreData? _cache;

    public CustomerCommunityStore(IHostEnvironment env)
    {
        string dir = Path.Combine(env.ContentRootPath, "App_Data");
        Directory.CreateDirectory(dir);
        _filePath = Path.Combine(dir, "customer-community.json");
    }

    public async Task<int[]> GetFavoritesAsync(int userAccountId, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var data = await LoadUnlockedAsync(ct);
            string key = userAccountId.ToString();
            return data.FavoritesByUser.TryGetValue(key, out var list) ? list.ToArray() : [];
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<(bool Saved, int[] Favorites)> ToggleFavoriteAsync(int userAccountId, int movieId, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var data = await LoadUnlockedAsync(ct);
            string key = userAccountId.ToString();
            if (!data.FavoritesByUser.TryGetValue(key, out var list))
            {
                list = [];
                data.FavoritesByUser[key] = list;
            }

            bool saved;
            if (list.Contains(movieId))
            {
                list.RemoveAll(id => id == movieId);
                saved = false;
            }
            else
            {
                list.Insert(0, movieId);
                if (list.Count > 100) list.RemoveRange(100, list.Count - 100);
                saved = true;
            }

            await SaveUnlockedAsync(data, ct);
            return (saved, list.ToArray());
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<CustomerReviewItem>> GetReviewsAsync(int movieId, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var data = await LoadUnlockedAsync(ct);
            string key = movieId.ToString();
            return data.ReviewsByMovie.TryGetValue(key, out var list) ? OnePerUser(list).ToArray() : [];
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<MovieReviewScore>> GetScoresAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var data = await LoadUnlockedAsync(ct);
            return data.ReviewsByMovie.Values.SelectMany(OnePerUser)
                .Select(r => new MovieReviewScore(r.MovieId, r.UserAccountId, r.Rating)).ToArray();
        }
        finally
        {
            _gate.Release();
        }
    }

    // Đánh giá mới nằm đầu danh sách. Trước đây một khách gửi được nhiều lần, chỉ lấy lần gần nhất.
    private static IEnumerable<CustomerReviewItem> OnePerUser(IEnumerable<CustomerReviewItem> reviews) =>
        reviews.DistinctBy(r => r.UserAccountId);

    /// <summary>Lưu đánh giá, hoặc trả về null nếu khách đã đánh giá phim này.</summary>
    public async Task<CustomerReviewItem?> AddReviewAsync(
        int movieId,
        int userAccountId,
        string author,
        int rating,
        string content,
        CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var data = await LoadUnlockedAsync(ct);
            string key = movieId.ToString();
            if (!data.ReviewsByMovie.TryGetValue(key, out var list))
            {
                list = [];
                data.ReviewsByMovie[key] = list;
            }
            if (list.Any(r => r.UserAccountId == userAccountId)) return null;

            var localNow = new DateTimeOffset(DateTime.UtcNow, TimeSpan.Zero).ToOffset(CinemaLocalTime.Offset);
            var item = new CustomerReviewItem(
                Id: Guid.NewGuid().ToString("N")[..12],
                MovieId: movieId,
                UserAccountId: userAccountId,
                Author: string.IsNullOrWhiteSpace(author) ? "Hội viên Storyline" : author.Trim(),
                Rating: Math.Clamp(rating, 1, 5),
                Content: content.Trim(),
                CreatedAt: localNow.ToString("dd/MM/yyyy HH:mm"));

            list.Insert(0, item);
            await SaveUnlockedAsync(data, ct);
            return item;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> DeleteReviewAsync(int movieId, string reviewId, int userAccountId, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var data = await LoadUnlockedAsync(ct);
            string key = movieId.ToString();
            if (!data.ReviewsByMovie.TryGetValue(key, out var list)) return false;

            if (!list.Any(r => r.Id == reviewId && r.UserAccountId == userAccountId)) return false;
            // Xóa cả các lần gửi cũ của khách, để đánh giá cũ không hiện lại.
            list.RemoveAll(r => r.UserAccountId == userAccountId);

            await SaveUnlockedAsync(data, ct);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<StoreData> LoadUnlockedAsync(CancellationToken ct)
    {
        if (_cache is not null) return _cache;
        if (!File.Exists(_filePath))
        {
            _cache = new StoreData();
            return _cache;
        }

        try
        {
            string json = await File.ReadAllTextAsync(_filePath, ct);
            _cache = JsonSerializer.Deserialize<StoreData>(json, JsonOpts) ?? new StoreData();
        }
        catch
        {
            _cache = new StoreData();
        }
        return _cache;
    }

    private async Task SaveUnlockedAsync(StoreData data, CancellationToken ct)
    {
        _cache = data;
        string tmp = _filePath + ".tmp";
        string json = JsonSerializer.Serialize(data, JsonOpts);
        await File.WriteAllTextAsync(tmp, json, ct);
        File.Move(tmp, _filePath, overwrite: true);
    }
}
