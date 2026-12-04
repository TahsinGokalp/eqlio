using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Eqlio.Core.Alerts;
using Eqlio.Core.Projects;

namespace Eqlio.Tests.Alerts;

/// <summary>The signature of webhook events, checked against the example in <c>docs/webhooks.md</c>.</summary>
public sealed partial class WebhookSignatureTests
{
    [Fact]
    public void The_documented_example_is_what_Eqlio_sends_and_signs()
    {
        var doc = File.ReadAllText(Path.Combine(RepositoryRoot(), "docs", "webhooks.md"));
        var secret = Match(doc, @"With the secret `([^`]+)`");
        var header = Match(doc, @"Eqlio-Signature: (t=\d+,v1=[0-9a-f]{64})");
        var body = Match(doc, @"<!-- signature-example-body -->\s*```json\s*\n(.+?)\n```");
        var timestamp = long.Parse(Match(header, @"t=(\d+)"));
        var signature = Match(header, @"v1=([0-9a-f]+)");

        // The documented body is exactly what a test event of that project at that time serialises to.
        var project = new Project
        {
            Id = Guid.Parse("0193a8f0-1b2c-7a3d-8e4f-5a6b7c8d9e0f"),
            Name = "Example site",
            BaseUrl = "https://example.com/",
            DefaultLanguage = "en",
        };
        var ping = WebhookEvents.ForPing(project, DateTimeOffset.FromUnixTimeSeconds(timestamp));
        Assert.Equal(body, ping.Serialize(Guid.Parse("0193a8f2-7c41-7d2e-9b1a-4f0e6c2d8a17")));

        // Eqlio signs it to the documented value, which is the HMAC the documentation describes.
        Assert.Equal(header, WebhookSignature.HeaderValue(secret, timestamp, body));
        var independent = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{timestamp}.{body}")));
        Assert.Equal(signature, independent);

        var sent = DateTimeOffset.FromUnixTimeSeconds(timestamp);
        Assert.True(WebhookSignature.Verify(secret, header, body, sent.AddMinutes(4)));
        Assert.False(WebhookSignature.Verify(secret, header, body, sent.AddMinutes(6)));
        Assert.False(WebhookSignature.Verify(secret, header, body + " ", sent));
        Assert.False(WebhookSignature.Verify(secret + "x", header, body, sent));
        Assert.True(WebhookSignature.Verify(secret, $"t={timestamp},v0=abc,v1={signature},future=1", body, sent));
        Assert.False(WebhookSignature.Verify(secret, $"v1={signature}", body, sent));
    }

    private static string Match(string text, string pattern)
    {
        var match = Regex.Match(text, pattern, RegexOptions.Singleline);
        Assert.True(match.Success, pattern);
        return match.Groups[1].Value;
    }

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Eqlio.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root was not found.");
    }
}
