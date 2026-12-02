using System.Net;
using System.Net.Sockets;
using System.Text;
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
