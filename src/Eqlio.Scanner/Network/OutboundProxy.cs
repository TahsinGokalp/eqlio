using System.Net;
using System.Text;

namespace Eqlio.Scanner.Network;

/// <summary>
/// The organisation's proxy for outgoing connections, read from the usual <c>HTTP_PROXY</c>, <c>HTTPS_PROXY</c>,
/// <c>ALL_PROXY</c> and <c>NO_PROXY</c> variables (upper or lower case). The scan proxy passes the browser's
/// traffic on through it after checking each host, so pages are scanned the same way with or without one.
/// </summary>
/// <remarks>
/// Only <c>http://</c> proxies are supported, optionally with a user name and password in the address.
/// <c>NO_PROXY</c> takes a comma-separated list of host names (which also match their subdomains, with or
/// without a leading dot), addresses, networks in CIDR notation, each optionally with <c>:port</c>, or <c>*</c>.
/// </remarks>
public sealed class OutboundProxy
{
    public static readonly OutboundProxy None = new(null, null, []);

    private readonly Uri? _http;
    private readonly Uri? _https;
    private readonly IReadOnlyList<Bypass> _bypass;

    private OutboundProxy(Uri? http, Uri? https, IReadOnlyList<Bypass> bypass)
    {
        _http = http;
        _https = https;
        _bypass = bypass;
    }

    public bool IsConfigured => _http is not null || _https is not null;

    /// <summary>Reads the proxy settings from environment variables; throws when an address is not usable.</summary>
    public static OutboundProxy FromEnvironment(Func<string, string?>? read = null)
    {
        read ??= Environment.GetEnvironmentVariable;
        string? Get(string name) => Nonempty(read(name)) ?? Nonempty(read(name.ToLowerInvariant()));

        var all = Get("ALL_PROXY");
        return Create(Get("HTTP_PROXY") ?? all, Get("HTTPS_PROXY") ?? all, Get("NO_PROXY"));
    }

    public static OutboundProxy Create(string? http, string? https, string? noProxy)
    {
        var bypass = new List<Bypass>();
        foreach (var raw in (noProxy ?? "").Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries))
        {
            bypass.Add(Bypass.Parse(raw));
        }

        return new OutboundProxy(ParseProxy(http, "HTTP_PROXY"), ParseProxy(https, "HTTPS_PROXY"), bypass);
    }

    /// <summary>The proxy to use for a connection to <paramref name="host"/>, or null to connect directly.</summary>
    /// <param name="secure">Whether the connection is a tunnel (HTTPS or secure WebSocket) rather than plain HTTP.</param>
    public Uri? For(string host, int port, bool secure)
    {
        var proxy = secure ? _https : _http;
        if (proxy is null)
        {
            return null;
        }

        host = host.Trim('[', ']').TrimEnd('.');
        return _bypass.Any(entry => entry.Matches(host, port)) ? null : proxy;
    }

    /// <summary>The <c>Proxy-Authorization</c> header line for a proxy address with credentials, or an empty string.</summary>
    public static string AuthorizationHeader(Uri proxy)
    {
        if (string.IsNullOrEmpty(proxy.UserInfo))
        {
            return "";
        }

        var credentials = Uri.UnescapeDataString(proxy.UserInfo);
        return $"Proxy-Authorization: Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials))}\r\n";
    }

    private static string? Nonempty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Uri? ParseProxy(string? value, string name)
    {
        if (value is null)
        {
            return null;
        }

        // A bare "host:port" is common in these variables.
        if (!value.Contains("://", StringComparison.Ordinal))
        {
            value = "http://" + value;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttp ||
            uri.Host.Length == 0)
        {
            throw new InvalidOperationException(
                $"{name} must be an http:// proxy address, for example http://proxy.example.org:3128.");
        }

        return uri;
    }

    private sealed record Bypass(string? Suffix, IpNetwork? Network, int? Port, bool Everything)
    {
        public static Bypass Parse(string raw)
        {
            var entry = raw.Trim();
            if (entry == "*")
            {
                return new Bypass(null, null, null, true);
            }

            int? port = null;
            var lastColon = entry.LastIndexOf(':');
            var bracketed = entry.StartsWith('[');
            if (lastColon > 0 && (bracketed ? entry[lastColon - 1] == ']' : entry.IndexOf(':') == lastColon) &&
                int.TryParse(entry[(lastColon + 1)..], out var parsedPort))
            {
                port = parsedPort;
                entry = entry[..lastColon];
            }

            entry = entry.Trim('[', ']');
            if (IpNetwork.TryParse(entry, out var network))
            {
                return new Bypass(null, network, port, false);
            }

            return new Bypass(entry.TrimStart('*').TrimStart('.').TrimEnd('.').ToLowerInvariant(), null, port, false);
        }

        public bool Matches(string host, int port)
        {
            if (Everything)
            {
                return true;
            }

            if (Port is { } only && only != port)
            {
                return false;
            }

            if (Network is { } network)
            {
                return IPAddress.TryParse(host, out var address) && network.Contains(address);
            }

            return Suffix is { Length: > 0 } suffix &&
                   (host.Equals(suffix, StringComparison.OrdinalIgnoreCase) ||
                    host.EndsWith("." + suffix, StringComparison.OrdinalIgnoreCase));
        }
    }
}
