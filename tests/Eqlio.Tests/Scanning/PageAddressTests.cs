using Eqlio.Core.Scans;

namespace Eqlio.Tests.Scanning;

public sealed class PageAddressTests
{
    [Theory]
    [InlineData("https://example.com/docs", "https://example.com/docs/")]
    [InlineData("https://example.com/docs", "http://EXAMPLE.com:80/docs")]
    [InlineData("https://example.com/docs", "https://example.com:443/docs#intro")]
    [InlineData("https://example.com/", "https://example.com")]
    [InlineData("https://example.com/?a=1&b=2", "https://example.com/?b=2&a=1&utm_source=mail&gclid=x")]
    [InlineData("https://example.com/docs", "https://example.com./docs")]
    public void Addresses_of_the_same_page_have_the_same_key(string a, string b) =>
        Assert.Equal(PageAddress.Key(a), PageAddress.Key(b));

    [Theory]
    [InlineData("https://example.com/docs", "https://example.com/Docs")]
    [InlineData("https://example.com/docs", "https://example.com:8443/docs")]
    [InlineData("https://example.com/docs?page=1", "https://example.com/docs?page=2")]
    [InlineData("https://example.com/docs", "https://www.example.com/docs")]
    public void Addresses_of_other_pages_have_other_keys(string a, string b) =>
        Assert.NotEqual(PageAddress.Key(a), PageAddress.Key(b));

    [Fact]
    public void A_page_has_the_keys_of_both_its_addresses()
    {
        Assert.Equal(["example.com/a", "example.com/b"], PageAddress.Keys("https://example.com/a", "https://example.com/b/"));
        Assert.Equal(["example.com/a"], PageAddress.Keys("https://example.com/a", "http://example.com/a/"));
        Assert.Equal(["example.com/a"], PageAddress.Keys("https://example.com/a", null));
    }
}
