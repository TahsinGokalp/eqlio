using Eqlio.Scanner.Crawling;

namespace Eqlio.Tests.Crawling;

public class CrawlUrlTests
{
    private static readonly Uri Base = new("https://example.com/blog/post");

    [Theory]
    [InlineData("/a#top", "https://example.com/a")]
    [InlineData("other", "https://example.com/blog/other")]
    [InlineData("HTTPS://Example.COM:443/A", "https://example.com/A")]
    [InlineData("/a?utm_source=x&id=5&fbclid=1&UTM_medium=y", "https://example.com/a?id=5")]
    [InlineData("/a?gclid=1", "https://example.com/a")]
    [InlineData("/a?", "https://example.com/a")]
    [InlineData("//cdn.example.org/x", "https://cdn.example.org/x")]
    [InlineData("http://example.com:8080/", "http://example.com:8080/")]
    public void Normalises_addresses(string href, string expected)
    {
        Assert.True(CrawlUrl.TryNormalize(href, Base, out var uri));
        Assert.Equal(expected, uri.AbsoluteUri);
    }

    [Theory]
    [InlineData("mailto:someone@example.com")]
    [InlineData("javascript:void(0)")]
    [InlineData("tel:+1234")]
    [InlineData("ftp://example.com/file")]
    [InlineData("https://user:secret@example.com/")]
    [InlineData("")]
    public void Refuses_addresses_that_are_not_web_pages(string href)
    {
        Assert.False(CrawlUrl.TryNormalize(href, Base, out _));
    }

    [Fact]
    public void Origins_compare_scheme_host_and_port()
    {
        Assert.Equal("https://example.com", CrawlUrl.Origin(new Uri("https://EXAMPLE.com/a?b")));
        Assert.Equal("http://example.com:8080", CrawlUrl.Origin(new Uri("http://example.com:8080/")));
        Assert.NotEqual(CrawlUrl.Origin(new Uri("http://example.com/")), CrawlUrl.Origin(new Uri("https://example.com/")));
    }

    [Theory]
    [InlineData("https://example.com/report.pdf", true)]
    [InlineData("https://example.com/photo.JPG", true)]
    [InlineData("https://example.com/archive.zip?x=1", true)]
    [InlineData("https://example.com/page.html", false)]
    [InlineData("https://example.com/v1.2/page", false)]
    [InlineData("https://example.com/about", false)]
    public void Recognises_files_that_are_not_pages(string url, bool isFile)
    {
        Assert.Equal(isFile, CrawlUrl.LooksLikeFile(new Uri(url)));
    }
}
