using System.Net;
using System.Net.Http.Json;
using Eqlio.Api;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Hosting;

/// <summary>Running behind a reverse proxy, under a public address, and the health check.</summary>
[Collection(PostgresCollection.Name)]
public sealed class HostingTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Forwarded_headers_are_ignored_unless_the_proxy_is_trusted()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());

        var response = await SessionOverForwardedHttpsAsync(app);

        Assert.DoesNotContain(response.Headers.GetValues("Set-Cookie"), cookie => cookie.Contains("secure", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task A_trusted_proxy_makes_the_request_count_as_https()
    {
        await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?>
        {
            ["ReverseProxy:TrustedNetworks"] = "*",
        });

        var response = await SessionOverForwardedHttpsAsync(app);

        Assert.All(response.Headers.GetValues("Set-Cookie"), cookie => Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("*", 1)]
    [InlineData("10.0.0.5", null)]
    public void Trusting_every_sender_reads_only_the_nearest_forwarded_address(string trusted, int? limit)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ReverseProxy:TrustedNetworks"] = trusted })
            .Build();
        using var services = new ServiceCollection().AddEqlioReverseProxy(configuration).BuildServiceProvider();

        var options = services.GetRequiredService<Microsoft.Extensions.Options.IOptions<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>>().Value;

        Assert.Equal(limit, options.ForwardLimit);
    }

    [Fact]
    public async Task An_invalid_trusted_network_stops_the_api_at_start_up()
    {
        await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?>
        {
            ["ReverseProxy:TrustedNetworks"] = "proxy.example.org",
        });

        var error = Assert.Throws<InvalidOperationException>(() => app.NewClient());
        Assert.Contains("ReverseProxy:TrustedNetworks", error.Message);
    }

    [Fact]
    public async Task The_public_address_is_given_to_the_embed_code()
    {
        await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?>
        {
            ["PublicUrl"] = "https://eqlio.example.org/",
        });
        var admin = await app.AdminClientAsync();

        var info = await admin.Http.GetFromJsonAsync<Dictionary<string, object?>>("/api/toolbar");

        Assert.Equal("https://eqlio.example.org", info!["publicUrl"]?.ToString());
    }

    [Theory]
    [InlineData("eqlio.example.org")]
    [InlineData("https://example.org/eqlio")]
    [InlineData("ftp://example.org")]
    public async Task A_public_address_with_a_path_or_another_scheme_stops_the_api(string value)
    {
        await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?> { ["PublicUrl"] = value });

        var error = Assert.Throws<InvalidOperationException>(() => app.NewClient());
        Assert.Contains("PublicUrl", error.Message);
    }

    [Fact]
    public async Task The_interface_cannot_be_framed_and_loads_only_from_the_installation()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var http = app.NewClient().Http;

        foreach (var path in new[] { "/healthz", "/api/session", "/projects" })
        {
            var response = await http.GetAsync(path);
            Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
            Assert.Equal("same-origin", response.Headers.GetValues("Referrer-Policy").Single());
            Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
            var policy = response.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Contains("frame-ancestors 'none'", policy);
            Assert.Contains("script-src 'self';", policy);
        }

        // The toolbar script is for other sites.
        var toolbar = await http.GetAsync("/toolbar/eqlio-toolbar.js");
        Assert.False(toolbar.Headers.Contains("X-Frame-Options"));
        Assert.False(toolbar.Headers.Contains("Content-Security-Policy"));
    }

    [Fact]
    public async Task Unknown_api_paths_are_not_found_even_when_they_look_like_files()
    {
        var webRoot = Directory.CreateTempSubdirectory("eqlio-webroot-").FullName;
        try
        {
            await File.WriteAllTextAsync(Path.Combine(webRoot, "index.html"), "<!doctype html><title>Eqlio</title>");
            await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?> { ["webroot"] = webRoot });
            var admin = await app.AdminClientAsync();

            // The interface's own addresses still get index.html.
            var page = await admin.Http.GetAsync("/projects");
            Assert.Equal(HttpStatusCode.OK, page.StatusCode);
            Assert.Equal("text/html", page.Content.Headers.ContentType?.MediaType);

            foreach (var path in new[] { "/api/nothing", "/api/x.json", "/api/scans/x.json", "/api/a/b.txt", "/api/index.html" })
            {
                var response = await admin.Http.GetAsync(path);
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
                Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            }

            // Without a session the answer is still JSON, never the interface.
            var anonymous = await app.NewClient().Http.GetAsync("/api/x.json");
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
            Assert.NotEqual("text/html", anonymous.Content.Headers.ContentType?.MediaType);
        }
        finally
        {
            Directory.Delete(webRoot, recursive: true);
        }
    }

    [Fact]
    public async Task The_health_check_reports_the_database()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var response = await app.NewClient().Http.GetAsync("/healthz");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using var unreachable = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = "Host=127.0.0.1;Port=1;Database=eqlio;Username=eqlio;Password=x;Timeout=2",
        });

        // Migrations run at start-up, so an API without a database does not start at all.
        Assert.ThrowsAny<Exception>(() => unreachable.NewClient());
    }

    private static async Task<HttpResponseMessage> SessionOverForwardedHttpsAsync(EqlioApp app)
    {
        var client = app.NewClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/session");
        request.Headers.Add("X-Forwarded-Proto", "https");
        request.Headers.Add("X-Forwarded-For", "203.0.113.7");
        var response = await client.Http.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return response;
    }
}
