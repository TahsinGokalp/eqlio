using System.Net;
using System.Net.Http.Json;
using Eqlio.Core.Organization;
using Eqlio.Tests.Accounts;

namespace Eqlio.Tests.Organization;

[Collection(PostgresCollection.Name)]
public sealed class AppearanceApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task Default_is_indigo_and_readable_without_signing_in()
    {
        var anonymous = app.NewClient();
        var appearance = await anonymous.Http.GetFromJsonAsync<Appearance>("/api/appearance");
        Assert.Equal(new Appearance("indigo", null), appearance);
    }

    [Fact]
    public async Task A_saved_palette_applies_to_every_session()
    {
        var response = await admin.PutAsync("/api/appearance", new { palette = "Teal", customColor = "#123456" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new Appearance("teal", null), await response.Content.ReadFromJsonAsync<Appearance>());

        var other = app.NewClient();
        Assert.Equal(new Appearance("teal", null), await other.Http.GetFromJsonAsync<Appearance>("/api/appearance"));

        await admin.PutAsync("/api/appearance", new { palette = "custom", customColor = "#7A1FA2" });
        Assert.Equal(new Appearance("custom", "#7a1fa2"), await other.Http.GetFromJsonAsync<Appearance>("/api/appearance"));
    }

    [Theory]
    [InlineData("#ffcc00")]
    [InlineData("#888888")]
    [InlineData("#60a5fa")]
    public async Task A_custom_colour_without_enough_contrast_is_refused_and_not_saved(string color)
    {
        var response = await admin.PutAsync("/api/appearance", new { palette = "custom", customColor = color });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["customColor"], (await response.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors.Keys);
        Assert.Equal(new Appearance("indigo", null), await admin.Http.GetFromJsonAsync<Appearance>("/api/appearance"));
    }

    [Fact]
    public async Task Invalid_values_are_refused()
    {
        var unknown = await admin.PutAsync("/api/appearance", new { palette = "neon" });
        Assert.Equal(["palette"], (await unknown.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors.Keys);

        var missing = await admin.PutAsync("/api/appearance", new { palette = "custom" });
        Assert.Equal(["customColor"], (await missing.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors.Keys);

        var notAColour = await admin.PutAsync("/api/appearance", new { palette = "custom", customColor = "blue" });
        Assert.Equal(["customColor"], (await notAColour.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors.Keys);
    }

    [Fact]
    public async Task Changing_it_needs_a_session()
    {
        var anonymous = app.NewClient();
        await anonymous.StartSessionAsync();
        var response = await anonymous.PutAsync("/api/appearance", new { palette = "blue" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("#3b3fd8", true)]
    [InlineData("#166534", true)]
    [InlineData("#c2410c", true)]
    [InlineData("#15803d", false)]
    [InlineData("#ffffff", false)]
    public void Contrast_is_measured_against_the_light_surfaces(string color, bool usable) =>
        Assert.Equal(usable, AppearanceRules.LowestContrast(color) >= AppearanceRules.MinContrast);

    private sealed record Appearance(string Palette, string? CustomColor);

    private sealed record ValidationProblem(Dictionary<string, string[]> Errors);
}
