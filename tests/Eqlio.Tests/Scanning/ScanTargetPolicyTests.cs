using System.Net;
using System.Net.Sockets;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Network;
using Microsoft.Extensions.Configuration;

namespace Eqlio.Tests.Scanning;

public class ScanTargetPolicyTests
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("127.10.20.30")]
    [InlineData("0.0.0.0")]
    [InlineData("10.0.0.1")]
    [InlineData("10.255.255.255")]
    [InlineData("172.16.0.1")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.1.1")]
    [InlineData("169.254.169.254")]
    [InlineData("100.64.0.1")]
    [InlineData("198.18.0.1")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    public void Internal_ipv4_addresses_are_internal(string address)
    {
        Assert.True(ScanTargetPolicy.IsInternal(IPAddress.Parse(address)));
    }

    [Theory]
    [InlineData("::")]
    [InlineData("::1")]
    [InlineData("fe80::1")]
    [InlineData("fe80::1%2")]
    [InlineData("fc00::1")]
    [InlineData("fd12:3456::1")]
    [InlineData("ff02::1")]
    [InlineData("::ffff:127.0.0.1")]
    [InlineData("::ffff:169.254.169.254")]
    [InlineData("::ffff:10.0.0.1")]
    [InlineData("::127.0.0.1")]
    [InlineData("::ffff:0:127.0.0.1")]     // IPv4-translated (RFC 2765)
    [InlineData("::ffff:0:169.254.169.254")]
    [InlineData("::ffff:0:8.8.8.8")]       // the whole range is not routed on the internet
    [InlineData("64:ff9b::a9fe:a9fe")]     // NAT64 of 169.254.169.254
    [InlineData("2002:c0a8:0101::1")]      // 6to4 of 192.168.1.1
    [InlineData("2001:db8::1")]
    [InlineData("fd00:ec2::254")]          // cloud metadata over IPv6
    public void Internal_ipv6_addresses_are_internal(string address)
    {
        Assert.True(ScanTargetPolicy.IsInternal(IPAddress.Parse(address)));
    }

    [Theory]
    [InlineData("93.184.215.14")]
    [InlineData("8.8.8.8")]
    [InlineData("172.15.255.255")]
    [InlineData("172.32.0.1")]
    [InlineData("192.169.0.1")]
    [InlineData("11.0.0.1")]
    [InlineData("2606:4700:4700::1111")]
    [InlineData("::ffff:8.8.8.8")]
    [InlineData("64:ff9b::808:808")]       // NAT64 of 8.8.8.8
    [InlineData("2002:0808:0808::1")]      // 6to4 of 8.8.8.8
    public void Public_addresses_are_not_internal(string address)
    {
        Assert.False(ScanTargetPolicy.IsInternal(IPAddress.Parse(address)));
    }

    [Theory]
    [InlineData("http://127.0.0.1/")]
    [InlineData("http://169.254.169.254/latest/meta-data/")]
    [InlineData("http://10.1.2.3:8080/")]
    [InlineData("http://192.168.0.10/")]
    [InlineData("http://172.20.0.5/")]
    [InlineData("http://[::1]/")]
    [InlineData("http://[::ffff:7f00:1]/")]
    [InlineData("http://[fe80::1]/")]
    [InlineData("http://2130706433/")]      // 127.0.0.1 written as a number
    [InlineData("http://0x7f.0.0.1/")]
    [InlineData("http://localhost/")]
    [InlineData("http://LOCALHOST.:8080/")]
    [InlineData("http://app.localhost/")]
    public async Task Internal_urls_are_blocked_by_default(string url)
    {
        var policy = new ScanTargetPolicy(resolve: Resolver(("example.com", "93.184.215.14")));

        var decision = await policy.CheckUrlAsync(url, CancellationToken.None);

        Assert.False(decision.Allowed);
        Assert.Contains("cannot be scanned", decision.Reason);
    }

    [Theory]
    [InlineData("ftp://example.com/")]
    [InlineData("file:///etc/passwd")]
    [InlineData("gopher://example.com/")]
    public async Task Only_http_and_https_are_allowed(string url)
    {
        var policy = new ScanTargetPolicy(resolve: Resolver(("example.com", "93.184.215.14")));

        var decision = await policy.CheckUrlAsync(url, CancellationToken.None);

        Assert.False(decision.Allowed);
        Assert.Equal(ScanProblemCode.UnsupportedScheme, decision.Problem!.Code);
    }

    [Fact]
    public async Task Public_names_are_allowed_with_the_addresses_they_resolve_to()
    {
        var policy = new ScanTargetPolicy(resolve: Resolver(("example.com", "93.184.215.14", "2606:2800:21f:cb07::1")));

        var decision = await policy.CheckUrlAsync("https://example.com/page", CancellationToken.None);

        Assert.True(decision.Allowed);
        Assert.Equal(2, decision.Addresses.Length);
    }

    [Fact]
    public async Task A_name_resolving_to_an_internal_address_is_blocked()
    {
        var policy = new ScanTargetPolicy(resolve: Resolver(("evil.example", "169.254.169.254")));

        var decision = await policy.CheckUrlAsync("http://evil.example/", CancellationToken.None);

        Assert.False(decision.Allowed);
        Assert.Contains("169.254.169.254", decision.Reason);
        Assert.Contains(ScanTargetPolicy.ConfigurationKey, decision.Reason);
        Assert.Equal(ScanProblemCode.PrivateAddress, decision.Problem!.Code);
        Assert.Equal("evil.example", decision.Problem.Args!["host"]);
        Assert.Equal("169.254.169.254", decision.Problem.Args["address"]);
    }

    [Fact]
    public async Task A_name_is_blocked_when_any_of_its_addresses_is_internal()
    {
        var policy = new ScanTargetPolicy(resolve: Resolver(("mixed.example", "93.184.215.14", "::1")));

        var decision = await policy.CheckHostAsync("mixed.example", CancellationToken.None);

        Assert.False(decision.Allowed);
    }

    [Fact]
    public async Task A_name_that_does_not_resolve_is_blocked()
    {
        var policy = new ScanTargetPolicy(resolve: (_, _) => throw new SocketException((int)SocketError.HostNotFound));

        var decision = await policy.CheckHostAsync("nowhere.example", CancellationToken.None);

        Assert.False(decision.Allowed);
        Assert.Contains("could not be found", decision.Reason);
    }

    [Theory]
    [InlineData("intranet.corp.example", "http://intranet.corp.example/")]
    [InlineData("INTRANET.corp.example", "http://intranet.corp.example/")]
    [InlineData("*.corp.example", "http://wiki.corp.example/")]
    [InlineData("10.20.0.0/16", "http://intranet.corp.example/")]
    [InlineData("10.20.30.40", "http://10.20.30.40/")]
    [InlineData("10.20.30.40", "http://[::ffff:10.20.30.40]/")]
    [InlineData("fd00::/8", "http://[fd00::5]/")]
    [InlineData("[fd00::5]", "http://[fd00::5]/")]
    [InlineData("localhost", "http://localhost:3000/")]
    public async Task Allowed_internal_targets_can_be_scanned(string allowed, string url)
    {
        var policy = new ScanTargetPolicy(
            [allowed],
            Resolver(
                ("intranet.corp.example", "10.20.30.40"),
                ("wiki.corp.example", "10.99.0.1"),
                ("localhost", "127.0.0.1")));

        var decision = await policy.CheckUrlAsync(url, CancellationToken.None);

        Assert.True(decision.Allowed, decision.Reason);
    }

    [Theory]
    [InlineData("*.corp.example", "http://corp-example.attacker.test/")]
    [InlineData("10.20.0.0/16", "http://10.21.0.1/")]
    [InlineData("intranet.corp.example", "http://169.254.169.254/")]
    public async Task The_allow_list_does_not_open_other_internal_targets(string allowed, string url)
    {
        var policy = new ScanTargetPolicy([allowed], Resolver(("corp-example.attacker.test", "10.20.30.40")));

        var decision = await policy.CheckUrlAsync(url, CancellationToken.None);

        Assert.False(decision.Allowed);
    }

    [Fact]
    public void An_invalid_allow_list_entry_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => new ScanTargetPolicy(["10.0.0.0/99"]));
        Assert.Throws<ArgumentException>(() => new ScanTargetPolicy(["http://intranet/"]));
    }

    [Fact]
    public async Task The_allow_list_is_read_from_configuration_as_a_list_or_a_single_value()
    {
        var asList = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Scanner:AllowedPrivateTargets:0"] = "intranet.corp.example",
            ["Scanner:AllowedPrivateTargets:1"] = "10.30.0.0/16",
        }).Build();
        var asValue = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Scanner:AllowedPrivateTargets"] = "intranet.corp.example, 10.30.0.0/16",
        }).Build();

        foreach (var configuration in new[] { asList, asValue })
        {
            var policy = ScanTargetPolicy.FromConfiguration(configuration);
            Assert.True(policy.IsAllowed("intranet.corp.example"));
            Assert.True(policy.IsAllowed("other", IPAddress.Parse("10.30.1.1")));
            Assert.False(policy.IsAllowed("other", IPAddress.Parse("10.31.1.1")));
        }

        Assert.False(ScanTargetPolicy.FromConfiguration(new ConfigurationBuilder().Build()).HasAllowList);
    }

    internal static Func<string, CancellationToken, Task<IPAddress[]>> Resolver(params (string Host, string Address)[] entries) =>
        Resolver(entries.Select(entry => (entry.Host, new[] { entry.Address })).ToArray());

    internal static Func<string, CancellationToken, Task<IPAddress[]>> Resolver((string Host, string A, string B) entry) =>
        Resolver((entry.Host, new[] { entry.A, entry.B }));

    internal static Func<string, CancellationToken, Task<IPAddress[]>> Resolver(params (string Host, string[] Addresses)[] entries)
    {
        var table = entries.ToDictionary(entry => entry.Host, entry => entry.Addresses.Select(IPAddress.Parse).ToArray(),
            StringComparer.OrdinalIgnoreCase);

        return (host, _) => table.TryGetValue(host, out var addresses)
            ? Task.FromResult(addresses)
            : throw new SocketException((int)SocketError.HostNotFound);
    }
}
