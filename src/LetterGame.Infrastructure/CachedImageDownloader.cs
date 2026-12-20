using System.Security.Cryptography;
using System.Text;

namespace LetterGame.Infrastructure;

/// <summary>Pobiera zdalne obrazki i przechowuje je w zapisywalnym katalogu użytkownika.</summary>
public sealed class CachedImageDownloader(HttpClient httpClient, string? cacheDirectory = null)
{
    private readonly string _cacheDirectory = cacheDirectory
        ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LearnLetterAndNumber",
            "Images");

    public async Task<string> DownloadAsync(string imageUrl, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var imageUri)
            || imageUri.Scheme is not ("http" or "https"))
        {
            throw new UriFormatException("Image URL must be an absolute HTTP or HTTPS address.");
        }

        Directory.CreateDirectory(_cacheDirectory);
        var imageKey = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(imageUri.AbsoluteUri)));
        foreach (var supportedExtension in SupportedExtensions)
        {
            var existingPath = Path.Combine(_cacheDirectory, imageKey + supportedExtension);
            if (File.Exists(existingPath))
            {
                return existingPath;
            }
        }

        using var response = await httpClient.GetAsync(imageUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        var extension = GetImageExtension(response.Content.Headers.ContentType?.MediaType, imageUri);
        var cachedPath = Path.Combine(_cacheDirectory, imageKey + extension);
        if (File.Exists(cachedPath))
        {
            return cachedPath;
        }

        var temporaryPath = cachedPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using (var destination = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous))
            {
                await source.CopyToAsync(destination, cancellationToken);
                await destination.FlushAsync(cancellationToken);
                if (destination.Length == 0)
                {
                    throw new InvalidDataException("The downloaded image is empty.");
                }
            }

            try
            {
                File.Move(temporaryPath, cachedPath);
            }
            catch (IOException) when (File.Exists(cachedPath))
            {
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }

        return cachedPath;
    }

    private static readonly string[] SupportedExtensions = [".jpg", ".png", ".gif", ".bmp", ".tiff"];

    private static string GetImageExtension(string? mediaType, Uri imageUri) => mediaType?.ToLowerInvariant() switch
    {
        "image/jpeg" or "image/jpg" => ".jpg",
        "image/png" => ".png",
        "image/gif" => ".gif",
        "image/bmp" => ".bmp",
        "image/tiff" => ".tiff",
        null => TryGetImageExtension(imageUri)
            ?? throw new InvalidDataException("The image response has no supported image type."),
        _ => throw new InvalidDataException($"Unsupported image type: {mediaType}.")
    };

    private static string? TryGetImageExtension(Uri imageUri) =>
        Path.GetExtension(imageUri.AbsolutePath).ToLowerInvariant() switch
        {
            ".jpeg" or ".jpg" => ".jpg",
            ".png" => ".png",
            ".gif" => ".gif",
            ".bmp" => ".bmp",
            ".tif" or ".tiff" => ".tiff",
            _ => null
        };
}
