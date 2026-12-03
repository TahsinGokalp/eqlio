using System.Net;
using System.Net.Http.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Rules;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Rules;

[Collection(PostgresCollection.Name)]
public sealed class RuleApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task All_level_a_and_aa_criteria_are_listed_with_their_automation_status()
    {
        var empty = (await admin.Http.GetFromJsonAsync<CriterionList>("/api/wcag/criteria"))!;
        Assert.Equal("2.2", empty.Version);
        Assert.Equal("AA", empty.Level);
        Assert.Null(empty.EngineVersion);
        Assert.Equal(55, empty.Criteria.Count);
        Assert.All(empty.Criteria, c => Assert.Contains(c.Automation, new[] { "automated", "partial", "manual" }));
        Assert.All(empty.Criteria, c => Assert.Empty(c.Rules));

        await StoreCatalogAsync();

        var list = (await admin.Http.GetFromJsonAsync<CriterionList>("/api/wcag/criteria?lang=de"))!;
        Assert.Equal("2.0.0", list.EngineVersion);
        var contrast = Assert.Single(list.Criteria, c => c.Number == "1.4.3");
        Assert.Equal("Kontrast (Minimum)", contrast.Name);
        Assert.Equal("automated", contrast.Automation);
        Assert.Equal(["color-contrast"], contrast.Rules);
        Assert.Equal(["target-size"], Assert.Single(list.Criteria, c => c.Number == "2.5.8").Rules);
        Assert.Equal("manual", Assert.Single(list.Criteria, c => c.Number == "2.4.7").Automation);

        var wcag21 = (await admin.Http.GetFromJsonAsync<CriterionList>("/api/wcag/criteria?version=2.1&level=AA"))!;
        Assert.Equal(50, wcag21.Criteria.Count);
        Assert.DoesNotContain(wcag21.Criteria, c => c.Number == "2.5.8");

        var levelA = (await admin.Http.GetFromJsonAsync<CriterionList>("/api/wcag/criteria?level=A"))!;
        Assert.All(levelA.Criteria, c => Assert.Equal("A", c.Level));

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync("/api/wcag/criteria?version=3.0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync("/api/wcag/criteria?level=B")).StatusCode);
    }

    [Fact]
    public async Task The_latest_rule_catalog_is_listed_with_criteria()
    {
        await StoreCatalogAsync();

        var list = (await admin.Http.GetFromJsonAsync<RuleList>("/api/rules?lang=tr"))!;
        Assert.Equal("2.0.0", list.EngineVersion);
        Assert.Equal(["color-contrast", "region", "target-size"], list.Rules.Select(r => r.Id));
        var contrast = list.Rules[0];
        Assert.Equal("serious", contrast.Impact);
        Assert.Equal(new Criterion("1.4.3", "Kontrast (En Az)", "AA", "2.0"), Assert.Single(contrast.Criteria));
        Assert.True(list.Rules[1].BestPractice);
    }

    [Fact]
    public async Task Rules_and_criteria_need_a_signed_in_user()
    {
        var anonymous = app.NewClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.Http.GetAsync("/api/wcag/criteria")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.Http.GetAsync("/api/rules")).StatusCode);
    }

    private async Task StoreCatalogAsync()
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var old = RuleCatalogBuilder.Build("1.0.0", [new("old", "minor", true, ["best-practice"], "Old", null, null)], DateTimeOffset.UtcNow.AddDays(-1));
        var build = RuleCatalogBuilder.Build("2.0.0",
        [
            new("color-contrast", "serious", true, ["wcag2aa", "wcag143"], "Contrast", null, null),
            new("target-size", "serious", false, ["wcag22aa", "wcag258"], "Target size", null, null),
            new("region", "moderate", true, ["best-practice"], "Region", null, null),
        ], DateTimeOffset.UtcNow);
        await RuleCatalogStore.EnsureAsync(db, old.Catalog);
        await RuleCatalogStore.EnsureAsync(db, build.Catalog);
        // Storing a version again keeps the first copy.
        var again = await RuleCatalogStore.EnsureAsync(db, RuleCatalogBuilder.Build("2.0.0", [], DateTimeOffset.UtcNow).Catalog);
        Assert.Equal(3, again.Count);
    }

    private sealed record Criterion(string Number, string Name, string Level, string Version);

    private sealed record CriterionItem(string Number, string Name, string Level, string Version, string Automation, string? UnderstandingUrl, List<string> Rules);

    private sealed record CriterionList(string Version, string Level, string? EngineVersion, List<CriterionItem> Criteria);

    private sealed record Rule(string Id, string Impact, bool BestPractice, string Help, List<Criterion> Criteria);

    private sealed record RuleList(string? EngineVersion, List<Rule> Rules);
}
