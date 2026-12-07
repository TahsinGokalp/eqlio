using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;

namespace Eqlio.Tests.Trackers;

/// <summary>
/// An HTTP server on the loopback interface that plays an issue tracker's API: it records every request and answers
/// with what <see cref="Handle"/> returns for it (404 when it returns nothing).
/// </summary>
internal sealed class FakeTracker : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;

    public FakeTracker()
    {
        _listener.Start();
        _loop = AcceptAsync();
    }

    public sealed record Request(string Method, string Path, IReadOnlyDictionary<string, string> Headers, byte[] RawBody)
    {
        public string Body => Encoding.UTF8.GetString(RawBody);

        public JsonNode Json => JsonNode.Parse(Body)!;

        public string? Header(string name) => Headers.GetValueOrDefault(name.ToLowerInvariant());
    }

    public sealed record Response(int Status, string Body = "", IReadOnlyDictionary<string, string>? Headers = null)
    {
        public static Response Json(JsonNode body, int status = 200) => new(status, body.ToJsonString());
    }

    public string Url => $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";

    public Func<Request, Response?> Handle { get; set; } = _ => null;

    public ConcurrentQueue<Request> Requests { get; } = new();

    public IReadOnlyList<Request> Matching(string method, string pathStart) =>
        [.. Requests.Where(r => r.Method == method && r.Path.StartsWith(pathStart, StringComparison.Ordinal))];

    public async Task<IReadOnlyList<Request>> WaitForAsync(Func<IReadOnlyList<Request>, bool> done, TimeSpan timeout)
    {
        var until = DateTime.UtcNow + timeout;
        while (!done([.. Requests]))
        {
            Assert.True(DateTime.UtcNow < until, $"The tracker got: {string.Join(", ", Requests.Select(r => r.Method + " " + r.Path))}");
            await Task.Delay(100);
        }

        return [.. Requests];
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Stop();
        try
        {
            await _loop;
        }
        catch (Exception exception) when (exception is OperationCanceledException or SocketException or ObjectDisposedException)
        {
        }

        _stop.Dispose();
    }

    private async Task AcceptAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            var client = await _listener.AcceptTcpClientAsync(_stop.Token);
            _ = Task.Run(() => HandleAsync(client));
        }
    }

    private async Task HandleAsync(TcpClient client)
    {
        using var _ = client;
        var stream = client.GetStream();
        var buffer = new List<byte>();
        var one = new byte[1];
        while (await stream.ReadAsync(one) == 1)
        {
            buffer.Add(one[0]);
            if (buffer.Count >= 4 && buffer[^4] == '\r' && buffer[^3] == '\n' && buffer[^2] == '\r' && buffer[^1] == '\n')
            {
                break;
            }
        }

        if (buffer.Count == 0)
        {
            return;
        }

        var lines = Encoding.ASCII.GetString([.. buffer]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        var requestLine = lines[0].Split(' ');
        var headers = new Dictionary<string, string>();
        foreach (var line in lines.Skip(1))
        {
            var parts = line.Split(':', 2);
            headers[parts[0].Trim().ToLowerInvariant()] = parts[1].Trim();
        }

        byte[] body;
        if (headers.GetValueOrDefault("transfer-encoding")?.Contains("chunked", StringComparison.OrdinalIgnoreCase) == true)
        {
            body = await ReadChunkedAsync(stream);
        }
        else
        {
            var length = int.Parse(headers.GetValueOrDefault("content-length") ?? "0");
            body = new byte[length];
            var read = 0;
            while (read < length)
            {
                read += await stream.ReadAsync(body.AsMemory(read));
            }
        }

        var request = new Request(requestLine[0], requestLine[1], headers, body);
        Requests.Enqueue(request);
        Response answer;
        try
        {
            answer = Handle(request) ?? new Response(404, "{\"message\":\"Not Found\"}");
        }
        catch (Exception exception)
        {
            answer = new Response(500, new JsonObject { ["message"] = exception.Message }.ToJsonString());
        }

        var content = Encoding.UTF8.GetBytes(answer.Body);
        var head = new StringBuilder($"HTTP/1.1 {answer.Status} Status\r\nContent-Type: application/json\r\nContent-Length: {content.Length}\r\nConnection: close\r\n");
        foreach (var (name, value) in answer.Headers ?? new Dictionary<string, string>())
        {
            head.Append(name).Append(": ").Append(value).Append("\r\n");
        }

        head.Append("\r\n");
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head.ToString()));
        await stream.WriteAsync(content);
    }

    private static async Task<byte[]> ReadChunkedAsync(NetworkStream stream)
    {
        var result = new List<byte>();
        while (true)
        {
            var sizeLine = await ReadLineAsync(stream);
            var size = Convert.ToInt32(sizeLine.Split(';')[0].Trim(), 16);
            if (size == 0)
            {
                await ReadLineAsync(stream);
                return [.. result];
            }

            var chunk = new byte[size];
            var read = 0;
            while (read < size)
            {
                read += await stream.ReadAsync(chunk.AsMemory(read));
            }

            result.AddRange(chunk);
            await ReadLineAsync(stream);
        }
    }

    private static async Task<string> ReadLineAsync(NetworkStream stream)
    {
        var line = new List<byte>();
        var one = new byte[1];
        while (await stream.ReadAsync(one) == 1)
        {
            if (one[0] == '\n')
            {
                break;
            }

            if (one[0] != '\r')
            {
                line.Add(one[0]);
            }
        }

        return Encoding.ASCII.GetString([.. line]);
    }
}
