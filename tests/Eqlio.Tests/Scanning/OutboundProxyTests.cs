using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Eqlio.Scanner.Network;

namespace Eqlio.Tests.Scanning;

public sealed class OutboundProxyTests
{
    [Fact]
    public void No_variables_means_no_proxy()
    {
        var proxy = OutboundProxy.FromEnvironment(_ => null);

        Assert.False(proxy.IsConfigured);
        Assert.Null(proxy.For("example.org", 443, secure: true));
    }

    [Fact]
    public void Variables_are_read_in_either_case_and_all_proxy_is_the_fallback()
    {
        var variables = new Dictionary<string, string>
        {
            ["https_proxy"] = "proxy.example.org:3128",
            ["ALL_PROXY"] = "http://fallback.example.org:8080",
        };
        var proxy = OutboundProxy.FromEnvironment(name => variables.GetValueOrDefault(name));

        Assert.Equal("http://proxy.example.org:3128/", proxy.For("example.org", 443, secure: true)?.ToString());
        Assert.Equal("http://fallback.example.org:8080/", proxy.For("example.org", 80, secure: false)?.ToString());
    }

    [Theory]
    [InlineData("example.org", 443, true)]
    [InlineData("www.example.org", 443, true)]
    [InlineData("notexample.org", 443, false)]
    [InlineData("intranet.corp", 443, true)]
    [InlineData("10.1.2.3", 443, true)]
    [InlineData("10.2.0.1", 443, false)]
    [InlineData("fd00::5", 443, true)]
    [InlineData("ports.test", 8443, true)]
    [InlineData("ports.test", 443, false)]
    public void No_proxy_entries_match_names_subdomains_networks_and_ports(string host, int port, bool direct)
    {
        var proxy = OutboundProxy.Create(null, "http://proxy:3128", "example.org, .corp,10.1.0.0/16,[fd00::5], ports.test:8443");

        Assert.Equal(direct, proxy.For(host, port, secure: true) is null);
    }

    [Fact]
    public void A_star_bypasses_the_proxy_for_everything()
    {
        Assert.Null(OutboundProxy.Create("http://proxy:3128", null, "*").For("example.org", 80, secure: false));
    }

    [Fact]
    public void Other_schemes_are_refused_at_start_up()
    {
        Assert.Throws<InvalidOperationException>(() => OutboundProxy.Create(null, "socks5://proxy:1080", null));
    }

    [Fact]
    public void Credentials_in_the_address_become_a_basic_authorization_header()
    {
        var header = OutboundProxy.AuthorizationHeader(new Uri("http://scan%40corp:p%3Ass@proxy:3128"));

        Assert.Equal($"Proxy-Authorization: Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes("scan@corp:p:ss"))}\r\n", header);
    }
}

/// <summary>
/// A stand-in for an organisation's proxy: it records the head of every request and answers each with
/// <c>via proxy</c>, after a <c>200</c> for <c>CONNECT</c>.
/// </summary>
public sealed class FakeUpstreamProxy : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stopping = new();
    private readonly Task _loop;

    public FakeUpstreamProxy()
    {
        _listener.Start();
        _loop = AcceptAsync();
    }

    public string Address => $"http://user:secret@127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";

    public ConcurrentQueue<string> Requests { get; } = new();

    /// <summary>When set, <c>CONNECT</c> is answered with this status instead of 200.</summary>
    public int? RefuseTunnelsWith { get; set; }

    private async Task AcceptAsync()
    {
        while (!_stopping.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await _listener.AcceptTcpClientAsync(_stopping.Token);
            }
            catch (Exception)
            {
                return;
            }

            _ = Task.Run(() => HandleAsync(client));
        }
    }

    private async Task HandleAsync(TcpClient client)
    {
        using var _ = client;
        var stream = client.GetStream();
        try
        {
            var head = await ReadHeadAsync(stream);
            Requests.Enqueue(head);
            if (head.StartsWith("CONNECT", StringComparison.Ordinal))
            {
                if (RefuseTunnelsWith is { } status)
                {
                    await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status} Refused\r\nContent-Length: 0\r\n\r\n"));
                    return;
                }

                await stream.WriteAsync("HTTP/1.1 200 Connection established\r\n\r\n"u8.ToArray());
                Requests.Enqueue(await ReadHeadAsync(stream));
            }

            await stream.WriteAsync("HTTP/1.1 200 OK\r\nContent-Length: 9\r\nConnection: close\r\n\r\nvia proxy"u8.ToArray());
        }
        catch (IOException)
        {
        }
    }

    private static async Task<string> ReadHeadAsync(NetworkStream stream)
    {
        var text = new StringBuilder();
        var buffer = new byte[1];
        while (!text.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
        {
            if (await stream.ReadAsync(buffer) == 0)
            {
                break;
            }

            text.Append((char)buffer[0]);
        }

        return text.ToString();
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        _listener.Stop();
        await _loop;
        _listener.Dispose();
    }
}
