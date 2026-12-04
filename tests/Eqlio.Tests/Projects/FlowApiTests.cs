using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Flows;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Projects;

/// <summary>User flows through the API: steps checked, secrets stored encrypted and never sent back, flows run as scans.</summary>
[Collection(PostgresCollection.Name)]
public sealed class FlowApiTests(PostgresFixture postgres)
{
    private const string Password = "flow-pa55-7e21";
    private const string Pin = "pin-0c94";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly object[] SignInSteps =
    [
        new { action = "goto", url = "/login" },
        new { action = "fill", target = new { label = "Email" }, text = "tester@example.org" },
        new { action = "fill", target = new { label = "Password" }, secret = "password" },
        new { action = "click", target = new { role = "button", name = "Sign in" } },
    ];

    [Fact]
    public async Task A_flow_is_stored_with_its_secrets_encrypted_and_only_their_names_come_back()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var project = await CreateProjectAsync(admin);

        var created = await admin.PostAsync($"/api/projects/{project}/flows", new
        {
            name = " Sign in ",
            kind = "signIn",
            steps = SignInSteps,
            secrets = new[] { new { name = "password", value = Password }, new { name = "pin", value = Pin } },
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadAsStringAsync();
        var flow = JsonSerializer.Deserialize<JsonElement>(body);
        var id = flow.GetProperty("id").GetGuid();
        Assert.Equal("Sign in", flow.GetProperty("name").GetString());
        Assert.Equal("signIn", flow.GetProperty("kind").GetString());
        Assert.Equal(["password", "pin"], flow.GetProperty("secretNames").EnumerateArray().Select(name => name.GetString()));
        Assert.Equal("https://portal.example.org", flow.GetProperty("secretsOrigin").GetString());
        Assert.True(flow.GetProperty("secretsOriginMatches").GetBoolean());
        Assert.Equal("button", flow.GetProperty("steps")[3].GetProperty("target").GetProperty("role").GetString());
        Assert.Equal(JsonValueKind.Null, flow.GetProperty("lastRun").ValueKind);

        var answers = new List<string>
        {
            body,
            await admin.Http.GetStringAsync($"/api/projects/{project}/flows"),
            await admin.Http.GetStringAsync($"/api/projects/{project}/flows/{id}"),
            await admin.Http.GetStringAsync($"/api/projects/{project}"),
        };
        AssertNoSecret(answers);

        // The database holds the values encrypted, with the key ring the worker shares.
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var raw = await db.Database.SqlQueryRaw<string>("""SELECT row_to_json(f)::text AS "Value" FROM "UserFlows" f""").ToListAsync();
            Assert.Single(raw);
            AssertNoSecret(raw);
            var stored = await db.UserFlows.AsNoTracking().FirstAsync(f => f.Id == id);
            var values = scope.ServiceProvider.GetRequiredService<SiteCredentialProtector>().TryUnprotectFlow(stored.SecretsCipher!)!;
            Assert.Equal(Password, values.Values["password"]);
            Assert.Equal(Pin, values.Values["pin"]);
        }

        // A value left out keeps the stored one; a secret not listed is removed.
        var kept = await admin.PutAsync($"/api/projects/{project}/flows/{id}", new
        {
            name = "Sign in",
            kind = "signIn",
            steps = SignInSteps,
            secrets = new[] { new { name = "password", value = (string?)null } },
        });
        Assert.Equal(HttpStatusCode.OK, kept.StatusCode);
        AssertNoSecret([await kept.Content.ReadAsStringAsync()]);
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var stored = await db.UserFlows.AsNoTracking().FirstAsync(f => f.Id == id);
            Assert.Equal(["password"], stored.SecretNames);
            var values = scope.ServiceProvider.GetRequiredService<SiteCredentialProtector>().TryUnprotectFlow(stored.SecretsCipher!)!;
            Assert.Equal(Password, Assert.Single(values.Values).Value);
        }

        // After the home address moves to another site, a kept value is refused: it was only for the old site.
        var moved = await admin.PutAsync($"/api/projects/{project}", new { name = "Portal", baseUrl = "https://other.example.net/" });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        var shown = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/flows/{id}");
        Assert.False(shown.GetProperty("secretsOriginMatches").GetBoolean());
        var keepAfterMove = await admin.PutAsync($"/api/projects/{project}/flows/{id}", new
        {
            name = "Sign in", kind = "signIn", steps = SignInSteps, secrets = new[] { new { name = "password", value = (string?)null } },
        });
        await AssertErrorAsync(keepAfterMove, "secrets[0].value");

        AssertNoSecret(app.Logs);
    }

    [Fact]
    public async Task Steps_are_checked_and_a_project_has_one_sign_in_flow()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var project = await CreateProjectAsync(admin);

        var invalid = await admin.PostAsync($"/api/projects/{project}/flows", new
        {
            name = "",
            kind = "macro",
            steps = new object[]
            {
                new { action = "click", target = new { css = "a" } },
                new { action = "eval", url = "javascript:alert(1)" },
                new { action = "fill", target = new { label = "PIN" }, secret = "pin" },
            },
            secrets = new[] { new { name = "1bad", value = "x" } },
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var errors = (await invalid.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").EnumerateObject().Select(e => e.Name).ToList();
        Assert.Contains("name", errors);
        Assert.Contains("kind", errors);
        Assert.Contains("steps[0].action", errors);
        Assert.Contains("steps[1].action", errors);
        Assert.Contains("steps[2].secret", errors);
        Assert.Contains("secrets[0].name", errors);

        var first = await admin.PostAsync($"/api/projects/{project}/flows", new
        {
            name = "Sign in", kind = "signIn", steps = SignInSteps, secrets = new[] { new { name = "password", value = Password } },
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var second = await admin.PostAsync($"/api/projects/{project}/flows", new
        {
            name = "Sign in again", kind = "signIn", steps = SignInSteps, secrets = new[] { new { name = "password", value = Password } },
        });
        await AssertErrorAsync(second, "kind");

        var journey = await admin.PostAsync($"/api/projects/{project}/flows", new
        {
            name = "Apply",
            kind = "journey",
            steps = new object[] { new { action = "goto", url = "/apply" }, new { action = "scan", state = "Form" } },
            secrets = Array.Empty<object>(),
        });
        Assert.Equal(HttpStatusCode.Created, journey.StatusCode);

        // The sign-in flow is listed first.
        var list = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/flows");
        Assert.Equal(["signIn", "journey"], list.EnumerateArray().Select(flow => flow.GetProperty("kind").GetString()));

        // Another project's flow is not reachable through this one.
        var other = await CreateProjectAsync(admin, "Other", "https://other.example.org/");
        var journeyId = (await journey.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{other}/flows/{journeyId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/projects/{other}/flows/{journeyId}")).StatusCode);
    }

    [Fact]
    public async Task A_flow_runs_as_a_scan_of_its_own_and_the_scan_shows_its_steps()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var project = await CreateProjectAsync(admin);
        var created = await admin.PostAsync($"/api/projects/{project}/flows", new
        {
            name = "Apply",
            kind = "journey",
            steps = new object[] { new { action = "goto", url = "/apply" }, new { action = "scan", state = "Form" } },
            secrets = Array.Empty<object>(),
        });
        var flowId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var run = await admin.PostAsync($"/api/projects/{project}/flows/{flowId}/run", null);
        Assert.Equal(HttpStatusCode.Created, run.StatusCode);
        var summary = await run.Content.ReadFromJsonAsync<JsonElement>();
        var scanId = summary.GetProperty("id").GetGuid();
        Assert.Equal("flow", summary.GetProperty("mode").GetString());
        Assert.Equal("https://portal.example.org/apply", summary.GetProperty("url").GetString());
        Assert.Equal(flowId, summary.GetProperty("flowId").GetGuid());
        Assert.Equal("Apply", summary.GetProperty("flowName").GetString());

        // As the worker leaves it: a failed step with its reason and a screenshot.
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            await db.Scans.Where(scan => scan.Id == scanId).ExecuteUpdateAsync(set => set
                .SetProperty(scan => scan.Status, ScanStatus.Failed)
                .SetProperty(scan => scan.Problem, ScanProblem.Of(ScanProblemCode.FlowStepFailed, ("flow", "Apply"), ("step", 1), ("action", "goto")))
                .SetProperty(scan => scan.FlowSteps, new List<FlowStepResult>
                {
                    new(UserFlowKind.Journey, 0, FlowAction.Goto, "/apply", FlowStepStatus.Failed, "https://portal.example.org/apply", 120,
                        ScanProblem.Of(ScanProblemCode.HttpStatus, ("status", 404)), "scans/none/flow/0.webp"),
                    new(UserFlowKind.Journey, 1, FlowAction.Scan, "Form", FlowStepStatus.NotRun),
                }));
        }

        var detail = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/scans/{scanId}");
        var steps = detail.GetProperty("flowSteps");
        Assert.Equal(2, steps.GetArrayLength());
        Assert.Equal("failed", steps[0].GetProperty("status").GetString());
        Assert.Equal("journey", steps[0].GetProperty("flow").GetString());
        Assert.Equal("httpStatus", steps[0].GetProperty("problem").GetProperty("code").GetString());
        Assert.True(steps[0].GetProperty("hasScreenshot").GetBoolean());
        Assert.Equal("notRun", steps[1].GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/scans/{scanId}/flow-steps/5/screenshot")).StatusCode);

        var flow = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/flows/{flowId}");
        Assert.Equal(scanId, flow.GetProperty("lastRun").GetProperty("scanId").GetGuid());
        Assert.Equal("failed", flow.GetProperty("lastRun").GetProperty("status").GetString());

        // A journey's scan is not a site scan: the scan endpoint does not take its mode, and the scan stays when the flow goes.
        var refused = await admin.PostAsync($"/api/projects/{project}/scans", new { mode = "flow" });
        await AssertErrorAsync(refused, "mode");
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{project}/flows/{flowId}")).StatusCode);
        var kept = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/scans/{scanId}");
        Assert.Equal(JsonValueKind.Null, kept.GetProperty("summary").GetProperty("flowId").ValueKind);
        Assert.Equal("Apply", kept.GetProperty("summary").GetProperty("flowName").GetString());
    }

    private static async Task<Guid> CreateProjectAsync(TestClient admin, string name = "Portal", string baseUrl = "https://portal.example.org/")
    {
        var created = await admin.PostAsync("/api/projects", new { name, baseUrl });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task AssertErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(field, problem.GetProperty("errors").EnumerateObject().Select(error => error.Name));
    }

    private static void AssertNoSecret(IEnumerable<string> texts)
    {
        foreach (var text in texts)
        {
            foreach (var secret in new[] { Password, Pin })
            {
                Assert.False(text.Contains(secret, StringComparison.Ordinal), $"Holds a secret: {text}");
            }
        }
    }
}
