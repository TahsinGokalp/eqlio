using Eqlio.Scanner.Crawling;

namespace Eqlio.Tests.Crawling;

public class PathPatternTests
{
    [Theory]
    [InlineData("/blog/*", "/blog/", true)]
    [InlineData("/blog/*", "/blog/2026/post?page=2", true)]
    [InlineData("/blog/*", "/blog", false)]
    [InlineData("/blog/*", "/news/blog/x", false)]
    [InlineData("/*.html", "/a/b.html", true)]
    [InlineData("/about", "/about", true)]
    [InlineData("/about", "/about-us", false)]
    [InlineData("/a.b", "/axb", false)]
    [InlineData("/Admin/*", "/admin/x", false)]
    public void Matches_the_whole_path(string pattern, string path, bool matches)
    {
        Assert.Equal(matches, new PathPattern(pattern).IsMatch(path));
    }

    [Fact]
    public void Filter_needs_an_include_match_and_no_exclude_match()
    {
        var filter = new PathFilter(["/docs/*"], ["/docs/private/*"]);

        Assert.True(filter.Allows(new Uri("https://example.com/docs/intro")));
        Assert.False(filter.Allows(new Uri("https://example.com/docs/private/key")));
        Assert.False(filter.Allows(new Uri("https://example.com/blog/")));
        Assert.True(new PathFilter([], []).Allows(new Uri("https://example.com/anything")));
    }
}
