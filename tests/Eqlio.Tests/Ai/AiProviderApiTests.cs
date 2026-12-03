using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Ai;

[Collection(PostgresCollection.Name)]
public sealed class AiProviderApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string OpenAiKey = "sk-test-openai-7f3a9c1e5b2d";
    private const string AnthropicKey = "sk-ant-test-4e8b0d6a2c9f";

    private readonly FakeAiProvider fake = new();
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?> { ["Ai:RetryDelay"] = "00:00:00.010" })
        {
            TestServices = services => services
                .AddHttpClient(AiService.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(fake.Handler),
        };
        admin = await app.AdminClientAsync();
        fake.Keys["openai.test"] = OpenAiKey;
        fake.Keys["anthropic.test"] = AnthropicKey;
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task Without_providers_everything_works_and_nothing_is_sent()
    {
        var settings = await GetAsync("/api/ai");
        Assert.False(settings["enabled"]!.GetValue<bool>());
        Assert.Empty(settings["providers"]!.AsArray());
        Assert.All(settings["tasks"]!.AsArray(), task => Assert.Null(task!["providerId"]));

        var status = await GetAsync("/api/ai/status");
        Assert.False(status["enabled"]!.GetValue<bool>());
        Assert.False(status["tasks"]!["explain"]!.GetValue<bool>());
        Assert.False(status["tasks"]!["fix"]!.GetValue<bool>());

        Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync("/api/projects")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync("/api/scans")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync("/api/ai/usage")).StatusCode);

        await using var scope = app.Services.CreateAsyncScope();
        var ai = scope.ServiceProvider.GetRequiredService<AiService>();
        Assert.Empty(await ai.EnabledTasksAsync(CancellationToken.None));
        var refused = await Assert.ThrowsAsync<AiNotConfiguredException>(() => ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None));
        Assert.Equal(AiTask.Explain, refused.Task);

        Assert.Empty(fake.Requests);
    }

    [Fact]
    public async Task Each_task_uses_the_model_chosen_for_it_on_its_own_provider()
    {
        var openAi = await CreateAsync(new { name = "Local", kind = "openAiCompatible", baseUrl = "http://openai.test/v1/", apiKey = OpenAiKey });
        var anthropic = await CreateAsync(new { name = "Cloud", kind = "anthropic", baseUrl = "http://anthropic.test", apiKey = AnthropicKey });
        Assert.Equal("http://openai.test/v1", openAi["baseUrl"]!.GetValue<string>());

        var saved = await SetTasksAsync(new
        {
            explain = new { providerId = Id(openAi), model = "small-model" },
            fix = new { providerId = Id(anthropic), model = "large-model" },
        });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Empty(fake.Requests);

        var status = await GetAsync("/api/ai/status");
        Assert.True(status["enabled"]!.GetValue<bool>());
        Assert.True(status["tasks"]!["explain"]!.GetValue<bool>());
        Assert.True(status["tasks"]!["fix"]!.GetValue<bool>());

        await using var scope = app.Services.CreateAsyncScope();
        var ai = scope.ServiceProvider.GetRequiredService<AiService>();

        var explained = await ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None);
        Assert.Equal("openai:small-model", explained.Text);
        Assert.Equal((13, 5), (explained.InputTokens, explained.OutputTokens));
        var toOpenAi = Assert.Single(fake.Requests);
        Assert.Equal("http://openai.test/v1/chat/completions", toOpenAi.Uri.ToString());
        Assert.Equal($"Bearer {OpenAiKey}", toOpenAi.Headers["authorization"]);
        Assert.Equal("system", toOpenAi.Body!["messages"]![0]!["role"]!.GetValue<string>());
        Assert.Equal("Explain things.", toOpenAi.Body!["messages"]![0]!["content"]!.GetValue<string>());
        Assert.Equal(200, toOpenAi.Body!["max_tokens"]!.GetValue<int>());

        var fixedUp = await ai.CompleteAsync(AiTask.Fix, Prompt(), CancellationToken.None);
        Assert.Equal("anthropic:large-model", fixedUp.Text);
        Assert.Equal((11, 7), (fixedUp.InputTokens, fixedUp.OutputTokens));
        var toAnthropic = fake.Requests.Last();
        Assert.Equal("http://anthropic.test/v1/messages", toAnthropic.Uri.ToString());
        Assert.Equal(AnthropicKey, toAnthropic.Headers["x-api-key"]);
        Assert.Equal("2023-06-01", toAnthropic.Headers["anthropic-version"]);
        Assert.False(toAnthropic.Headers.ContainsKey("authorization"));
        Assert.Equal("Explain things.", toAnthropic.Body!["system"]!.GetValue<string>());
        Assert.Equal("user", toAnthropic.Body!["messages"]![0]!["role"]!.GetValue<string>());

        // Switching a task to the other provider takes effect at once.
        await SetTasksAsync(new { explain = new { providerId = Id(anthropic), model = "other-model" } });
        Assert.Equal("anthropic:other-model", (await ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None)).Text);
        await Assert.ThrowsAsync<AiNotConfiguredException>(() => ai.CompleteAsync(AiTask.Fix, Prompt(), CancellationToken.None));

        var usage = await GetAsync("/api/ai/usage");
        var totals = usage["totals"]!.AsArray();
        Assert.Equal(3, totals.Count);
        var local = Assert.Single(totals, t => t!["providerName"]!.GetValue<string>() == "Local")!;
        Assert.Equal("explain", local["task"]!.GetValue<string>());
        Assert.Equal("small-model", local["model"]!.GetValue<string>());
        Assert.Equal(1, local["requests"]!.GetValue<int>());
        Assert.Equal(13, local["inputTokens"]!.GetValue<long>());
        Assert.Equal(5, local["outputTokens"]!.GetValue<long>());
        Assert.Equal(3, usage["recent"]!.AsArray().Count);
    }

    [Fact]
    public async Task Api_keys_are_encrypted_and_never_shown_or_logged()
    {
        var created = await admin.PostAsync("/api/ai/providers", new { name = "Local", kind = "openAiCompatible", baseUrl = "http://openai.test/v1", apiKey = OpenAiKey });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var createdText = await created.Content.ReadAsStringAsync();
        Assert.DoesNotContain(OpenAiKey, createdText);
        var provider = JsonNode.Parse(createdText)!;
        Assert.True(provider["hasApiKey"]!.GetValue<bool>());
        Assert.False(provider["apiKeyUnreadable"]!.GetValue<bool>());
        Assert.Null(provider["apiKey"]);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var stored = await db.AiProviders.AsNoTracking().SingleAsync();
            Assert.NotNull(stored.ApiKeyCipher);
            Assert.DoesNotContain(OpenAiKey, stored.ApiKeyCipher);
            Assert.DoesNotContain("openai", stored.ApiKeyCipher, StringComparison.OrdinalIgnoreCase);

            // Nor anywhere else in the table, read as text.
            var row = await db.Database.SqlQueryRaw<string>("""SELECT row_to_json(p)::text AS "Value" FROM "AiProviders" p""").SingleAsync();
            Assert.DoesNotContain(OpenAiKey, row);
        }

        await SetTasksAsync(new { explain = new { providerId = Id(provider), model = "m" } });
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var ai = scope.ServiceProvider.GetRequiredService<AiService>();
            await ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None);

            // A wrong key: the provider repeats it in its error, which must not reach the usage record or the log.
            fake.Keys["openai.test"] = "a-different-key";
            var failure = await Assert.ThrowsAsync<AiRequestFailedException>(() => ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None));
            Assert.DoesNotContain(OpenAiKey, failure.Message);
            Assert.Contains("[hidden]", failure.Message);
        }

        var test = await admin.PostAsync($"/api/ai/providers/{Id(provider)}/test", new { model = "m" });
        Assert.DoesNotContain(OpenAiKey, await test.Content.ReadAsStringAsync());

        foreach (var path in new[] { "/api/ai", "/api/ai/usage", "/api/ai/status" })
        {
            Assert.DoesNotContain(OpenAiKey, await admin.Http.GetStringAsync(path));
        }

        // Updating without a key keeps it; an empty key removes it.
        var kept = await admin.PutAsync($"/api/ai/providers/{Id(provider)}", new { name = "Local 2", kind = "openAiCompatible", baseUrl = "http://openai.test/v1" });
        var keptText = await kept.Content.ReadAsStringAsync();
        Assert.DoesNotContain(OpenAiKey, keptText);
        Assert.True(JsonNode.Parse(keptText)!["hasApiKey"]!.GetValue<bool>());

        // The stored key is never sent to another address or provider type: moving the provider needs the key again.
        foreach (var moved in new object[]
        {
            new { name = "Local 2", kind = "openAiCompatible", baseUrl = "http://attacker.test/v1" },
            new { name = "Local 2", kind = "anthropic", baseUrl = "http://openai.test/v1" },
        })
        {
            var refused = await admin.PutAsync($"/api/ai/providers/{Id(provider)}", moved);
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Contains("Enter the key again", await refused.Content.ReadAsStringAsync());
        }

        var replaced = await admin.PutAsync($"/api/ai/providers/{Id(provider)}", new { name = "Local 2", kind = "openAiCompatible", baseUrl = "http://other.test/v1", apiKey = "another-key" });
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        var back = await admin.PutAsync($"/api/ai/providers/{Id(provider)}", new { name = "Local 2", kind = "openAiCompatible", baseUrl = "http://openai.test/v1", apiKey = OpenAiKey });
        Assert.Equal(HttpStatusCode.OK, back.StatusCode);

        var removed =await admin.PutAsync($"/api/ai/providers/{Id(provider)}", new { name = "Local 2", kind = "openAiCompatible", baseUrl = "http://openai.test/v1", apiKey = "" });
        Assert.False((await removed.Content.ReadFromJsonAsync<JsonNode>())!["hasApiKey"]!.GetValue<bool>());

        Assert.Contains(app.Logs, line => line.Contains("Incorrect API key provided", StringComparison.Ordinal));
        Assert.DoesNotContain(app.Logs, line => line.Contains(OpenAiKey, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Passing_failures_are_retried_and_lasting_ones_are_not()
    {
        var provider = await CreateAsync(new { name = "Local", kind = "openAiCompatible", baseUrl = "http://local.test/v1", maxRetries = 2 });
        await SetTasksAsync(new { explain = new { providerId = Id(provider), model = "m" } });
        await using var scope = app.Services.CreateAsyncScope();
        var ai = scope.ServiceProvider.GetRequiredService<AiService>();

        fake.Failures.Enqueue(HttpStatusCode.ServiceUnavailable);
        fake.Failures.Enqueue(HttpStatusCode.TooManyRequests);
        Assert.Equal("openai:m", (await ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None)).Text);
        Assert.Equal(3, fake.Requests.Count);

        for (var i = 0; i < 3; i++)
        {
            fake.Failures.Enqueue(HttpStatusCode.BadGateway);
        }

        var exhausted = await Assert.ThrowsAsync<AiRequestFailedException>(() => ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None));
        Assert.Contains("HTTP 502", exhausted.Message);
        Assert.Equal(6, fake.Requests.Count);

        fake.Failures.Enqueue(HttpStatusCode.BadRequest);
        await Assert.ThrowsAsync<AiRequestFailedException>(() => ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None));
        Assert.Equal(7, fake.Requests.Count);

        var recent = (await GetAsync("/api/ai/usage"))["recent"]!.AsArray();
        Assert.Equal([1, 3, 3], recent.Select(r => r!["attempts"]!.GetValue<int>()));
        Assert.Equal([false, false, true], recent.Select(r => r!["succeeded"]!.GetValue<bool>()));
    }

    [Fact]
    public async Task Reasoning_models_get_their_answer_length_limit_under_the_name_they_take()
    {
        fake.RefuseMaxTokens["reasoning-model"] = true;
        var compatible = await CreateAsync(new { name = "Gateway", kind = "openAiCompatible", baseUrl = "http://gateway.test/v1", maxRetries = 0 });
        await SetTasksAsync(new { explain = new { providerId = Id(compatible), model = "reasoning-model" } });
        await using var scope = app.Services.CreateAsyncScope();
        var ai = scope.ServiceProvider.GetRequiredService<AiService>();

        // Refused once with max_tokens, then asked again with max_completion_tokens.
        Assert.Equal("openai:reasoning-model", (await ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None)).Text);
        var tries = fake.Requests.ToArray();
        Assert.Equal(2, tries.Length);
        Assert.Equal(200, tries[0].Body!["max_tokens"]!.GetValue<int>());
        Assert.Null(tries[1].Body!["max_tokens"]);
        Assert.Equal(200, tries[1].Body!["max_completion_tokens"]!.GetValue<int>());
        var usage = Assert.Single((await GetAsync("/api/ai/usage"))["recent"]!.AsArray())!;
        Assert.True(usage["succeeded"]!.GetValue<bool>());

        // The model's choice is remembered, for streamed answers too.
        var pieces = new List<string>();
        var streamed = await ai.StreamAsync(AiTask.Explain, Prompt(), piece => { pieces.Add(piece); return Task.CompletedTask; }, CancellationToken.None);
        Assert.Equal("openai:reasoning-model", streamed.Text);
        Assert.Equal("openai:reasoning-model", string.Concat(pieces));
        Assert.Equal(3, fake.Requests.Count);
        Assert.Equal(200, fake.Requests.Last().Body!["max_completion_tokens"]!.GetValue<int>());

        // Other models on the same server keep max_tokens.
        await SetTasksAsync(new { explain = new { providerId = Id(compatible), model = "plain-model" } });
        await ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None);
        Assert.Equal(200, fake.Requests.Last().Body!["max_tokens"]!.GetValue<int>());

        // A streamed answer is asked again as well when it is refused before it starts.
        fake.RefuseMaxTokens["other-reasoning-model"] = true;
        await SetTasksAsync(new { explain = new { providerId = Id(compatible), model = "other-reasoning-model" } });
        pieces.Clear();
        await ai.StreamAsync(AiTask.Explain, Prompt(), piece => { pieces.Add(piece); return Task.CompletedTask; }, CancellationToken.None);
        Assert.Equal("openai:other-reasoning-model", string.Concat(pieces));
        Assert.Equal(6, fake.Requests.Count);

        // OpenAI's own API is sent max_completion_tokens from the start.
        var openAi = await CreateAsync(new { name = "OpenAI", kind = "openAiCompatible", baseUrl = "https://api.openai.com/v1", apiKey = OpenAiKey });
        await SetTasksAsync(new { explain = new { providerId = Id(openAi), model = "reasoning-model-2" } });
        fake.RefuseMaxTokens["reasoning-model-2"] = true;
        Assert.Equal("openai:reasoning-model-2", (await ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None)).Text);
        Assert.Equal(7, fake.Requests.Count);
        Assert.Equal("https://api.openai.com/v1/chat/completions", fake.Requests.Last().Uri.ToString());
        Assert.Null(fake.Requests.Last().Body!["max_tokens"]);
        Assert.Equal(200, fake.Requests.Last().Body!["max_completion_tokens"]!.GetValue<int>());
    }

    [Fact]
    public async Task A_slow_provider_times_out()
    {
        var provider = await CreateAsync(new { name = "Slow", kind = "openAiCompatible", baseUrl = "http://slow.test/v1", maxRetries = 0 });
        await SetTasksAsync(new { explain = new { providerId = Id(provider), model = "m" } });
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();

        // Below the smallest time-out the API accepts, to keep the test short.
        await db.AiProviders.ExecuteUpdateAsync(set => set.SetProperty(p => p.TimeoutSeconds, 1));
        fake.Delay = TimeSpan.FromSeconds(5);

        var ai = scope.ServiceProvider.GetRequiredService<AiService>();
        var started = DateTimeOffset.UtcNow;
        var failure = await Assert.ThrowsAsync<AiRequestFailedException>(() => ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None));
        Assert.Contains("No answer within 1 seconds", failure.Message);
        Assert.True(DateTimeOffset.UtcNow - started < TimeSpan.FromSeconds(4));
    }

    [Fact]
    public async Task Requests_to_a_provider_respect_its_concurrency_limit()
    {
        var provider = await CreateAsync(new { name = "Local", kind = "openAiCompatible", baseUrl = "http://local.test/v1", maxConcurrency = 1 });
        await SetTasksAsync(new { explain = new { providerId = Id(provider), model = "m" } });
        fake.Delay = TimeSpan.FromMilliseconds(150);

        await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
        {
            await using var scope = app.Services.CreateAsyncScope();
            var ai = scope.ServiceProvider.GetRequiredService<AiService>();
            await ai.CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None);
        }));

        Assert.Equal(4, fake.Requests.Count);
        Assert.Equal(1, fake.MaxInFlight);

        await admin.PutAsync($"/api/ai/providers/{Id(provider)}", new { name = "Local", kind = "openAiCompatible", baseUrl = "http://local.test/v1", maxConcurrency = 3 });
        fake.Delay = TimeSpan.FromMilliseconds(500);
        await Task.WhenAll(Enumerable.Range(0, 3).Select(async _ =>
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AiService>().CompleteAsync(AiTask.Explain, Prompt(), CancellationToken.None);
        }));
        Assert.Equal(3, fake.MaxInFlight);
    }

    [Fact]
    public async Task Testing_the_connection_lists_models_and_asks_one()
    {
        var provider = await CreateAsync(new { name = "Cloud", kind = "anthropic", baseUrl = "http://anthropic.test", apiKey = AnthropicKey });

        var listed = await (await admin.PostAsync($"/api/ai/providers/{Id(provider)}/test", new { })).Content.ReadFromJsonAsync<JsonNode>();
        Assert.True(listed!["ok"]!.GetValue<bool>());
        Assert.Equal(["model-a", "model-b"], listed["models"]!.AsArray().Select(m => m!.GetValue<string>()));
        Assert.Null(listed["reply"]);
        Assert.Equal("http://anthropic.test/v1/models?limit=1000", Assert.Single(fake.Requests).Uri.ToString());

        var asked = await (await admin.PostAsync($"/api/ai/providers/{Id(provider)}/test", new { model = "model-a" })).Content.ReadFromJsonAsync<JsonNode>();
        Assert.True(asked!["ok"]!.GetValue<bool>());
        Assert.Equal("anthropic:model-a", asked["reply"]!.GetValue<string>());
        Assert.Equal(16, fake.Requests.Last().Body!["max_tokens"]!.GetValue<int>());

        // A server without a model list still passes when the model answers.
        var local = await CreateAsync(new { name = "Local", kind = "openAiCompatible", baseUrl = "http://local.test/v1" });
        fake.NoModelList["local.test"] = true;
        var bare = await (await admin.PostAsync($"/api/ai/providers/{Id(local)}/test", new { })).Content.ReadFromJsonAsync<JsonNode>();
        Assert.False(bare!["ok"]!.GetValue<bool>());
        Assert.Contains("HTTP 404", bare["error"]!.GetValue<string>());
        var answered = await (await admin.PostAsync($"/api/ai/providers/{Id(local)}/test", new { model = "m" })).Content.ReadFromJsonAsync<JsonNode>();
        Assert.True(answered!["ok"]!.GetValue<bool>());
        Assert.Equal("openai:m", answered["reply"]!.GetValue<string>());

        // A wrong key fails the test with the provider's message.
        fake.Keys["anthropic.test"] = "another";
        var refused = await (await admin.PostAsync($"/api/ai/providers/{Id(provider)}/test", new { })).Content.ReadFromJsonAsync<JsonNode>();
        Assert.False(refused!["ok"]!.GetValue<bool>());
        Assert.Contains("HTTP 401", refused["error"]!.GetValue<string>());

        // Connection tests count as usage without a task.
        var totals = (await GetAsync("/api/ai/usage"))["totals"]!.AsArray();
        Assert.All(totals, t => Assert.Null(t!["task"]));

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"/api/ai/providers/{Guid.NewGuid()}/test", new { })).StatusCode);
    }

    [Fact]
    public async Task A_key_that_cannot_be_decrypted_is_reported()
    {
        var provider = await CreateAsync(new { name = "Local", kind = "openAiCompatible", baseUrl = "http://openai.test/v1", apiKey = OpenAiKey });
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            await db.AiProviders.ExecuteUpdateAsync(set => set.SetProperty(p => p.ApiKeyCipher, "CfDJ8-not-a-real-cipher"));
        }

        var listed = Assert.Single((await GetAsync("/api/ai"))["providers"]!.AsArray())!;
        Assert.True(listed["hasApiKey"]!.GetValue<bool>());
        Assert.True(listed["apiKeyUnreadable"]!.GetValue<bool>());

        var test = await (await admin.PostAsync($"/api/ai/providers/{Id(provider)}/test", new { })).Content.ReadFromJsonAsync<JsonNode>();
        Assert.False(test!["ok"]!.GetValue<bool>());
        Assert.Contains("cannot be decrypted", test["error"]!.GetValue<string>());
        Assert.Empty(fake.Requests);
    }

    [Fact]
    public async Task Deleting_a_provider_switches_its_tasks_off_and_keeps_its_usage()
    {
        var provider = await CreateAsync(new { name = "Local", kind = "openAiCompatible", baseUrl = "http://local.test/v1" });
        await SetTasksAsync(new { explain = new { providerId = Id(provider), model = "m" }, fix = new { providerId = Id(provider), model = "m" } });
        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AiService>().CompleteAsync(AiTask.Fix, Prompt(), CancellationToken.None);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/ai/providers/{Id(provider)}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/ai/providers/{Id(provider)}")).StatusCode);

        var status = await GetAsync("/api/ai/status");
        Assert.False(status["enabled"]!.GetValue<bool>());
        var total = Assert.Single((await GetAsync("/api/ai/usage"))["totals"]!.AsArray())!;
        Assert.Equal("Local", total["providerName"]!.GetValue<string>());
        Assert.Null(total["providerId"]);
    }

    [Fact]
    public async Task Invalid_settings_are_refused_per_field()
    {
        var bad = await admin.PostAsync("/api/ai/providers", new
        {
            name = "",
            kind = "gemini",
            baseUrl = "ftp://x",
            timeoutSeconds = 1,
            maxRetries = 9,
            maxConcurrency = 0,
        });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var errors = (await bad.Content.ReadFromJsonAsync<JsonNode>())!["errors"]!.AsObject();
        Assert.Equal(
            ["baseUrl", "kind", "maxConcurrency", "maxRetries", "name", "timeoutSeconds"],
            errors.Select(e => e.Key).Order(StringComparer.Ordinal));

        var noUrl = await admin.PostAsync("/api/ai/providers", new { name = "Local", kind = "openAiCompatible" });
        Assert.Equal(HttpStatusCode.BadRequest, noUrl.StatusCode);
        var withQuery = await admin.PostAsync("/api/ai/providers", new { name = "Local", kind = "openAiCompatible", baseUrl = "http://x.test/v1?key=1" });
        Assert.Equal(HttpStatusCode.BadRequest, withQuery.StatusCode);

        // Anthropic has a default address.
        var cloud = await CreateAsync(new { name = "Cloud", kind = "anthropic" });
        Assert.Equal(AiProvider.AnthropicDefaultBaseUrl, cloud["baseUrl"]!.GetValue<string>());
        Assert.Equal(AiProvider.DefaultTimeoutSeconds, cloud["timeoutSeconds"]!.GetValue<int>());

        var duplicate = await admin.PostAsync("/api/ai/providers", new { name = "cloud", kind = "anthropic" });
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);

        var tasks = await SetTasksAsync(new Dictionary<string, object?>
        {
            ["explain"] = new { providerId = Guid.NewGuid(), model = "m" },
            ["fix"] = new { providerId = Id(cloud), model = " " },
            ["summarize"] = null,
        });
        Assert.Equal(HttpStatusCode.BadRequest, tasks.StatusCode);
        var taskErrors = (await tasks.Content.ReadFromJsonAsync<JsonNode>())!["errors"]!.AsObject();
        Assert.Equal(["explain.providerId", "fix.model", "summarize"], taskErrors.Select(e => e.Key).Order(StringComparer.Ordinal));

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync("/api/ai/usage?days=0")).StatusCode);
        Assert.Empty(fake.Requests);
    }

    [Fact]
    public async Task Ai_settings_need_a_signed_in_user()
    {
        var anonymous = app.NewClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.Http.GetAsync("/api/ai")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.Http.GetAsync("/api/ai/status")).StatusCode);
    }

    private static AiPrompt Prompt() => new("Explain things.", [AiMessage.User("What is alt text?")], MaxTokens: 200);

    private static Guid Id(JsonNode node) => Guid.Parse(node["id"]!.GetValue<string>());

    private async Task<JsonNode> GetAsync(string path) => (await admin.Http.GetFromJsonAsync<JsonNode>(path))!;

    private async Task<JsonNode> CreateAsync(object body)
    {
        var response = await admin.PostAsync("/api/ai/providers", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonNode>())!;
    }

    private Task<HttpResponseMessage> SetTasksAsync(object body) => admin.PutAsync("/api/ai/tasks", body);
}
