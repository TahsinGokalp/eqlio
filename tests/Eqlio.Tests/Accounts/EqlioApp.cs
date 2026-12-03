using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Eqlio.Api.Accounts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Extensions.Logging;

namespace Eqlio.Tests.Accounts;

/// <summary>The API running in memory against its own empty database, with every log line captured.</summary>
public sealed class EqlioApp(string connectionString, IDictionary<string, string?>? settings = null)
    : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@example.org";
    public const string AdminPassword = "correct horse battery";

    public ConcurrentQueue<string> Logs { get; } = new();

    /// <summary>Where this app keeps screenshots; a fresh temporary directory.</summary>
    public string StoragePath { get; } = Path.Combine(Path.GetTempPath(), "eqlio-api-tests-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Storage:Path", StoragePath);
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Trace);
            logging.AddProvider(new CapturingLoggerProvider(Logs));
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (Directory.Exists(StoragePath))
        {
            Directory.Delete(StoragePath, recursive: true);
        }
    }

    public TestClient NewClient()
    {
        var cookies = new CookieContainer();
        var client = CreateDefaultClient(new CookieContainerHandler(cookies));
        return new TestClient(client, cookies);
    }

    /// <summary>A client that has completed first-run setup and is signed in as the administrator.</summary>
    public async Task<TestClient> AdminClientAsync()
    {
        var client = NewClient();
        await client.StartSessionAsync();
        var response = await client.PostAsync("/api/setup", new { email = AdminEmail, password = AdminPassword });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return client;
    }

    private sealed class CapturingLoggerProvider(ConcurrentQueue<string> sink) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, sink);

        public void Dispose()
        {
        }
    }

    private sealed class CapturingLogger(string category, ConcurrentQueue<string> sink) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var values = state is IEnumerable<KeyValuePair<string, object?>> pairs
                ? string.Join(" ", pairs.Select(pair => $"{pair.Key}={pair.Value}"))
                : string.Empty;
            sink.Enqueue($"{category} {formatter(state, exception)} {values} {exception}");
        }
    }
}

public sealed class TestClient(HttpClient http, CookieContainer cookies)
{
    public HttpClient Http => http;

    public string? Cookie(string name) => cookies.GetCookies(http.BaseAddress!)[name]?.Value;

    /// <summary>Loads the session state, which also hands out the request token.</summary>
    public async Task<SessionResponse> StartSessionAsync()
    {
        var session = await http.GetFromJsonAsync<SessionResponse>("/api/session");
        return session!;
    }

    public Task<HttpResponseMessage> PostAsync(string path, object? body, bool withToken = true) =>
        SendAsync(HttpMethod.Post, path, body ?? new { }, withToken);

    public Task<HttpResponseMessage> PutAsync(string path, object body, bool withToken = true) =>
        SendAsync(HttpMethod.Put, path, body, withToken);

    public Task<HttpResponseMessage> DeleteAsync(string path, bool withToken = true) =>
        SendAsync(HttpMethod.Delete, path, body: null, withToken);

    public Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body, bool withToken = true)
    {
        var request = new HttpRequestMessage(method, path)
        {
            Content = body is null ? null : JsonContent.Create(body),
        };

        if (withToken && Cookie(AccountServices.RequestTokenCookieName) is { } token)
        {
            request.Headers.Add(AccountServices.AntiforgeryHeaderName, token);
        }

        return http.SendAsync(request);
    }

    public Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        PostAsync("/api/auth/login", new { email, password });
}
