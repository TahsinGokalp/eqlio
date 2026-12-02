using Eqlio.Core.Scans;

namespace Eqlio.Tests;

public class ScanUrlTests
{
    [Theory]
    [InlineData("https://example.com", "https://example.org/")]
    [InlineData("  http://example.com/a?b=1  ", "http://example.com/a?b=1")]
    public void Accepts_http_and_https_addresses(string input, string expected)
    {
        Assert.True(ScanUrl.TryNormalize(input, out var url));
        Assert.Equal(expected, url);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("example.com")]
    [InlineData("ftp://example.com")]
    [InlineData("file:///etc/passwd")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://user:secret@example.com")]
    public void Rejects_everything_else(string? input)
    {
        Assert.False(ScanUrl.TryNormalize(input, out _));
    }
}
