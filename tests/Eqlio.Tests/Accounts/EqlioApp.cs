using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Eqlio.Api.Accounts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Eqlio.Tests.Accounts;

/// <summary>The API running in memory against its own empty database, with every log line captured.</summary>
public sealed class EqlioApp(string connectionString, IDictionary<string, string?>? settings = null)
    : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@example.org";
    public const string AdminPassword = "correct horse battery";

    /// <summary>A request header that sets the client address the app sees; the test server has none of its own.</summary>
    public const string ClientAddressHeader = "X-Test-Client-Address";

    public ConcurrentQueue<string> Logs { get; } = new();

    /// <summary>Where this app keeps screenshots and its secrets key ring; a fresh temporary directory.</summary>
    public string StoragePath { get; } = Path.Combine(Path.GetTempPath(), "eqlio-api-tests-" + Guid.NewGuid().ToString("N"));

    /// <summary>Replaces services after the app's own, for example the AI providers' HTTP handler.</summary>
    public Action<IServiceCollection>? TestServices { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Storage:Path", StoragePath);
        builder.UseSetting("Secrets:KeysPath", Path.Combine(StoragePath, "keys"));
        builder.UseSetting("Secrets:SiteKeysPath", Path.Combine(StoragePath, "site-keys"));
        // Alerts are sent by a job server in the API; only the tests that need it turn it on.
        builder.UseSetting("Alerts:RunJobs", "false");
        builder.UseSetting("Ai:RunJobs", "false");
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, ClientAddressFilter>());
        if (TestServices is not null)
        {
            builder.ConfigureTestServices(TestServices);
        }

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

    /// <param name="clientAddress">The address the app sees the requests coming from; none when omitted.</param>
    public TestClient NewClient(string? clientAddress = null)
    {
        var cookies = new CookieContainer();
        var client = CreateDefaultClient(new CookieContainerHandler(cookies));
        if (clientAddress is not null)
        {
            client.DefaultRequestHeaders.Add(ClientAddressHeader, clientAddress);
        }

        return new TestClient(client, cookies);
    }

    private sealed class ClientAddressFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                if (IPAddress.TryParse(context.Request.Headers[ClientAddressHeader].ToString(), out var address))
                {
                    context.Connection.RemoteIpAddress = address;
                }

                return nextMiddleware(context);
            });
            next(app);
        };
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
    /// <summary>The API's own JSON settings: camel-case names and enums as camel-case strings.</summary>
    public static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new(System.Text.Json.JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase) },
    };

    public HttpClient Http => http;

    public string? Cookie(string name) => cookies.GetCookies(http.BaseAddress!)[name]?.Value;

    /// <summary>A cookie the browser would send to <paramref name="path"/>, for cookies scoped to a path.</summary>
    public string? Cookie(string name, string path) => cookies.GetCookies(new Uri(http.BaseAddress!, path))[name]?.Value;

    public void SetCookie(string name, string value) => cookies.Add(http.BaseAddress!, new Cookie(name, value));

    /// <summary>Loads the session state, which also hands out the request token.</summary>
    public async Task<SessionResponse> StartSessionAsync()
    {
        var session = await http.GetFromJsonAsync<SessionResponse>("/api/session", JsonOptions);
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
