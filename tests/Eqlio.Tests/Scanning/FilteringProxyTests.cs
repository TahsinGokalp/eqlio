using System.Net;
using System.Net.Sockets;
using System.Text;
using Eqlio.Core.Network;
using Eqlio.Scanner.Network;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using static Eqlio.Tests.Scanning.ScanTargetPolicyTests;

namespace Eqlio.Tests.Scanning;

/// <summary>
/// The proxy in front of the scanning browser, exercised with an HTTP client and a site on the loopback interface.
/// Names ending in <c>.test</c> resolve to that site through a fake resolver.
/// </summary>
public sealed class FilteringProxyTests : IAsyncLifetime
{
    private WebApplication _site = null!;
    private int _port;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _site = builder.Build();
        _site.MapGet("/", () => "hello");
        _site.MapGet("/to/{host}", (string host) => Results.Redirect($"http://{host}:{_port}/"));
        await _site.StartAsync();

        var address = _site.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        _port = new Uri(address).Port;
    }

    public async Task DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Requests_to_the_loopback_interface_are_refused_by_default()
    {
        await using var proxy = FilteringProxy.Start(new ScanTargetPolicy());
        using var client = ClientThrough(proxy);

        var response = await client.GetAsync($"http://127.0.0.1:{_port}/");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("cannot be scanned", await response.Content.ReadAsStringAsync());
        Assert.NotNull(proxy.FindBlocked("127.0.0.1"));
    }

    [Fact]
    public async Task Names_resolving_to_internal_addresses_are_refused()
    {
        await using var proxy = FilteringProxy.Start(new ScanTargetPolicy(resolve: Resolver(("site.test", "127.0.0.1"))));
        using var client = ClientThrough(proxy);

        var response = await client.GetAsync($"http://site.test:{_port}/");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Allowed_internal_targets_are_forwarded()
    {
        await using var proxy = FilteringProxy.Start(new ScanTargetPolicy(["127.0.0.1"]));
        using var client = ClientThrough(proxy);

        var first = await client.GetStringAsync($"http://127.0.0.1:{_port}/");
        var second = await client.GetStringAsync($"http://127.0.0.1:{_port}/");

        Assert.Equal("hello", first);
        Assert.Equal("hello", second);
        Assert.Empty(proxy.Blocked);
    }

    [Fact]
    public async Task A_redirect_to_an_internal_address_is_refused()
    {
        // "public.test" stands for an outside site; it is on the allow list only because the test site is local.
        var policy = new ScanTargetPolicy(
            ["public.test"],
            Resolver(("public.test", "127.0.0.1"), ("internal.test", "127.0.0.1")));
        await using var proxy = FilteringProxy.Start(policy);
        using var client = ClientThrough(proxy);

        var response = await client.GetAsync($"http://public.test:{_port}/to/internal.test");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("internal.test", response.RequestMessage!.RequestUri!.Host);
        Assert.NotNull(proxy.FindBlocked("internal.test"));
        Assert.Null(proxy.FindBlocked("public.test"));
    }

    [Fact]
    public async Task A_refused_tunnel_fails_the_https_request()
    {
        await using var proxy = FilteringProxy.Start(new ScanTargetPolicy());
        using var client = ClientThrough(proxy);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("https://169.254.169.254/latest/meta-data/"));

        Assert.NotNull(proxy.FindBlocked("169.254.169.254"));
    }

    [Fact]
    public async Task Allowed_tunnels_connect_to_the_checked_address()
    {
        var policy = new ScanTargetPolicy(["site.test"], Resolver(("site.test", "127.0.0.1")));
        await using var proxy = FilteringProxy.Start(policy);

        using var socket = new TcpClient();
        await socket.ConnectAsync(IPAddress.Loopback, new Uri(proxy.Address).Port);
        var stream = socket.GetStream();

        await stream.WriteAsync(Encoding.ASCII.GetBytes($"CONNECT site.test:{_port} HTTP/1.1\r\nHost: site.test:{_port}\r\n\r\n"));
        var established = await ReadUntilAsync(stream, "\r\n\r\n");
        Assert.StartsWith("HTTP/1.1 200", established);

        await stream.WriteAsync(Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: site.test\r\nConnection: close\r\n\r\n"));
        var response = await ReadUntilAsync(stream, "hello");
        Assert.StartsWith("HTTP/1.1 200", response);
    }

    [Fact]
    public async Task Checked_requests_are_passed_on_through_the_organisations_proxy()
    {
        await using var upstream = new FakeUpstreamProxy();
        var policy = new ScanTargetPolicy(resolve: Resolver(("public.test", "93.184.216.34")))
        {
            Outbound = OutboundProxy.Create(upstream.Address, upstream.Address, null),
        };
        await using var proxy = FilteringProxy.Start(policy);
        using var client = ClientThrough(proxy);

        var body = await client.GetStringAsync("http://public.test/page?x=1");

        Assert.Equal("via proxy", body);
        var request = Assert.Single(upstream.Requests);
        Assert.StartsWith("GET http://public.test/page?x=1 HTTP/1.1\r\n", request);
        Assert.Contains($"Proxy-Authorization: Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes("user:secret"))}\r\n", request);
    }

    [Fact]
    public async Task Tunnels_are_opened_through_the_organisations_proxy()
    {
        await using var upstream = new FakeUpstreamProxy();
        var policy = new ScanTargetPolicy(resolve: Resolver(("public.test", "93.184.216.34")))
        {
            Outbound = OutboundProxy.Create(null, upstream.Address, null),
        };
        await using var proxy = FilteringProxy.Start(policy);

        using var socket = new TcpClient();
        await socket.ConnectAsync(IPAddress.Loopback, new Uri(proxy.Address).Port);
        var stream = socket.GetStream();
        await stream.WriteAsync(Encoding.ASCII.GetBytes("CONNECT public.test:443 HTTP/1.1\r\nHost: public.test:443\r\n\r\n"));
        Assert.StartsWith("HTTP/1.1 200", await ReadUntilAsync(stream, "\r\n\r\n"));

        await stream.WriteAsync(Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: public.test\r\n\r\n"));
        Assert.Contains("via proxy", await ReadUntilAsync(stream, "via proxy"));
        Assert.StartsWith("CONNECT public.test:443 HTTP/1.1\r\n", upstream.Requests.First());
    }

    [Fact]
    public async Task A_tunnel_the_organisations_proxy_refuses_fails_with_bad_gateway()
    {
        await using var upstream = new FakeUpstreamProxy { RefuseTunnelsWith = 407 };
        var policy = new ScanTargetPolicy(resolve: Resolver(("public.test", "93.184.216.34")))
        {
            Outbound = OutboundProxy.Create(null, upstream.Address, null),
        };
        await using var proxy = FilteringProxy.Start(policy);

        using var socket = new TcpClient();
        await socket.ConnectAsync(IPAddress.Loopback, new Uri(proxy.Address).Port);
        var stream = socket.GetStream();
        await stream.WriteAsync(Encoding.ASCII.GetBytes("CONNECT public.test:443 HTTP/1.1\r\nHost: public.test:443\r\n\r\n"));

        Assert.StartsWith("HTTP/1.1 502", await ReadUntilAsync(stream, "\r\n\r\n"));
    }

    [Fact]
    public async Task Refused_hosts_never_reach_the_organisations_proxy()
    {
        await using var upstream = new FakeUpstreamProxy();
        var policy = new ScanTargetPolicy { Outbound = OutboundProxy.Create(upstream.Address, upstream.Address, null) };
        await using var proxy = FilteringProxy.Start(policy);
        using var client = ClientThrough(proxy);

        var response = await client.GetAsync($"http://127.0.0.1:{_port}/");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(upstream.Requests);
    }

    [Fact]
    public async Task Hosts_listed_in_no_proxy_are_reached_directly()
    {
        await using var upstream = new FakeUpstreamProxy();
        var policy = new ScanTargetPolicy(["127.0.0.1"])
        {
            Outbound = OutboundProxy.Create(upstream.Address, upstream.Address, "127.0.0.0/8"),
        };
        await using var proxy = FilteringProxy.Start(policy);
        using var client = ClientThrough(proxy);

        Assert.Equal("hello", await client.GetStringAsync($"http://127.0.0.1:{_port}/"));
        Assert.Empty(upstream.Requests);
    }

    private static HttpClient ClientThrough(FilteringProxy proxy) =>
        new(new SocketsHttpHandler
        {
            Proxy = new WebProxy(proxy.Address) { BypassProxyOnLocal = false },
            UseProxy = true,
            AllowAutoRedirect = true,
        })
        { Timeout = TimeSpan.FromSeconds(20) };

    private static async Task<string> ReadUntilAsync(Stream stream, string marker)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var text = new StringBuilder();
        var buffer = new byte[4096];
        while (!text.ToString().Contains(marker, StringComparison.Ordinal))
        {
            var read = await stream.ReadAsync(buffer, timeout.Token);
            if (read == 0)
            {
                break;
            }

            text.Append(Encoding.ASCII.GetString(buffer, 0, read));
        }

        return text.ToString();
    }
}
