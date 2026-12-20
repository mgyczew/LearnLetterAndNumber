using System.Net;
using System.Net.Http.Headers;
using LetterGame.Infrastructure;

namespace LetterGame.Tests;

public sealed class CachedImageDownloaderTests
{
    [Fact]
    public async Task Downloads_an_image_once_and_reuses_the_local_cache()
    {
        var cacheDirectory = Path.Combine(Path.GetTempPath(), $"letter-game-images-{Guid.NewGuid():N}");
        var imageBytes = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
        var handler = new StubHttpMessageHandler(imageBytes);
        using var httpClient = new HttpClient(handler);
        var downloader = new CachedImageDownloader(httpClient, cacheDirectory);

        try
        {
            var firstPath = await downloader.DownloadAsync("https://example.test/cat.png");
            var secondPath = await downloader.DownloadAsync("https://example.test/cat.png");

            Assert.Equal(firstPath, secondPath);
            Assert.Equal(imageBytes, await File.ReadAllBytesAsync(firstPath));
            Assert.Equal(1, handler.RequestCount);
        }
        finally
        {
            if (Directory.Exists(cacheDirectory))
            {
                Directory.Delete(cacheDirectory, recursive: true);
            }
        }
    }

    private sealed class StubHttpMessageHandler(byte[] imageBytes) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            var content = new ByteArrayContent(imageBytes);
            content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }
}
