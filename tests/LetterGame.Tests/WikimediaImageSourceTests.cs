using System.Net;
using LetterGame.Infrastructure;

namespace LetterGame.Tests;

public sealed class WikimediaImageSourceTests
{
    [Fact]
    public async Task Skips_results_without_the_word_in_the_file_title()
    {
        const string responseJson = """
            {
              "query": {
                "pages": {
                  "1": {
                    "title": "File:Dog.jpg",
                    "imageinfo": [{ "thumburl": "https://example.test/dog.jpg", "descriptionurl": "https://example.test/dog" }]
                  },
                  "2": {
                    "title": "File:Domestic_Kot.jpg",
                    "imageinfo": [{ "thumburl": "https://example.test/cat.jpg", "descriptionurl": "https://example.test/cat" }]
                  }
                }
              }
            }
            """;
        using var httpClient = new HttpClient(new StubHttpMessageHandler(responseJson));
        var imageSource = new WikimediaImageSource(httpClient);

        var image = await imageSource.GetImageAsync("KOT animal", CancellationToken.None);

        Assert.NotNull(image);
        Assert.Equal("https://example.test/cat.jpg", image.ImageUrl);
    }

    [Fact]
    public async Task Uses_relevant_search_result_when_file_title_uses_another_language()
    {
        const string responseJson = """
            {
              "query": {
                "pages": {
                  "1": {
                    "title": "File:Apple.jpg",
                    "imageinfo": [{ "thumburl": "https://example.test/apple.jpg", "descriptionurl": "https://example.test/apple" }]
                  }
                }
              }
            }
            """;
        using var httpClient = new HttpClient(new StubHttpMessageHandler(responseJson));
        var imageSource = new WikimediaImageSource(httpClient);

        var image = await imageSource.GetImageAsync("JAB£KO fruit", CancellationToken.None);

        Assert.NotNull(image);
        Assert.Equal("https://example.test/apple.jpg", image.ImageUrl);
        Assert.Equal("https://example.test/apple", image.SourceUrl);
    }

    [Fact]
    public async Task Returns_no_image_when_search_has_no_results()
    {
        using var httpClient = new HttpClient(new StubHttpMessageHandler("""{"query":{"pages":{}}}"""));
        var imageSource = new WikimediaImageSource(httpClient);

        var image = await imageSource.GetImageAsync("KOT animal", CancellationToken.None);

        Assert.Null(image);
    }

    private sealed class StubHttpMessageHandler(string responseJson) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseJson)
            });
    }
}
