using System.Net;
using Eqlio.Core.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Accounts;

[Collection(PostgresCollection.Name)]
public sealed class RateLimitTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Sign_in_attempts_are_rate_limited()
    {
        await using var app = new EqlioApp(
            postgres.NewDatabase(),
            new Dictionary<string, string?> { ["Accounts:AttemptLimit"] = "3" });
        var client = app.NewClient();
        await client.StartSessionAsync();

        for (var attempt = 0; attempt < 3; attempt++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync("nobody@example.org", "not the password at all")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.LoginAsync("nobody@example.org", "not the password at all")).StatusCode);

        // Other endpoints are not affected.
        Assert.Equal(HttpStatusCode.OK, (await client.Http.GetAsync("/api/session")).StatusCode);
    }

    [Fact]
    public async Task Wrong_passwords_from_many_addresses_lock_the_account()
    {
        await using var app = new EqlioApp(
            postgres.NewDatabase(),
            new Dictionary<string, string?> { ["Accounts:AccountLockoutAttempts"] = "4" });
        await app.AdminClientAsync();

        // Two failures each from two addresses stay under the per-address limit but reach the account's.
        foreach (var address in new[] { "203.0.113.1", "203.0.113.2" })
        {
            var client = app.NewClient(address);
            await client.StartSessionAsync();
            for (var attempt = 0; attempt < 2; attempt++)
            {
                Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync(EqlioApp.AdminEmail, "not the password at all")).StatusCode);
            }
        }

        var owner = app.NewClient("198.51.100.20");
        await owner.StartSessionAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.LoginAsync(EqlioApp.AdminEmail, EqlioApp.AdminPassword)).StatusCode);

        using var scope = app.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<EqlioUser>>();
        var user = await users.FindByEmailAsync(EqlioApp.AdminEmail);
        Assert.True(await users.IsLockedOutAsync(user!));
        var lockoutEnd = await users.GetLockoutEndDateAsync(user!);
        Assert.InRange(lockoutEnd!.Value, DateTimeOffset.UtcNow.AddMinutes(10), DateTimeOffset.UtcNow.AddMinutes(16));
    }

    [Fact]
    public async Task Invalid_api_tokens_are_limited_per_address_before_they_are_looked_up()
    {
        await using var app = new EqlioApp(
            postgres.NewDatabase(),
            new Dictionary<string, string?> { ["Accounts:InvalidTokenLimit"] = "3" });
        var guesser = BearerClient(app, "203.0.113.9", "eqlio_guess");

        for (var attempt = 0; attempt < 3; attempt++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await guesser.GetAsync("/api/projects")).StatusCode);
        }

        var limited = await guesser.GetAsync("/api/projects");
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.NotNull(limited.Headers.RetryAfter);

        // Other addresses and sessions are not affected.
        Assert.Equal(HttpStatusCode.Unauthorized, (await BearerClient(app, "198.51.100.20", "eqlio_guess").GetAsync("/api/projects")).StatusCode);
        var admin = await app.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync("/api/projects")).StatusCode);
    }

    private static HttpClient BearerClient(EqlioApp app, string address, string secret)
    {
        var client = app.CreateClient(new() { HandleCookies = false });
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "Bearer " + secret);
        client.DefaultRequestHeaders.Add(EqlioApp.ClientAddressHeader, address);
        return client;
    }
}
