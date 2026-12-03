using System.IO.Compression;
using System.Text;
using Eqlio.Scanner.Crawling;

namespace Eqlio.Tests.Crawling;

public class SitemapReaderTests
{
    [Fact]
    public async Task Reads_page_addresses_and_ignores_image_entries()
    {
        const string xml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9" xmlns:image="http://www.google.com/schemas/sitemap-image/1.1">
              <url><loc> https://example.com/ </loc><lastmod>2026-01-01</lastmod></url>
              <url>
                <loc>https://example.com/about</loc>
                <image:image><image:loc>https://example.com/photo.jpg</image:loc></image:image>
              </url>
            </urlset>
            """;

        var content = await SitemapReader.ReadAsync(Stream(xml), 100, CancellationToken.None);

        Assert.Equal(["https://example.com/", "https://example.com/about"], content.Pages);
        Assert.Empty(content.Sitemaps);
    }

    [Fact]
    public async Task Reads_sitemap_indexes()
    {
        const string xml = """
            <sitemapindex xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
              <sitemap><loc>https://example.com/a.xml</loc></sitemap>
              <sitemap><loc>https://example.com/b.xml.gz</loc></sitemap>
            </sitemapindex>
            """;

        var content = await SitemapReader.ReadAsync(Stream(xml), 100, CancellationToken.None);

        Assert.Equal(["https://example.com/a.xml", "https://example.com/b.xml.gz"], content.Sitemaps);
        Assert.Empty(content.Pages);
    }

    [Fact]
    public async Task Reads_gzip_compressed_files_and_stops_at_the_entry_limit()
    {
        var xml = new StringBuilder("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
        for (var i = 0; i < 100; i++)
        {
            xml.Append($"<url><loc>https://example.com/p{i}</loc></url>");
        }

        xml.Append("</urlset>");
        var compressed = new MemoryStream();
        await using (var gzip = new GZipStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            await gzip.WriteAsync(Encoding.UTF8.GetBytes(xml.ToString()));
        }

        compressed.Position = 0;
        var content = await SitemapReader.ReadAsync(compressed, 10, CancellationToken.None);

        Assert.Equal(10, content.Pages.Count);
        Assert.Equal("https://example.com/p9", content.Pages[^1]);
    }

    [Fact]
    public async Task Refuses_document_type_definitions()
    {
        const string xml = """
            <?xml version="1.0"?>
            <!DOCTYPE urlset [<!ENTITY x "https://example.com/secret">]>
            <urlset><url><loc>&x;</loc></url></urlset>
            """;

        await Assert.ThrowsAsync<System.Xml.XmlException>(() => SitemapReader.ReadAsync(Stream(xml), 100, CancellationToken.None));
    }

    private static MemoryStream Stream(string text) => new(Encoding.UTF8.GetBytes(text));
}
