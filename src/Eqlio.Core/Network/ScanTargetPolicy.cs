using System.Net;
using System.Net.Sockets;
using Eqlio.Core.Scans;
using Microsoft.Extensions.Configuration;

namespace Eqlio.Core.Network;

/// <summary>
/// Decides which hosts the scanner may contact. Addresses that are not publicly routable (loopback,
/// private networks, link-local including cloud metadata, and their IPv6 counterparts) are refused
/// unless an administrator allows them in <c>Scanner:AllowedPrivateTargets</c>.
/// </summary>
/// <remarks>
/// The decision is made on the addresses a host name actually resolves to, and the caller must connect to
/// exactly those addresses (see <see cref="TargetDecision.Addresses"/>), so a name cannot resolve to a public
/// address for the check and to an internal one for the connection.
/// </remarks>
public sealed class ScanTargetPolicy
{
    public const string ConfigurationKey = "Scanner:AllowedPrivateTargets";

    private static readonly IpNetwork[] BlockedNetworks =
    [
        // IPv4
        IpNetwork.Parse("0.0.0.0/8"),        // "this network"
        IpNetwork.Parse("10.0.0.0/8"),       // private
        IpNetwork.Parse("100.64.0.0/10"),    // carrier-grade NAT
        IpNetwork.Parse("127.0.0.0/8"),      // loopback
        IpNetwork.Parse("169.254.0.0/16"),   // link-local, cloud metadata
        IpNetwork.Parse("172.16.0.0/12"),    // private
        IpNetwork.Parse("192.0.0.0/24"),     // protocol assignments
        IpNetwork.Parse("192.0.2.0/24"),     // documentation
        IpNetwork.Parse("192.88.99.0/24"),   // 6to4 relay
        IpNetwork.Parse("192.168.0.0/16"),   // private
        IpNetwork.Parse("198.18.0.0/15"),    // benchmarking
        IpNetwork.Parse("198.51.100.0/24"),  // documentation
        IpNetwork.Parse("203.0.113.0/24"),   // documentation
        IpNetwork.Parse("224.0.0.0/4"),      // multicast
        IpNetwork.Parse("240.0.0.0/4"),      // reserved, broadcast

        // IPv6 (IPv4-mapped, NAT64 and 6to4 addresses are checked by their embedded IPv4 address)
        IpNetwork.Parse("::/127"),           // unspecified, loopback
        IpNetwork.Parse("::/96"),            // IPv4-compatible (deprecated)
        IpNetwork.Parse("::ffff:0:0:0/96"),  // IPv4-translated (RFC 2765), not routed on the internet
        IpNetwork.Parse("64:ff9b:1::/48"),   // local-use NAT64
        IpNetwork.Parse("100::/64"),         // discard
        IpNetwork.Parse("2001::/23"),        // protocol assignments, Teredo
        IpNetwork.Parse("2001:db8::/32"),    // documentation
        IpNetwork.Parse("3fff::/20"),        // documentation
        IpNetwork.Parse("5f00::/16"),        // segment routing
        IpNetwork.Parse("fc00::/7"),         // unique local
        IpNetwork.Parse("fe80::/10"),        // link-local
        IpNetwork.Parse("fec0::/10"),        // site-local (deprecated)
        IpNetwork.Parse("ff00::/8"),         // multicast
    ];

    private static readonly IpNetwork Nat64 = IpNetwork.Parse("64:ff9b::/96");
    private static readonly IpNetwork SixToFour = IpNetwork.Parse("2002::/16");

    private readonly HashSet<string> _allowedHosts = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _allowedDomainSuffixes = [];
    private readonly List<IpNetwork> _allowedNetworks = [];
    private readonly Func<string, CancellationToken, Task<IPAddress[]>> _resolve;

    /// <param name="allowedPrivateTargets">
    /// Host names (<c>intranet.example.org</c>), wildcard domains (<c>*.corp.example.org</c>), addresses
    /// (<c>10.1.2.3</c>) or networks (<c>10.20.0.0/16</c>) that may be scanned even though they are internal.
    /// </param>
    /// <param name="resolve">Name resolution; the system resolver when omitted.</param>
    public ScanTargetPolicy(
        IEnumerable<string>? allowedPrivateTargets = null,
        Func<string, CancellationToken, Task<IPAddress[]>>? resolve = null)
    {
        _resolve = resolve ?? Dns.GetHostAddressesAsync;

        foreach (var raw in allowedPrivateTargets ?? [])
        {
            var entry = raw.Trim().TrimEnd('.');
            if (entry.Length == 0)
            {
                continue;
            }

            if (entry.StartsWith("[", StringComparison.Ordinal) && entry.EndsWith("]", StringComparison.Ordinal))
            {
                entry = entry[1..^1];
            }

            if (IpNetwork.TryParse(entry, out var network))
            {
                _allowedNetworks.Add(network);
            }
            else if (entry.StartsWith("*.", StringComparison.Ordinal) && entry.Length > 2)
            {
                _allowedDomainSuffixes.Add(entry[1..]);
            }
            else if (Uri.CheckHostName(entry) == UriHostNameType.Dns)
            {
                _allowedHosts.Add(entry);
            }
            else
            {
                throw new ArgumentException($"'{raw}' in {ConfigurationKey} is not a host name, address or network.");
            }
        }
    }

    /// <summary>Reads <c>Scanner:AllowedPrivateTargets</c>, given either as a list or as one comma-separated value.</summary>
    public static ScanTargetPolicy FromConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(ConfigurationKey);
        var entries = section.Value is { } single
            ? single.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries)
            : section.GetChildren().Select(child => child.Value).OfType<string>();

        return new ScanTargetPolicy(entries) { Outbound = OutboundProxy.FromEnvironment() };
    }

    /// <summary>
    /// The organisation's proxy that checked connections are passed on through, if any. The check is made here
    /// either way; through a proxy, the proxy resolves the name again and connects itself.
    /// </summary>
    public OutboundProxy Outbound { get; init; } = OutboundProxy.None;

    /// <summary>
    /// Allows every internal host and address: the check is off. Used by the command-line tool, where a developer
    /// scans their own machine; never by the server.
    /// </summary>
    public bool AllowInternal { get; init; }

    public bool HasAllowList => AllowInternal || _allowedHosts.Count + _allowedDomainSuffixes.Count + _allowedNetworks.Count > 0;

    /// <summary>Whether an address is outside the public internet (loopback, private, link-local, reserved).</summary>
    public static bool IsInternal(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            return IsInternal(address.MapToIPv4());
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (address.ScopeId != 0)
            {
                address = new IPAddress(address.GetAddressBytes());
            }

            var bytes = address.GetAddressBytes();
            if (Nat64.Contains(address))
            {
                return IsInternal(new IPAddress(bytes.AsSpan(12, 4)));
            }

            if (SixToFour.Contains(address))
            {
                return IsInternal(new IPAddress(bytes.AsSpan(2, 4)));
            }
        }

        foreach (var network in BlockedNetworks)
        {
            if (network.Contains(address))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether an administrator has allowed this host or address even though it is internal.</summary>
    public bool IsAllowed(string host, IPAddress? address = null)
    {
        if (AllowInternal)
        {
            return true;
        }

        host = host.TrimEnd('.');
        if (_allowedHosts.Contains(host))
        {
            return true;
        }

        foreach (var suffix in _allowedDomainSuffixes)
        {
            if (host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        if (address is not null)
        {
            var plain = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
            foreach (var network in _allowedNetworks)
            {
                if (network.Contains(plain))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Resolves a host and decides whether the scanner may connect to it.</summary>
    /// <param name="host">A host name or an address literal, as found in a URL.</param>
    public async Task<TargetDecision> CheckHostAsync(string host, CancellationToken cancellationToken)
    {
        host = host.Trim().TrimEnd('.');
        if (host.StartsWith("[", StringComparison.Ordinal) && host.EndsWith("]", StringComparison.Ordinal))
        {
            host = host[1..^1];
        }

        if (host.Length == 0)
        {
            return TargetDecision.Block(host, ScanProblem.Of(ScanProblemCode.NoHost));
        }

        IPAddress[] addresses;
        if (IPAddress.TryParse(host, out var literal))
        {
            addresses = [literal];
        }
        else
        {
            if (IsLocalName(host) && !IsAllowed(host))
            {
                return TargetDecision.Block(host, ScanProblem.Of(ScanProblemCode.LocalHost, ("host", host)));
            }

            try
            {
                addresses = await _resolve(host, cancellationToken);
            }
            catch (SocketException)
            {
                return TargetDecision.Block(host, ScanProblem.Of(ScanProblemCode.HostNotFound, ("host", host)));
            }

            if (addresses.Length == 0)
            {
                return TargetDecision.Block(host, ScanProblem.Of(ScanProblemCode.HostNotFound, ("host", host)));
            }
        }

        // Every address a name resolves to must be acceptable, otherwise the browser could be steered to the
        // internal one by retrying.
        foreach (var address in addresses)
        {
            if (IsInternal(address) && !IsAllowed(host, address))
            {
                var shown = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
                var shownAddress = host == shown.ToString() ? string.Empty : shown.ToString();
                return TargetDecision.Block(
                    host,
                    ScanProblem.Of(ScanProblemCode.PrivateAddress, ("host", host), ("address", shownAddress), ("setting", ConfigurationKey)));
            }
        }

        return TargetDecision.Allow(host, addresses);
    }

    /// <summary>Checks a full URL: only http and https are allowed, and the host must pass <see cref="CheckHostAsync"/>.</summary>
    public Task<TargetDecision> CheckUrlAsync(string url, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return Task.FromResult(TargetDecision.Block(url, ScanProblem.Of(ScanProblemCode.InvalidUrl)));
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return Task.FromResult(TargetDecision.Block(uri.Host, ScanProblem.Of(ScanProblemCode.UnsupportedScheme)));
        }

        return CheckHostAsync(uri.IdnHost, cancellationToken);
    }

    private static bool IsLocalName(string host) =>
        host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
        host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) ||
        host.Equals("localhost.localdomain", StringComparison.OrdinalIgnoreCase) ||
        host.Equals("ip6-localhost", StringComparison.OrdinalIgnoreCase) ||
        host.Equals("ip6-loopback", StringComparison.OrdinalIgnoreCase);
}

public sealed record TargetDecision(bool Allowed, string Host, IPAddress[] Addresses, ScanProblem? Problem)
{
    /// <summary>Why the address is refused, in English.</summary>
    public string? Reason => Problem?.Message;

    public static TargetDecision Allow(string host, IPAddress[] addresses) => new(true, host, addresses, null);

    public static TargetDecision Block(string host, ScanProblem problem) => new(false, host, [], problem);
}
