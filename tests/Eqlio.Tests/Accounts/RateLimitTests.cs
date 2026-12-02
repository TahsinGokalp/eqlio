using System.Net;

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
}
