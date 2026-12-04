using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Eqlio.Core.Alerts;

/// <summary>
/// The <c>Eqlio-Signature</c> header: <c>t=&lt;Unix seconds&gt;,v1=&lt;hex&gt;</c>, where the hex is the HMAC-SHA256 of
/// <c>&lt;t&gt;.&lt;body&gt;</c> with the webhook's secret as the key (both as UTF-8). See <c>docs/webhooks.md</c>.
/// </summary>
public static class WebhookSignature
{
    public const string Header = "Eqlio-Signature";

    /// <summary>How old a signature a receiver should accept; the documentation suggests it.</summary>
    public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    public static string Compute(string secret, long timestamp, string body)
    {
        var signed = Encoding.UTF8.GetBytes(timestamp.ToString(CultureInfo.InvariantCulture) + "." + body);
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed);
        return Convert.ToHexStringLower(hash);
    }

    public static string HeaderValue(string secret, long timestamp, string body) =>
        $"t={timestamp.ToString(CultureInfo.InvariantCulture)},v1={Compute(secret, timestamp, body)}";

    /// <summary>
    /// Checks a header value as a receiver would: the timestamp is within <see cref="Tolerance"/> of
    /// <paramref name="now"/> and one of the <c>v1</c> values matches.
    /// </summary>
    public static bool Verify(string secret, string header, string body, DateTimeOffset now)
    {
        long? timestamp = null;
        var signatures = new List<string>();
        foreach (var part in header.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = part.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            var (name, value) = (part[..separator], part[(separator + 1)..]);
            if (name == "t" && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
            {
                timestamp = parsed;
            }
            else if (name == "v1")
            {
                signatures.Add(value);
            }
        }

        if (timestamp is not { } t || (now - DateTimeOffset.FromUnixTimeSeconds(t)).Duration() > Tolerance)
        {
            return false;
        }

        var expected = Encoding.ASCII.GetBytes(Compute(secret, t, body));
        return signatures.Any(signature => CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(signature)));
    }
}
