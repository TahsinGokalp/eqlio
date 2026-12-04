using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Eqlio.Core.Network;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eqlio.Scanner.Network;

/// <summary>
/// A small HTTP proxy on the loopback interface that the scanning browser sends all its traffic through.
/// It resolves each host itself, checks the addresses with <see cref="ScanTargetPolicy"/> and connects to exactly
/// the addresses it checked. Because every connection passes through here, the check also covers redirects,
/// requests the page makes on its own (images, scripts, fetch, WebSocket) and DNS rebinding.
/// </summary>
/// <remarks>
/// HTTPS and WebSocket traffic arrives as <c>CONNECT</c> and is tunnelled without being decrypted. Plain HTTP
/// requests are forwarded one per connection, so a kept-alive connection cannot be reused for another host.
/// </remarks>
public sealed class FilteringProxy : IAsyncDisposable
{
    private const int MaxHeadLength = 64 * 1024;
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan HeadTimeout = TimeSpan.FromSeconds(30);

    private readonly ScanTargetPolicy _policy;
    private readonly ILogger _logger;
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _stopping = new();
    private readonly ConcurrentDictionary<Task, byte> _connections = new();
    private readonly ConcurrentQueue<TargetDecision> _blocked = new();
    private readonly Task _acceptLoop;

    private FilteringProxy(ScanTargetPolicy policy, ILogger? logger)
    {
        _policy = policy;
        _logger = logger ?? NullLogger.Instance;
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        _acceptLoop = AcceptAsync();
    }

    public static FilteringProxy Start(ScanTargetPolicy policy, ILogger? logger = null) => new(policy, logger);

    /// <summary>The proxy address to hand to the browser, for example <c>http://127.0.0.1:41234</c>.</summary>
    public string Address => $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";

    /// <summary>Hosts that were refused so far, in order.</summary>
    public IReadOnlyCollection<TargetDecision> Blocked => _blocked;

    /// <summary>The refusal for a host, if the proxy refused it.</summary>
    public TargetDecision? FindBlocked(string host)
    {
        host = host.Trim('[', ']').TrimEnd('.');
        return _blocked.FirstOrDefault(decision => string.Equals(decision.Host, host, StringComparison.OrdinalIgnoreCase));
    }

    private async Task AcceptAsync()
    {
        while (!_stopping.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await _listener.AcceptTcpClientAsync(_stopping.Token);
            }
            catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException or SocketException)
            {
                return;
            }

            var task = HandleAsync(client);
            _connections.TryAdd(task, 0);
            _ = task.ContinueWith(done => _connections.TryRemove(done, out _), TaskScheduler.Default);
        }
    }

    private async Task HandleAsync(TcpClient client)
    {
        using var _ = client;
        client.NoDelay = true;
        var clientStream = client.GetStream();

        try
        {
            using var headTimeout = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token);
            headTimeout.CancelAfter(HeadTimeout);

            var (head, extra) = await ReadHeadAsync(clientStream, headTimeout.Token);
            if (head is null)
            {
                return;
            }

            var lines = head.Split("\r\n");
            var requestLine = lines[0].Split(' ');
            if (requestLine.Length != 3)
            {
                await RespondAsync(clientStream, 400, "Bad Request", "Malformed request.");
                return;
            }

            var (method, target, version) = (requestLine[0], requestLine[1], requestLine[2]);

            if (method.Equals("CONNECT", StringComparison.OrdinalIgnoreCase))
            {
                await TunnelAsync(clientStream, target, extra);
            }
            else
            {
                await ForwardAsync(clientStream, method, target, version, lines, extra);
            }
        }
        catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
        {
            // The browser or the site closed the connection, or the scan ended.
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Scan proxy connection failed");
        }
    }

    private async Task TunnelAsync(NetworkStream clientStream, string authority, byte[] extra)
    {
        if (!TrySplitAuthority(authority, defaultPort: 443, out var host, out var port))
        {
            await RespondAsync(clientStream, 400, "Bad Request", "Malformed CONNECT target.");
            return;
        }

        var via = _policy.Outbound.For(host, port, secure: true);
        using var upstream = await ConnectAsync(clientStream, host, port, via);
        if (upstream is null)
        {
            return;
        }

        if (via is not null && !await OpenTunnelAsync(clientStream, upstream.GetStream(), host, port, via))
        {
            return;
        }

        var established = "HTTP/1.1 200 Connection established\r\n\r\n"u8.ToArray();
        await clientStream.WriteAsync(established, _stopping.Token);

        var upstreamStream = upstream.GetStream();
        if (extra.Length > 0)
        {
            await upstreamStream.WriteAsync(extra, _stopping.Token);
        }

        await PipeAsync(clientStream, upstreamStream);
    }

    private async Task ForwardAsync(
        NetworkStream clientStream, string method, string target, string version, string[] lines, byte[] extra)
    {
        if (!Uri.TryCreate(target, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttp)
        {
            await RespondAsync(clientStream, 400, "Bad Request", "Only http requests can be forwarded.");
            return;
        }

        var via = _policy.Outbound.For(uri.IdnHost, uri.Port, secure: false);
        using var upstream = await ConnectAsync(clientStream, uri.IdnHost, uri.Port, via);
        if (upstream is null)
        {
            return;
        }

        // A proxy takes the full address; a site only the path.
        var request = new StringBuilder();
        request.Append(method).Append(' ').Append(via is null ? uri.PathAndQuery : uri.AbsoluteUri).Append(' ')
            .Append(version).Append("\r\n");
        if (via is not null)
        {
            request.Append(OutboundProxy.AuthorizationHeader(via));
        }

        foreach (var line in lines.Skip(1))
        {
            if (line.Length == 0 || IsHopByHop(line))
            {
                continue;
            }

            request.Append(line).Append("\r\n");
        }

        request.Append("Connection: close\r\n\r\n");

        var upstreamStream = upstream.GetStream();
        await upstreamStream.WriteAsync(Encoding.Latin1.GetBytes(request.ToString()), _stopping.Token);
        if (extra.Length > 0)
        {
            await upstreamStream.WriteAsync(extra, _stopping.Token);
        }

        // Rewrite the response head so the browser does not reuse this connection for another host.
        var uploading = clientStream.CopyToAsync(upstreamStream, _stopping.Token);
        var (responseHead, body) = await ReadHeadAsync(upstreamStream, _stopping.Token);
        if (responseHead is null)
        {
            return;
        }

        var response = new StringBuilder();
        foreach (var line in responseHead.Split("\r\n"))
        {
            if (line.Length == 0 || IsHopByHop(line))
            {
                continue;
            }

            response.Append(line).Append("\r\n");
        }

        response.Append("Connection: close\r\nProxy-Connection: close\r\n\r\n");
        await clientStream.WriteAsync(Encoding.Latin1.GetBytes(response.ToString()), _stopping.Token);
        await clientStream.WriteAsync(body, _stopping.Token);

        // Done when the site closes the connection, or when the browser does after reading the response.
        var downloading = upstreamStream.CopyToAsync(clientStream, _stopping.Token);
        await Task.WhenAny(downloading, uploading);
    }

    /// <summary>
    /// Checks the host and connects to one of the checked addresses, or to the organisation's proxy when
    /// <paramref name="via"/> is given; otherwise answers 403 or 502 and returns null.
    /// </summary>
    private async Task<TcpClient?> ConnectAsync(NetworkStream clientStream, string host, int port, Uri? via)
    {
        var decision = await _policy.CheckHostAsync(host, _stopping.Token);
        if (!decision.Allowed)
        {
            _blocked.Enqueue(decision);
            _logger.LogInformation("Blocked a scan request to {Host}: {Reason}", decision.Host, decision.Reason);
            await RespondAsync(clientStream, 403, "Forbidden", decision.Reason ?? "This address cannot be scanned.");
            return null;
        }

        var upstream = new TcpClient(AddressFamily.InterNetworkV6) { NoDelay = true };
        upstream.Client.DualMode = true;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token);
            timeout.CancelAfter(ConnectTimeout);
            if (via is null)
            {
                await upstream.ConnectAsync(decision.Addresses, port, timeout.Token);
            }
            else
            {
                // The proxy is the operator's own setting, so its address is not checked.
                var proxyAddresses = await Dns.GetHostAddressesAsync(via.IdnHost, timeout.Token);
                await upstream.ConnectAsync(proxyAddresses, via.Port, timeout.Token);
            }

            return upstream;
        }
        catch (Exception exception) when (exception is SocketException or OperationCanceledException)
        {
            upstream.Dispose();
            if (_stopping.IsCancellationRequested)
            {
                throw;
            }

            await RespondAsync(clientStream, 502, "Bad Gateway", $"Could not connect to {host}.");
            return null;
        }
    }

    /// <summary>Asks the organisation's proxy for a tunnel to the checked host; answers 502 and returns false if it refuses.</summary>
    private async Task<bool> OpenTunnelAsync(NetworkStream clientStream, NetworkStream proxyStream, string host, int port, Uri via)
    {
        var authority = host.Contains(':') ? $"[{host}]:{port}" : $"{host}:{port}";
        var request = $"CONNECT {authority} HTTP/1.1\r\nHost: {authority}\r\n{OutboundProxy.AuthorizationHeader(via)}\r\n";
        await proxyStream.WriteAsync(Encoding.Latin1.GetBytes(request), _stopping.Token);

        using var headTimeout = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token);
        headTimeout.CancelAfter(HeadTimeout);
        var (head, _) = await ReadHeadAsync(proxyStream, headTimeout.Token);
        var status = head?.Split("\r\n")[0].Split(' ') is [_, var code, ..] ? code : null;
        if (status is not null && status.StartsWith('2'))
        {
            return true;
        }

        _logger.LogWarning("The outgoing proxy refused a tunnel to {Host}: {Status}", host, status ?? "no answer");
        await RespondAsync(clientStream, 502, "Bad Gateway", $"The outgoing proxy refused the connection to {host}.");
        return false;
    }

    private async Task PipeAsync(Stream a, Stream b)
    {
        var first = await Task.WhenAny(a.CopyToAsync(b, _stopping.Token), b.CopyToAsync(a, _stopping.Token));
        await first;
    }

    private static async Task<(string? Head, byte[] Extra)> ReadHeadAsync(Stream stream, CancellationToken cancellationToken)
    {
        var buffer = new byte[MaxHeadLength];
        var length = 0;
        while (length < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(length), cancellationToken);
            if (read == 0)
            {
                return (null, []);
            }

            var searchFrom = Math.Max(0, length - 3);
            length += read;

            var end = buffer.AsSpan(searchFrom, length - searchFrom).IndexOf("\r\n\r\n"u8);
            if (end >= 0)
            {
                end += searchFrom;
                var head = Encoding.Latin1.GetString(buffer, 0, end);
                var extra = buffer[(end + 4)..length];
                return (head, extra);
            }
        }

        return (null, []);
    }

    private static bool IsHopByHop(string headerLine)
    {
        var colon = headerLine.IndexOf(':');
        if (colon <= 0)
        {
            return false;
        }

        var name = headerLine[..colon].Trim();
        return name.Equals("Connection", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("Proxy-Connection", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("Keep-Alive", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("Proxy-Authorization", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TrySplitAuthority(string authority, int defaultPort, out string host, out int port)
    {
        host = authority;
        port = defaultPort;

        if (!Uri.TryCreate($"http://{authority}", UriKind.Absolute, out var uri) || uri.PathAndQuery != "/")
        {
            return false;
        }

        host = uri.IdnHost;
        port = authority.EndsWith(":" + uri.Port, StringComparison.Ordinal) ? uri.Port : defaultPort;
        return host.Length > 0;
    }

    private async Task RespondAsync(NetworkStream stream, int status, string phrase, string message)
    {
        var body = Encoding.UTF8.GetBytes(message);
        var head = $"HTTP/1.1 {status} {phrase}\r\nContent-Type: text/plain; charset=utf-8\r\n" +
                   $"Content-Length: {body.Length}\r\nConnection: close\r\nProxy-Connection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head), _stopping.Token);
        await stream.WriteAsync(body, _stopping.Token);
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        _listener.Stop();

        try
        {
            await Task.WhenAll([_acceptLoop, .. _connections.Keys]).WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (Exception)
        {
            // Connections end with cancellation; nothing to report.
        }

        _listener.Dispose();
        _stopping.Dispose();
    }
}
