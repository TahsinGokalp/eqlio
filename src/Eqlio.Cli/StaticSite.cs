using System.Net;
using System.Net.Sockets;

namespace Eqlio.Cli;

/// <summary>
/// Serves a directory, such as a site's build output, on the loopback interface for <c>--serve</c>: files as they
/// are, <c>index.html</c> for a directory, <c>page.html</c> for <c>/page</c>, and <c>404.html</c> (or a short page)
/// with status 404 for anything else. Only GET and HEAD; nothing outside the directory is served.
/// </summary>
internal sealed class StaticSite : IAsyncDisposable
{
    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = "text/html; charset=utf-8",
        [".htm"] = "text/html; charset=utf-8",
        [".css"] = "text/css; charset=utf-8",
        [".js"] = "text/javascript; charset=utf-8",
        [".mjs"] = "text/javascript; charset=utf-8",
        [".json"] = "application/json",
        [".xml"] = "application/xml",
        [".txt"] = "text/plain; charset=utf-8",
        [".svg"] = "image/svg+xml",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".avif"] = "image/avif",
        [".ico"] = "image/x-icon",
        [".woff"] = "font/woff",
        [".woff2"] = "font/woff2",
        [".ttf"] = "font/ttf",
        [".otf"] = "font/otf",
        [".mp4"] = "video/mp4",
        [".webm"] = "video/webm",
        [".vtt"] = "text/vtt; charset=utf-8",
        [".pdf"] = "application/pdf",
        [".wasm"] = "application/wasm",
    };

    private readonly HttpListener _listener;
    private readonly string _root;
    private readonly Task _loop;

    private StaticSite(HttpListener listener, string root, Uri origin)
    {
        _listener = listener;
        _root = root;
        Origin = origin;
        _loop = Task.Run(ServeAsync);
    }

    /// <summary>The site's address, such as <c>http://127.0.0.1:41234/</c>.</summary>
    public Uri Origin { get; }

    public static StaticSite Start(string directory)
    {
        var root = Path.GetFullPath(directory);
        // A free port, then the listener on it; another process taking the port in between is retried.
        for (var attempt = 0; ; attempt++)
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            var listener = new HttpListener();
            var origin = new Uri($"http://127.0.0.1:{port}/");
            listener.Prefixes.Add(origin.AbsoluteUri);
            try
            {
                listener.Start();
                return new StaticSite(listener, root, origin);
            }
            catch (HttpListenerException) when (attempt < 5)
            {
                listener.Close();
            }
        }
    }

    private async Task ServeAsync()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }

            _ = Task.Run(() => RespondAsync(context));
        }
    }

    private async Task RespondAsync(HttpListenerContext context)
    {
        var response = context.Response;
        try
        {
            if (context.Request.HttpMethod is not ("GET" or "HEAD"))
            {
                response.StatusCode = 405;
                response.AddHeader("Allow", "GET, HEAD");
                return;
            }

            var requestPath = context.Request.Url?.AbsolutePath ?? "/";
            if (!requestPath.EndsWith('/') && Inside(Path.Combine(_root, Uri.UnescapeDataString(requestPath).TrimStart('/'))) is { } dir &&
                Directory.Exists(dir))
            {
                // As web servers do, so that relative links in the directory's index page resolve inside it.
                response.StatusCode = 301;
                response.RedirectLocation = requestPath + "/" + context.Request.Url?.Query;
                return;
            }

            var status = 200;
            var file = Find(requestPath);
            if (file is null)
            {
                status = 404;
                file = Inside(Path.Combine(_root, "404.html"));
            }

            response.StatusCode = status;
            response.AddHeader("Cache-Control", "no-store");
            if (file is null)
            {
                var body = "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>Not found</title></head><body><main><h1>Not found</h1></main></body></html>"u8.ToArray();
                response.ContentType = "text/html; charset=utf-8";
                response.ContentLength64 = body.Length;
                if (context.Request.HttpMethod == "GET")
                {
                    await response.OutputStream.WriteAsync(body);
                }

                return;
            }

            response.ContentType = ContentTypes.GetValueOrDefault(Path.GetExtension(file), "application/octet-stream");
            await using var stream = File.OpenRead(file);
            response.ContentLength64 = stream.Length;
            if (context.Request.HttpMethod == "GET")
            {
                await stream.CopyToAsync(response.OutputStream);
            }
        }
        catch (Exception exception) when (exception is IOException or HttpListenerException or UnauthorizedAccessException or ObjectDisposedException)
        {
            // The browser went away or the file could not be read; the page then counts as not checked.
        }
        finally
        {
            try
            {
                response.Close();
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
            }
        }
    }

    /// <summary>The file a request path stands for, or null.</summary>
    internal string? Find(string requestPath)
    {
        var path = Uri.UnescapeDataString(requestPath).Replace('\\', '/');
        if (path.Contains('\0', StringComparison.Ordinal))
        {
            return null;
        }

        var relative = path.TrimStart('/');
        var candidate = Path.Combine(_root, relative);
        if (Inside(candidate) is { } full)
        {
            return Directory.Exists(full) ? Inside(Path.Combine(full, "index.html")) : full;
        }

        return path.EndsWith('/') ? null : Inside(candidate + ".html");
    }

    /// <summary>The path when it is an existing file inside the directory (or the directory itself), otherwise null.</summary>
    private string? Inside(string path)
    {
        var full = Path.GetFullPath(path);
        var rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar) ? _root : _root + Path.DirectorySeparatorChar;
        if (full != _root && !full.StartsWith(rootWithSeparator, StringComparison.Ordinal))
        {
            return null;
        }

        return File.Exists(full) || Directory.Exists(full) ? full : null;
    }

    public async ValueTask DisposeAsync()
    {
        _listener.Stop();
        _listener.Close();
        try
        {
            await _loop;
        }
        catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException)
        {
        }
    }
}
