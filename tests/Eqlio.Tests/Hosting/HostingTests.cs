using System.Net;
using System.Net.Http.Json;
using Eqlio.Tests.Accounts;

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
