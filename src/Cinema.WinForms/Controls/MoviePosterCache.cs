using System.Runtime.InteropServices;

namespace Cinema.WinForms.Controls;

internal sealed class MoviePosterCache
{
    private const int Capacity = 48;
    private static readonly HttpClient PosterClient = new(new HttpClientHandler
    {
        UseCookies = false,
        MaxConnectionsPerServer = 4
    })
    {
        MaxResponseContentBufferSize = 2 * 1024 * 1024,
        Timeout = TimeSpan.FromSeconds(8)
    };

    private readonly Dictionary<Uri, Task<byte[]?>> downloads = [];

    // Accessed by the showtime view on the UI thread, including after a filter rebuilds its cards.
    private Task<byte[]?> GetAsync(Uri uri)
    {
        if (downloads.TryGetValue(uri, out var existing))
            return existing;

        if (downloads.Count >= Capacity)
            downloads.Remove(downloads.Keys.First());

        return downloads[uri] = DownloadAsync(uri);
    }

    internal async Task<Image?> LoadImageAsync(Uri uri)
    {
        byte[]? bytes = await GetAsync(uri).ConfigureAwait(false);
        if (bytes is null)
            return null;

        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var source = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
            double scale = Math.Min(1.0, Math.Min(480.0 / source.Width, 600.0 / source.Height));
            return new Bitmap(source, Math.Max(1, (int)(source.Width * scale)), Math.Max(1, (int)(source.Height * scale)));
        }
        catch (Exception ex) when (ex is ArgumentException or ExternalException or OutOfMemoryException)
        {
            return null;
        }
    }

    internal async Task LoadIntoAsync(PictureBox picture, Uri? uri)
    {
        picture.Tag = uri;
        var previous = picture.Image;
        picture.Image = null;
        previous?.Dispose();
        if (uri is null)
            return;

        var image = await LoadImageAsync(uri);
        if (picture.IsDisposed || picture.Disposing || !Equals(picture.Tag, uri))
            image?.Dispose();
        else
        {
            picture.Image?.Dispose();
            picture.Image = image;
        }
    }

    private static async Task<byte[]?> DownloadAsync(Uri uri)
    {
        try
        {
            using var response = await PosterClient.GetAsync(uri).ConfigureAwait(false);
            return response.IsSuccessStatusCode
                ? await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false)
                : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException)
        {
            return null;
        }
    }
}
