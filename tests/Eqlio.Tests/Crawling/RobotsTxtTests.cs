using Eqlio.Scanner.Crawling;

namespace Eqlio.Tests.Crawling;

public class RobotsTxtTests
{
    private const string Sample = """
        # comment
        User-agent: *
        Disallow: /private/
        Disallow: /*.json$
        Allow: /private/open
        Crawl-delay: 2

        User-agent: OtherBot
        User-agent: eqlio
        Disallow: /only-for-others/

        Sitemap: https://example.com/sitemap.xml
        Sitemap: https://example.com/news-sitemap.xml
        """;

    [Fact]
    public void The_group_naming_the_crawler_wins_over_the_wildcard_group()
    {
        var robots = RobotsTxt.Parse(Sample, "Eqlio");

        Assert.False(robots.IsAllowed("/only-for-others/page"));
        Assert.True(robots.IsAllowed("/private/page"));
        Assert.Null(robots.CrawlDelay);
    }

    [Fact]
    public void The_longest_rule_decides_and_wildcards_and_anchors_work()
    {
        var robots = RobotsTxt.Parse(Sample, "SomeoneElse");

        Assert.False(robots.IsAllowed("/private/page"));
        Assert.True(robots.IsAllowed("/private/open/page"));
        Assert.False(robots.IsAllowed("/data/list.json"));
        Assert.True(robots.IsAllowed("/data/list.json?x=1"));
        Assert.True(robots.IsAllowed("/"));
        Assert.True(robots.IsAllowed("/robots.txt"));
        Assert.Equal(TimeSpan.FromSeconds(2), robots.CrawlDelay);
    }

    [Fact]
    public void Lists_the_declared_sitemaps()
    {
        var robots = RobotsTxt.Parse(Sample, "Eqlio");

        Assert.Equal(["https://example.com/sitemap.xml", "https://example.com/news-sitemap.xml"], robots.Sitemaps);
    }

    [Fact]
    public void Allow_wins_a_tie_and_an_empty_disallow_allows_everything()
    {
        Assert.True(RobotsTxt.Parse("User-agent: *\nDisallow: /a\nAllow: /a", "Eqlio").IsAllowed("/a"));
        Assert.True(RobotsTxt.Parse("User-agent: *\nDisallow:", "Eqlio").IsAllowed("/anything"));
        Assert.False(RobotsTxt.Parse("User-agent: *\nDisallow: /", "Eqlio").IsAllowed("/anything"));
    }

    [Fact]
    public void Percent_escaped_unreserved_characters_match_their_plain_form()
    {
        var robots = RobotsTxt.Parse("User-agent: *\nDisallow: /~joe/", "Eqlio");

        Assert.False(robots.IsAllowed("/%7Ejoe/index.html"));
    }

    [Fact]
    public void Many_wildcards_do_not_take_long()
    {
        var robots = RobotsTxt.Parse("User-agent: *\nDisallow: /" + string.Concat(Enumerable.Repeat("*a", 40)) + "b", "Eqlio");
        var started = DateTime.UtcNow;

        Assert.True(robots.IsAllowed("/" + new string('a', 2000)));
        Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void Disallow_all_refuses_everything_but_robots_txt()
    {
        Assert.False(RobotsTxt.DisallowAll.IsAllowed("/"));
        Assert.True(RobotsTxt.AllowAll.IsAllowed("/private"));
    }
}
