namespace Cinema.Shared;

public static class MovieMediaLinks
{
    public const int MaxLength = 1000;
    public const string PosterError = "Nhập link HTTP/HTTPS hoặc đường dẫn ảnh trong /images/posters/.";
    public const string TrailerError = "Nhập link trailer bắt đầu bằng http:// hoặc https://.";

    public static bool IsPosterValid(string? value, string? saved = null) => IsValid(value, saved, allowLocalPoster: true);

    public static bool IsTrailerValid(string? value, string? saved = null) => IsValid(value, saved, allowLocalPoster: false);

    private static bool IsValid(string? value, string? saved, bool allowLocalPoster)
    {
        if (string.IsNullOrWhiteSpace(value))
            return true;

        string link = value.Trim();
        if (link.Length > MaxLength)
            return false;
        if (link == saved?.Trim())
            return true;
        if (value.Any(char.IsControl) || link.Any(char.IsWhiteSpace) || link.Contains('\\'))
            return false;

        if (allowLocalPoster && link.StartsWith("/images/posters/", StringComparison.Ordinal))
        {
            string path = Uri.UnescapeDataString(link["/images/posters/".Length..]);
            return path.IndexOfAny(['\\', '?', '#']) < 0 && !path.Any(char.IsControl) &&
                path.Split('/').All(part => part.Length > 0 && part is not ("." or ".."));
        }

        return Uri.TryCreate(link, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" &&
            uri.Host.Length > 0 && uri.UserInfo.Length == 0;
    }
}
