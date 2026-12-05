using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Eqlio.Tests.Accounts;

namespace Eqlio.Tests.Organization;

[Collection(PostgresCollection.Name)]
public sealed class ReportBrandingApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    private sealed record Logo(string File, string ContentType, string AltText);

    private sealed record Branding(string? OrganisationName, Logo? Logo, string Color);

    private sealed record ValidationProblem(Dictionary<string, string[]> Errors);

    [Fact]
    public async Task Nothing_is_set_at_first_and_the_colour_follows_the_theme()
    {
        Assert.Equal(new Branding(null, null, "#3b3fd8"), await admin.Http.GetFromJsonAsync<Branding>("/api/report-branding"));

        await admin.PutAsync("/api/appearance", new { palette = "green" });
        Assert.Equal("#166534", (await admin.Http.GetFromJsonAsync<Branding>("/api/report-branding"))!.Color);
    }

    [Fact]
    public async Task The_name_and_logo_are_saved_and_the_alt_text_can_change_without_uploading_again()
    {
        var named = await admin.PutAsync("/api/report-branding", new { organisationName = "  Example Agency  " });
        Assert.Equal(HttpStatusCode.OK, named.StatusCode);
        Assert.Equal("Example Agency", (await named.Content.ReadFromJsonAsync<Branding>())!.OrganisationName);

        var png = "data:image/png;base64," + Convert.ToBase64String(ReportBrandingTests.TinyPng);
        var uploaded = await admin.PutAsync("/api/report-branding/logo", new { file = png, altText = "Example Agency" });
        Assert.Equal(HttpStatusCode.OK, uploaded.StatusCode);
        Assert.Equal(new Logo(png, "image/png", "Example Agency"), await uploaded.Content.ReadFromJsonAsync<Logo>());

        var renamed = await admin.PutAsync("/api/report-branding/logo", new { altText = "Example Agency logo" });
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        var branding = await admin.Http.GetFromJsonAsync<Branding>("/api/report-branding");
        Assert.Equal(new Logo(png, "image/png", "Example Agency logo"), branding!.Logo);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync("/api/report-branding/logo")).StatusCode);
        Assert.Null((await admin.Http.GetFromJsonAsync<Branding>("/api/report-branding"))!.Logo);

        await admin.PutAsync("/api/report-branding", new { organisationName = "" });
        Assert.Null((await admin.Http.GetFromJsonAsync<Branding>("/api/report-branding"))!.OrganisationName);
    }

    [Fact]
    public async Task An_svg_with_a_script_is_stored_without_it()
    {
        var response = await admin.PutAsync("/api/report-branding/logo", new { file = ReportBrandingTests.SvgDataUri(ReportBrandingTests.HostileSvg), altText = "Example Agency" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var logo = await response.Content.ReadFromJsonAsync<Logo>();
        Assert.Equal("image/svg+xml", logo!.ContentType);
        var svg = Encoding.UTF8.GetString(Convert.FromBase64String(logo.File["data:image/svg+xml;base64,".Length..]));
        Assert.DoesNotContain("<script", svg, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("alert(", svg, StringComparison.Ordinal);
        Assert.Contains("viewBox", svg, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Invalid_logos_are_refused_and_not_saved()
    {
        async Task<string[]> Errors(object body)
        {
            var response = await admin.PutAsync("/api/report-branding/logo", body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            return [.. (await response.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors.Keys.Order()];
        }

        var png = "data:image/png;base64," + Convert.ToBase64String(ReportBrandingTests.TinyPng);
        Assert.Equal(["altText"], await Errors(new { file = png }));
        Assert.Equal(["altText"], await Errors(new { file = png, altText = new string('a', 201) }));
        Assert.Equal(["file"], await Errors(new { altText = "No file yet" }));
        Assert.Equal(["file"], await Errors(new { file = "data:image/gif;base64,R0lGODlh", altText = "Logo" }));
        Assert.Equal(["file"], await Errors(new { file = ReportBrandingTests.SvgDataUri("<html>nope</html>"), altText = "Logo" }));
        Assert.Null((await admin.Http.GetFromJsonAsync<Branding>("/api/report-branding"))!.Logo);

        var name = await admin.PutAsync("/api/report-branding", new { organisationName = new string('a', 201) });
        Assert.Equal(HttpStatusCode.BadRequest, name.StatusCode);
    }

    [Fact]
    public async Task A_project_can_have_its_own_logo()
    {
        var created = await admin.PostAsync("/api/projects", new { name = "Portal", baseUrl = "https://example.org/" });
        var projectId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{projectId}/report-logo")).StatusCode);
        var svg = ReportBrandingTests.SvgDataUri("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><rect width="10" height="10"/></svg>""");
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/projects/{projectId}/report-logo", new { file = svg, altText = "Portal" })).StatusCode);
        var logo = await admin.Http.GetFromJsonAsync<Logo>($"/api/projects/{projectId}/report-logo");
        Assert.Equal("Portal", logo!.AltText);
        // The installation's logo is not touched.
        Assert.Null((await admin.Http.GetFromJsonAsync<Branding>("/api/report-branding"))!.Logo);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsync($"/api/projects/{Guid.NewGuid()}/report-logo", new { file = svg, altText = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{projectId}/report-logo")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{projectId}/report-logo")).StatusCode);
    }

    [Fact]
    public async Task Changing_it_needs_a_session()
    {
        var anonymous = app.NewClient();
        await anonymous.StartSessionAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.Http.GetAsync("/api/report-branding")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PutAsync("/api/report-branding", new { organisationName = "x" })).StatusCode);
    }
}
