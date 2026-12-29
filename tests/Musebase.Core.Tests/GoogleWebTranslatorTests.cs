using System.Net;
using System.Text;
using Musebase.Core.Translation;
using Xunit;

namespace Musebase.Core.Tests;

public class GoogleWebTranslatorTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MapsSentenceSegmentsToLinesOnlyWhenTheSourceMatches(bool mismatched)
    {
        using var handler = new GoogleHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(mismatched
                ? """[[["早上好。\n","Good morning.\n"],["图书馆。","Some other line."]],null,"en"]"""
                : """[[["早上好。\n","Good morning.\n"],["这是一座图书馆。","This is a library."],["九点开门。"," It opens at nine."]],null,"en"]""",
                Encoding.UTF8, "application/json"),
        });
        using var http = new HttpClient(handler);
        var translator = TranslatorRegistry.Build("google-web", new TranslatorOptions(Http: http));
        Assert.NotNull(translator);

        var result = await translator.TranslateAsync(
            ["Good morning.", "", "This is a library. It opens at nine."], "ZH-HANS");

        Assert.Equal(mismatched ? new string?[] { null, null, null } : ["早上好。", null, "这是一座图书馆。九点开门。"], result);
        var request = Assert.Single(handler.RequestUris);
        Assert.Equal("translate.googleapis.com", request.Host);
        Assert.Contains("sl=auto&tl=zh-CN", request.Query);
        Assert.Contains("q=Good morning.\nThis is a library. It opens at nine.", Uri.UnescapeDataString(request.Query));
    }

    [Fact]
    public async Task RateLimitStopsTheRemainingBatchesAndReportsItsStatus()
    {
        using var handler = new GoogleHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));
        using var http = new HttpClient(handler);
        var translator = TranslatorRegistry.Build("google-web", new TranslatorOptions(Http: http));
        Assert.NotNull(translator);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => translator.TranslateAsync(
            Enumerable.Range(0, 100).Select(i => $"Sentence number {i}.").ToArray(), "ZH-HANS"));

        Assert.Equal(HttpStatusCode.TooManyRequests, ex.StatusCode);
        Assert.Single(handler.RequestUris);
    }

    private sealed class GoogleHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<Uri> RequestUris { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUris.Add(request.RequestUri!);
            return Task.FromResult(respond(request));
        }
    }
}
