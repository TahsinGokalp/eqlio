using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Eqlio.Api.Accounts;
using Eqlio.Api.Teams;
using Eqlio.Core.Accounts;
using Eqlio.Core.Ai.AltText;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Accounts;

/// <summary>Teams limit which projects their members see and what they may do there, on every endpoint.</summary>
[Collection(PostgresCollection.Name)]
public sealed partial class TeamTests(PostgresFixture postgres)
{
    private const string Password = "a long enough password";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    // Endpoints with a route parameter that names nothing of a project; everything else must be found by ProjectScope.
    private static readonly string[] NotAboutAProject =
    [
        "/api/users/{id:guid}",
        "/api/tokens/{id:guid}",
        "/api/ai/providers/{id:guid}",
        "/api/teams/{teamId:guid}",
        "/api/{*path}",
        "/api/rules/",
    ];

    private static readonly HashSet<string> Multipart =
    [
        "POST /api/projects/{id:guid}/audits/{auditId:guid}/criteria/{criterion}/evidence",
        "POST /api/projects/{id:guid}/audits/{auditId:guid}/user-tests/{sessionId:long}/files",
    ];

    [Fact]
    public async Task Every_endpoint_about_a_project_has_its_project_found()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var missing = Endpoints(app)
            .Where(e => RouteParameter().IsMatch(e.Route) && ProjectScope.Of(e.Endpoint) is null
                && !NotAboutAProject.Any(prefix => e.Route.StartsWith(prefix, StringComparison.Ordinal)))
            .Select(e => $"{e.Method} {e.Route}")
            .ToList();
        Assert.True(missing.Count == 0, "Not checked for teams:" + Environment.NewLine + string.Join(Environment.NewLine, missing));
    }

    [Fact]
    public async Task A_member_of_one_team_reaches_no_project_of_another_team_on_any_endpoint()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var owner = await app.AdminClientAsync();
        var teamA = await CreateTeamAsync(owner, "Faculty of Arts");
        var teamB = await CreateTeamAsync(owner, "Faculty of Law");

        // An administrator of the installation's projects in name only would see everything; this is a member who is
        // a manager in team A, so the strongest team role does not reach team B either.
        var (outsider, outsiderId) = await UserAsync(app, owner, "arts@example.org", "member");
        await SetMemberAsync(owner, teamA, outsiderId, "manager");

        var seeded = await SeedProjectAsync(app, owner, "Law site", teamB);

        var failures = new List<string>();
        foreach (var (method, route, endpoint) in Endpoints(app))
        {
            if (ProjectScope.Of(endpoint) is not { } scope)
            {
                continue;
            }

            var first = true;
            var path = RouteParameter().Replace(route, match =>
            {
                var name = match.Groups["name"].Value;
                if (first)
                {
                    first = false;
                    return scope.Kind switch
                    {
                        ScopeKind.Project => seeded.Project.ToString(),
                        ScopeKind.Scan => seeded.Scan.ToString(),
                        ScopeKind.Issue => seeded.Issue.ToString(),
                        ScopeKind.ScanReport => seeded.ScanReport.ToString(),
                        ScopeKind.AuditReport => seeded.AuditReport.ToString(),
                        ScopeKind.ReportShare => seeded.Share.ToString(),
                        ScopeKind.AltText => seeded.AltText.ToString(),
                        ScopeKind.AiReviewFinding => seeded.Finding.ToString(),
                        _ => throw new InvalidOperationException(),
                    };
                }

                return name switch
                {
                    "auditId" => seeded.Audit.ToString(),
                    "pageId" => seeded.Page.ToString(),
                    "issueId" => seeded.Issue.ToString(),
                    _ => match.Groups["constraint"].Value switch
                    {
                        "guid" => Guid.NewGuid().ToString(),
                        "long" or "int" => "1",
                        _ => "1.1.1",
                    },
                };
            });

            var response = Multipart.Contains($"{method} {route}")
                ? await outsider.Http.SendAsync(new HttpRequestMessage(HttpMethod.Post, path)
                {
                    Content = new MultipartFormDataContent(),
                    Headers = { { AccountServices.AntiforgeryHeaderName, outsider.Cookie(AccountServices.RequestTokenCookieName) } },
                })
                : await outsider.SendAsync(new HttpMethod(method), path, method is "GET" or "HEAD" or "DELETE" ? null : new { });
            if (response.StatusCode != HttpStatusCode.NotFound)
            {
                failures.Add($"{(int)response.StatusCode} for {method} {route}");
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));

        // The owner reaches the same resources, so the 404s above came from the team check.
        Assert.Equal(HttpStatusCode.OK, (await owner.Http.GetAsync($"/api/projects/{seeded.Project}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.Http.GetAsync($"/api/scans/{seeded.Scan}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.Http.GetAsync($"/api/issues/{seeded.Issue}")).StatusCode);
    }

    [Fact]
    public async Task Lists_searches_and_bulk_changes_leave_out_other_teams_projects()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var owner = await app.AdminClientAsync();
        var teamA = await CreateTeamAsync(owner, "Arts");
        var teamB = await CreateTeamAsync(owner, "Law");
        var (member, memberId) = await UserAsync(app, owner, "arts@example.org", "member");
        await SetMemberAsync(owner, teamA, memberId, "member");
        var (_, lawyerId) = await UserAsync(app, owner, "law@example.org", "viewer");
        await SetMemberAsync(owner, teamB, lawyerId, "member");

        var own = await SeedProjectAsync(app, owner, "Arts site", teamA);
        var other = await SeedProjectAsync(app, owner, "Law site", teamB);
        var general = await SeedProjectAsync(app, owner, "Main site", null);

        var projects = await member.Http.GetFromJsonAsync<JsonElement>("/api/projects");
        var names = projects.EnumerateArray().Select(p => p.GetProperty("name").GetString()).ToList();
        Assert.Equal(["Arts site", "Main site"], names);
        Assert.Equal("Arts", projects[0].GetProperty("team").GetProperty("name").GetString());
        Assert.Equal("member", projects[0].GetProperty("role").GetString());
        Assert.Equal(JsonValueKind.Null, projects[1].GetProperty("team").ValueKind);

        var scans = await member.Http.GetFromJsonAsync<JsonElement>("/api/scans");
        var scanIds = scans.EnumerateArray().Select(s => s.GetProperty("id").GetGuid()).ToList();
        Assert.Contains(own.Scan, scanIds);
        Assert.Contains(general.Scan, scanIds);
        Assert.DoesNotContain(other.Scan, scanIds);
        Assert.Equal(3, (await owner.Http.GetFromJsonAsync<JsonElement>("/api/scans")).GetArrayLength());

        // A bulk change naming another team's issue treats it as unknown and changes nothing.
        var bulk = await member.PostAsync("/api/issues/status", new { ids = new[] { own.Issue, other.Issue }, status = "fixed" });
        Assert.Equal(HttpStatusCode.BadRequest, bulk.StatusCode);
        Assert.Contains(other.Issue.ToString(), await bulk.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await member.PostAsync("/api/issues/status", new { ids = new[] { own.Issue, general.Issue }, status = "fixed" })).StatusCode);

        // The people issues can be given to: for a team's project only those who may work on it.
        var assignees = await member.Http.GetFromJsonAsync<JsonElement>($"/api/issues/assignees?project={own.Project}");
        var emails = assignees.EnumerateArray().Select(a => a.GetProperty("email").GetString()).ToList();
        Assert.Contains("arts@example.org", emails);
        Assert.DoesNotContain("law@example.org", emails);
        Assert.Equal(HttpStatusCode.NotFound, (await member.Http.GetAsync($"/api/issues/assignees?project={other.Project}")).StatusCode);
        var assignOutsider = await owner.SendAsync(HttpMethod.Patch, $"/api/issues/{own.Issue}", new { assignee = lawyerId });
        Assert.Equal(HttpStatusCode.BadRequest, assignOutsider.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.SendAsync(HttpMethod.Patch, $"/api/issues/{other.Issue}", new { assignee = lawyerId })).StatusCode);

        // The project's issue list of another team is not there, nor its export.
        Assert.Equal(HttpStatusCode.NotFound, (await member.Http.GetAsync($"/api/projects/{other.Project}/issues?q=x")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await member.Http.GetAsync($"/api/projects/{other.Project}/issues/export")).StatusCode);

        // Taking the lawyer out of the team leaves the issue they had unassigned.
        Assert.Equal(HttpStatusCode.OK, (await owner.DeleteAsync($"/api/teams/{teamB}/members/{lawyerId}")).StatusCode);
        var issue = await owner.Http.GetFromJsonAsync<JsonElement>($"/api/issues/{other.Issue}");
        var state = issue.GetProperty("state");
        Assert.Equal(JsonValueKind.Null, state.GetProperty("assignee").ValueKind);
        Assert.Equal("accessRemoved", state.GetProperty("history")[0].GetProperty("cause").GetString());
    }

    [Fact]
    public async Task A_team_viewer_changes_nothing_and_a_team_role_replaces_the_installation_role_inside_the_team()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var owner = await app.AdminClientAsync();
        var team = await CreateTeamAsync(owner, "Library");
        var (viewer, viewerId) = await UserAsync(app, owner, "reader@example.org", "member");
        await SetMemberAsync(owner, team, viewerId, "viewer");
        var (manager, managerId) = await UserAsync(app, owner, "head@example.org", "viewer");
        await SetMemberAsync(owner, team, managerId, "manager");

        var seeded = await SeedProjectAsync(app, owner, "Library site", team);
        var general = await SeedProjectAsync(app, owner, "Main site", null);

        // The installation member is only a viewer in the team: reads everything, changes nothing.
        Assert.Equal(HttpStatusCode.OK, (await viewer.Http.GetAsync($"/api/projects/{seeded.Project}")).StatusCode);
        Assert.Equal("viewer", (await viewer.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{seeded.Project}")).GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.OK, (await viewer.Http.GetAsync($"/api/issues/{seeded.Issue}")).StatusCode);
        foreach (var (method, path, body) in new (HttpMethod, string, object?)[]
                 {
                     (HttpMethod.Post, $"/api/projects/{seeded.Project}/scans", new { }),
                     (HttpMethod.Patch, $"/api/issues/{seeded.Issue}", new { status = "fixed" }),
                     (HttpMethod.Post, $"/api/issues/{seeded.Issue}/comments", new { body = "Hello" }),
                     (HttpMethod.Post, $"/api/projects/{seeded.Project}/audits", new { name = "Audit" }),
                     (HttpMethod.Post, $"/api/scans/{seeded.Scan}/reports", new { lang = "en" }),
                     (HttpMethod.Post, $"/api/scans/{seeded.Scan}/cancel", null),
                     (HttpMethod.Delete, $"/api/reports/{seeded.ScanReport}", null),
                     (HttpMethod.Delete, $"/api/report-shares/{seeded.Share}", null),
                     (HttpMethod.Put, $"/api/alt-text/{seeded.AltText}/review", new { decision = "approved" }),
                     (HttpMethod.Post, $"/api/projects/{seeded.Project}/issues/status", new { status = "fixed" }),
                     (HttpMethod.Put, $"/api/projects/{seeded.Project}", new { name = "Renamed", baseUrl = "https://example.com" }),
                 })
        {
            var response = await viewer.SendAsync(method, path, body);
            Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{method} {path}: {(int)response.StatusCode}");
        }

        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync("/api/issues/status", new { ids = new[] { seeded.Issue }, status = "fixed" })).StatusCode);

        // In a general project the member is still a member.
        Assert.Equal(HttpStatusCode.Created, (await viewer.PostAsync($"/api/projects/{general.Project}/scans", new { })).StatusCode);

        // The installation viewer manages the team's project, but not a general one, nor the team or its place.
        Assert.Equal(HttpStatusCode.OK, (await manager.PutAsync($"/api/projects/{seeded.Project}", new { name = "Library", baseUrl = "https://example.com" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await manager.PostAsync("/api/issues/status", new { ids = new[] { seeded.Issue }, status = "fixed" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.PutAsync($"/api/projects/{seeded.Project}", new { name = "Library", baseUrl = "https://example.com", team = "none" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.PostAsync($"/api/projects/{general.Project}/scans", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.Http.GetAsync("/api/teams")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.PostAsync("/api/projects", new { name = "New", baseUrl = "https://example.org" })).StatusCode);

        // A team member's role is read on each request: as a viewer the manager changes nothing at once.
        await SetMemberAsync(owner, team, managerId, "viewer");
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.PutAsync($"/api/projects/{seeded.Project}", new { name = "Library", baseUrl = "https://example.com" })).StatusCode);
    }

    [Fact]
    public async Task Teams_are_managed_by_administrators_and_a_team_with_projects_is_not_deleted()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var owner = await app.AdminClientAsync();
        var team = await CreateTeamAsync(owner, "Science");
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync("/api/teams", new { name = "science" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsync("/api/teams", new { name = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsync("/api/teams", new { name = "X", singleSignOnRole = "owner" })).StatusCode);

        var created = await owner.PostAsync("/api/projects", new { name = "Lab", baseUrl = "https://lab.example.org", team = team.ToString() });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var project = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsync("/api/projects", new { name = "Lab 2", baseUrl = "https://lab.example.org", team = Guid.NewGuid().ToString() })).StatusCode);

        var refused = await owner.DeleteAsync($"/api/teams/{team}");
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("teamHasProjects", (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        // Leaving out the team keeps it; "none" makes the project general.
        var kept = await owner.PutAsync($"/api/projects/{project}", new { name = "Lab", baseUrl = "https://lab.example.org" });
        Assert.Equal(team, (await kept.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("team").GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync($"/api/projects/{project}", new { name = "Lab", baseUrl = "https://lab.example.org", team = "none" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/teams/{team}")).StatusCode);

        var events = await owner.Http.GetFromJsonAsync<List<SecurityEventDto>>("/api/security-events", Json);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.TeamCreated && e.Detail == "Science");
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.TeamDeleted);
    }

    [Fact]
    public async Task The_overview_shows_each_teams_projects_and_open_issues()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var owner = await app.AdminClientAsync();
        var team = await CreateTeamAsync(owner, "Medicine");
        await SeedProjectAsync(app, owner, "Clinic", team);
        await SeedProjectAsync(app, owner, "Main", null);

        var overview = await owner.Http.GetFromJsonAsync<JsonElement>("/api/teams/overview");
        var row = overview.GetProperty("teams")[0];
        Assert.Equal("Medicine", row.GetProperty("name").GetString());
        Assert.Equal(1, row.GetProperty("projects").GetInt32());
        Assert.Equal(1, row.GetProperty("openIssues").GetProperty("critical").GetInt32());
        Assert.Equal(1, overview.GetProperty("general").GetProperty("projects").GetInt32());

        var (member, _) = await UserAsync(app, owner, "doc@example.org", "member");
        Assert.Equal(HttpStatusCode.Forbidden, (await member.Http.GetAsync("/api/teams/overview")).StatusCode);
    }

    [Fact]
    public async Task Installations_from_before_teams_keep_every_project_general()
    {
        var options = new DbContextOptionsBuilder<EqlioDbContext>().UseNpgsql(postgres.NewDatabase()).Options;
        await using var db = new EqlioDbContext(options);
        var migrator = db.GetService<IMigrator>();
        var migrations = db.Database.GetMigrations().ToList();
        await migrator.MigrateAsync(migrations[migrations.FindIndex(m => m.EndsWith("_Teams", StringComparison.Ordinal)) - 1]);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "Projects" ("Id", "Name", "BaseUrl", "DefaultLanguage", "Settings", "CreatedAt", "UpdatedAt")
            VALUES ('0193b0e0-0000-7000-8000-0000000000a1', 'Old site', 'https://example.com/', 'en', '{{}}', now(), now());
            """);
        await migrator.MigrateAsync();

        var project = await db.Projects.AsNoTracking().SingleAsync();
        Assert.Null(project.TeamId);
        Assert.Empty(await db.Teams.ToListAsync());
    }

    [Fact]
    public async Task Without_teams_every_role_sees_what_it_saw_before()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var owner = await app.AdminClientAsync();
        var seeded = await SeedProjectAsync(app, owner, "Site", null);
        var (viewer, _) = await UserAsync(app, owner, "v@example.org", "viewer");
        var (member, _) = await UserAsync(app, owner, "m@example.org", "member");

        foreach (var client in new[] { viewer, member })
        {
            Assert.Single((await client.Http.GetFromJsonAsync<JsonElement>("/api/projects")).EnumerateArray());
            Assert.Equal(HttpStatusCode.OK, (await client.Http.GetAsync($"/api/scans/{seeded.Scan}")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.Http.GetAsync($"/api/issues/{seeded.Issue}")).StatusCode);
        }

        Assert.Equal("viewer", (await viewer.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{seeded.Project}")).GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync($"/api/projects/{seeded.Project}/scans", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await member.PostAsync($"/api/projects/{seeded.Project}/scans", new { })).StatusCode);
    }

    private sealed record Seeded(Guid Project, Guid Scan, long Page, long Issue, Guid ScanReport, Guid Audit, Guid AuditReport, Guid Share, Guid AltText, long Finding);

    /// <summary>A project with one of everything a route can name: a scan and its page, issue, report, audit, audit report, share, alt text and AI review finding.</summary>
    private static async Task<Seeded> SeedProjectAsync(EqlioApp app, TestClient owner, string name, Guid? team)
    {
        var created = await owner.PostAsync("/api/projects", new { name, baseUrl = "https://example.com/", team = team?.ToString() });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var projectId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var auditId = (await (await owner.PostAsync($"/api/projects/{projectId}/audits", new { name = "Audit" })).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var now = DateTimeOffset.UtcNow;
        var scan = new Scan
        {
            Id = Guid.CreateVersion7(), ProjectId = projectId, Url = "https://example.com/", Status = ScanStatus.Completed, CreatedAt = now, FinishedAt = now,
        };
        db.Scans.Add(scan);
        var page = new ScanPage { ScanId = scan.Id, Url = "https://example.com/", Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
        db.ScanPages.Add(page);
        var issue = new Issue
        {
            ProjectId = projectId, Fingerprint = Guid.NewGuid().ToString("N"), Signature = "sig", RuleId = "image-alt", Kind = ScanIssueKind.Violation,
            Impact = "critical", FirstSeenAt = now, LastSeenAt = now, LastScanId = scan.Id,
        };
        db.Issues.Add(issue);
        var report = new ScanReport { Id = Guid.CreateVersion7(), ScanId = scan.Id, Language = "en", Status = ScanReportStatus.Ready, CreatedAt = now };
        db.ScanReports.Add(report);
        var auditReport = new AuditReport { Id = Guid.CreateVersion7(), AuditId = auditId, Language = "en", Status = ScanReportStatus.Ready, CreatedAt = now };
        db.AuditReports.Add(auditReport);
        await db.SaveChangesAsync();

        db.ScanIssues.Add(new ScanIssue
        {
            ScanId = scan.Id, PageId = page.Id, IssueId = issue.Id, RuleId = "image-alt", Impact = "critical", Help = "Images must have alternative text",
            Viewports = ["desktop"], Selector = "img", Html = "<img>",
        });
        var share = new ReportShare
        {
            Id = Guid.CreateVersion7(), ProjectId = projectId, ScanReportId = report.Id, Hash = Guid.NewGuid().ToString("N"), CreatedAt = now,
            ExpiresAt = now.AddDays(1),
        };
        db.ReportShares.Add(share);
        var altText = new AltTextSuggestion
        {
            Id = Guid.CreateVersion7(), ScanId = scan.Id, PageId = page.Id, Selector = "img", Kind = "img", CreatedAt = now, UpdatedAt = now,
        };
        db.AltTextSuggestions.Add(altText);
        var run = new Eqlio.Core.Ai.Review.AiReviewRun { Id = Guid.CreateVersion7(), ScanId = scan.Id, CreatedAt = now, UpdatedAt = now };
        db.AiReviewRuns.Add(run);
        var finding = new Eqlio.Core.Ai.Review.AiReviewFinding
        {
            RunId = run.Id, ScanId = scan.Id, PageId = page.Id, Excerpt = "Read more", Problem = "Vague.", CreatedAt = now,
        };
        db.AiReviewFindings.Add(finding);
        await db.SaveChangesAsync();
        return new Seeded(projectId, scan.Id, page.Id, issue.Id, report.Id, auditId, auditReport.Id, share.Id, altText.Id, finding.Id);
    }

    private static async Task<Guid> CreateTeamAsync(TestClient owner, string name)
    {
        var response = await owner.PostAsync("/api/teams", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task SetMemberAsync(TestClient owner, Guid team, Guid user, string role) =>
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync($"/api/teams/{team}/members/{user}", new { role })).StatusCode);

    private static async Task<(TestClient Client, Guid Id)> UserAsync(EqlioApp app, TestClient owner, string email, string role)
    {
        var invited = await owner.PostAsync("/api/users", new { email, role });
        Assert.Equal(HttpStatusCode.Created, invited.StatusCode);
        var invitation = (await invited.Content.ReadFromJsonAsync<InvitationDto>(Json))!;
        var client = app.NewClient();
        await client.StartSessionAsync();
        var secret = invitation.Link![(invitation.Link.IndexOf('#') + 1)..];
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/invitations/accept", new { token = secret, password = Password })).StatusCode);
        return (client, invitation.User.Id);
    }

    private static List<(string Method, string Route, Endpoint Endpoint)> Endpoints(EqlioApp app) =>
        app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.StartsWith("/api", StringComparison.Ordinal) == true
                && endpoint.Metadata.GetMetadata<IAuthorizeData>() is not null
                && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null
                && endpoint.Metadata.GetMetadata<IHttpMethodMetadata>() is not null)
            .SelectMany(endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods
                .Select(method => (method, endpoint.RoutePattern.RawText!, (Endpoint)endpoint)))
            .Where(entry => entry.Item2 != "/api/auth/logout" && entry.Item2 != "/api/auth/password")
            .OrderBy(entry => entry.Item2, StringComparer.Ordinal)
            .ToList();

    [GeneratedRegex(@"\{\*?(?<name>\w+)(?::(?<constraint>\w+))?\}")]
    private static partial Regex RouteParameter();
}
