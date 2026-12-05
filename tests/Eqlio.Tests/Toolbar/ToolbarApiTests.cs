using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Eqlio.Tests.Accounts;

namespace Eqlio.Tests.Toolbar;

[Collection(PostgresCollection.Name)]
public sealed class ToolbarApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Script = "/*! Eqlio visitor toolbar 1.2.3 | AGPL-3.0 */(()=>{})();\n";

    private readonly string scriptPath = Path.Combine(Path.GetTempPath(), $"eqlio-toolbar-{Guid.NewGuid():N}.js");
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        await File.WriteAllTextAsync(scriptPath, Script);
        app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?> { ["Toolbar:ScriptPath"] = scriptPath });
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync()
    {
        await app.DisposeAsync();
        File.Delete(scriptPath);
    }

    [Fact]
    public async Task Info_names_the_versioned_address_and_its_integrity_value()
    {
        var info = (await admin.Http.GetFromJsonAsync<Info>("/api/toolbar"))!;
        var bytes = Encoding.UTF8.GetBytes(Script);
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes))[..10];

        Assert.True(info.Available);
        Assert.Equal("1.2.3", info.Version);
        Assert.Equal($"/toolbar/1.2.3-{hash}/eqlio-toolbar.js", info.Path);
        Assert.Equal("/toolbar/eqlio-toolbar.js", info.LatestPath);
        Assert.Equal("sha384-" + Convert.ToBase64String(SHA384.HashData(bytes)), info.Integrity);
        Assert.Equal(bytes.Length, info.Bytes);

        var anonymous = await app.NewClient().Http.GetAsync("/api/toolbar");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task The_script_is_served_without_a_session_to_any_origin()
    {
        var info = (await admin.Http.GetFromJsonAsync<Info>("/api/toolbar"))!;
        var client = app.NewClient().Http;

        var request = new HttpRequestMessage(HttpMethod.Get, info.Path);
        request.Headers.Add("Origin", "https://site.example");
        var versioned = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, versioned.StatusCode);
        Assert.Equal(Script, await versioned.Content.ReadAsStringAsync());
        Assert.Equal("text/javascript", versioned.Content.Headers.ContentType?.MediaType);
        Assert.Equal("utf-8", versioned.Content.Headers.ContentType?.CharSet);
        Assert.Equal("*", Header(versioned, "Access-Control-Allow-Origin"));
        Assert.Equal("cross-origin", Header(versioned, "Cross-Origin-Resource-Policy"));
        Assert.Equal("nosniff", Header(versioned, "X-Content-Type-Options"));
        Assert.Equal("public, max-age=31536000, immutable", Header(versioned, "Cache-Control"));
        Assert.False(versioned.Headers.Contains("Set-Cookie"));

        var latest = await client.GetAsync("/toolbar/eqlio-toolbar.js");
        Assert.Equal(HttpStatusCode.OK, latest.StatusCode);
        Assert.Equal("public, max-age=3600", Header(latest, "Cache-Control"));
        Assert.Equal("*", Header(latest, "Access-Control-Allow-Origin"));

        var again = new HttpRequestMessage(HttpMethod.Get, info.Path);
        again.Headers.IfNoneMatch.Add(versioned.Headers.ETag!);
        Assert.Equal(HttpStatusCode.NotModified, (await client.SendAsync(again)).StatusCode);

        var old = await client.GetAsync("/toolbar/1.2.2-0000000000/eqlio-toolbar.js");
        Assert.Equal(HttpStatusCode.NotFound, old.StatusCode);
    }

    [Fact]
    public async Task Without_the_built_script_the_info_says_so()
    {
        await using var bare = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?> { ["Toolbar:ScriptPath"] = scriptPath + ".missing" });
        var client = await bare.AdminClientAsync();
        var info = (await client.Http.GetFromJsonAsync<Info>("/api/toolbar"))!;
        Assert.False(info.Available);
        Assert.Null(info.Path);
        Assert.Equal(HttpStatusCode.NotFound, (await client.Http.GetAsync("/toolbar/eqlio-toolbar.js")).StatusCode);
    }

    [Fact]
    public async Task Project_toolbar_settings_default_then_change()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Site {Guid.NewGuid():N}", baseUrl = "https://example.com" });
        var id = (await created.Content.ReadFromJsonAsync<ProjectWithToolbar>())!.Id;

        var shown = (await admin.Http.GetFromJsonAsync<ProjectWithToolbar>($"/api/projects/{id}"))!;
        Assert.Equal("right", shown.Toolbar.Position);
        Assert.Equal("#1d4ed8", shown.Toolbar.Color);
        Assert.Equal("en", shown.Toolbar.Language);
        Assert.Equal(["text", "spacing", "font", "colors", "links", "motion", "guide", "read"], shown.Toolbar.Features);

        var update = await admin.PutAsync($"/api/projects/{id}/toolbar", new
        {
            position = "Left",
            color = "#0F766E",
            language = "tr",
            features = new[] { "read", "text", "read" },
        });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var saved = (await update.Content.ReadFromJsonAsync<ToolbarDto>())!;
        Assert.Equal(("left", "#0f766e", "tr"), (saved.Position, saved.Color, saved.Language));
        Assert.Equal(["text", "read"], saved.Features);

        shown = (await admin.Http.GetFromJsonAsync<ProjectWithToolbar>($"/api/projects/{id}"))!;
        Assert.Equal("left", shown.Toolbar.Position);
        Assert.Equal("#0f766e", shown.Toolbar.Color);
        Assert.Equal(["text", "read"], shown.Toolbar.Features);

        // Editing the project itself leaves the toolbar settings alone.
        var edit = await admin.PutAsync($"/api/projects/{id}", new { name = "Site 2", baseUrl = "https://example.com" });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        Assert.Equal("#0f766e", (await edit.Content.ReadFromJsonAsync<ProjectWithToolbar>())!.Toolbar.Color);
    }

    [Theory]
    [InlineData("color", "#facc15")]
    [InlineData("color", "blue")]
    [InlineData("position", "top")]
    [InlineData("language", "pt")]
    public async Task Invalid_toolbar_settings_are_refused(string field, string value)
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Site {Guid.NewGuid():N}", baseUrl = "https://example.com" });
        var id = (await created.Content.ReadFromJsonAsync<ProjectWithToolbar>())!.Id;

        var body = new Dictionary<string, object> { [field] = value };
        var response = await admin.PutAsync($"/api/projects/{id}/toolbar", body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains($"\"{field}\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task At_least_one_feature_and_only_known_ones()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Site {Guid.NewGuid():N}", baseUrl = "https://example.com" });
        var id = (await created.Content.ReadFromJsonAsync<ProjectWithToolbar>())!.Id;

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"/api/projects/{id}/toolbar", new { features = Array.Empty<string>() })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"/api/projects/{id}/toolbar", new { features = new[] { "zoom" } })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsync($"/api/projects/{Guid.NewGuid()}/toolbar", new { })).StatusCode);
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values)
        : response.Content.Headers.TryGetValues(name, out var content) ? string.Join(",", content)
        : null;

    private sealed record Info(bool Available, string? Version, string? Path, string LatestPath, string? Integrity, int? Bytes);

    private sealed record ToolbarDto(string Position, string Color, string Language, List<string> Features);

    private sealed record ProjectWithToolbar(Guid Id, ToolbarDto Toolbar);
}
