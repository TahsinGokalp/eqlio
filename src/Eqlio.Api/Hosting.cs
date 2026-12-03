using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace Eqlio.Api;

/// <summary>Settings for running behind a reverse proxy and under a public address.</summary>
public static class Hosting
{
    /// <summary>
    /// Trusts <c>X-Forwarded-For</c>, <c>X-Forwarded-Proto</c> and <c>X-Forwarded-Host</c> from the addresses and
    /// networks in <c>ReverseProxy:TrustedNetworks</c> (comma-separated, or <c>*</c> for any sender). Without the
    /// setting the headers are ignored, so a client cannot pretend to come from elsewhere or over HTTPS.
    /// </summary>
    public static IServiceCollection AddEqlioReverseProxy(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("ReverseProxy:TrustedNetworks");
        var entries = (section.Value is { } single
                ? single.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries)
                : section.GetChildren().Select(child => child.Value).OfType<string>())
            .Select(entry => entry.Trim())
            .Where(entry => entry.Length > 0)
            .ToList();

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = entries.Count == 0
                ? ForwardedHeaders.None
                : ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            // With "*" every sender counts as a proxy, so the whole X-Forwarded-For chain would be followed back to
            // its first entry, which the client writes itself. Then only the nearest proxy's entry is used.
            options.ForwardLimit = entries.Contains("*") ? 1 : null;

            foreach (var entry in entries)
            {
                if (entry == "*")
                {
                    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("0.0.0.0/0"));
                    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("::/0"));
                }
                else if (System.Net.IPNetwork.TryParse(entry.Contains('/') ? entry : WithFullLength(entry), out var network))
                {
                    options.KnownIPNetworks.Add(network);
                }
                else
                {
                    throw new InvalidOperationException(
                        $"ReverseProxy:TrustedNetworks: '{entry}' is not an address or a network such as 172.16.0.0/12.");
                }
            }
        });

        return services;
    }

    /// <summary>
    /// The address visitors and other sites use to reach this installation (<c>PublicUrl</c>), for example
    /// <c>https://eqlio.example.org</c>; null when it is not set.
    /// </summary>
    public static string? PublicUrl(IConfiguration configuration)
    {
        var value = configuration["PublicUrl"];
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
            uri.AbsolutePath != "/" || uri.Query.Length > 0 || uri.Fragment.Length > 0 || uri.UserInfo.Length > 0)
        {
            throw new InvalidOperationException(
                "PublicUrl must be an http or https address without a path, for example https://eqlio.example.org.");
        }

        return uri.GetLeftPart(UriPartial.Authority);
    }

    private static string WithFullLength(string address) =>
        IPAddress.TryParse(address, out var parsed)
            ? $"{address}/{(parsed.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128)}"
            : address;
}
