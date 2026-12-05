using System.Net;
using System.Net.Sockets;

namespace Eqlio.Cli;

/// <summary>
/// Serves a directory, such as a site's build output, on the loopback interface for a directory scan: files as they
/// are, <c>index.html</c> for a directory, <c>page.html</c> for <c>/page</c>, and <c>404.html</c> (or a short page)
/// with status 404 for anything else; with <see cref="Spa"/>, the base path's <c>index.html</c> for a path without a
/// file extension instead. The site may sit under a base path such as <c>/app/</c>. Only GET and HEAD; nothing
/// outside the directory is served, also not through a symbolic link.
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

    private StaticSite(HttpListener listener, string root, Uri origin, string basePath, bool spa)
    {
        _listener = listener;
        _root = root;
        Origin = origin;
        BasePath = basePath;
        Spa = spa;
        _loop = Task.Run(ServeAsync);
    }

    /// <summary>The server's address, such as <c>http://127.0.0.1:41234/</c>.</summary>
    public Uri Origin { get; }

    /// <summary>The path the directory is served under, starting and ending with a slash; <c>/</c> by default.</summary>
    public string BasePath { get; }

    /// <summary>Answer paths without a file extension that are not in the directory with the base path's <c>index.html</c>.</summary>
    public bool Spa { get; }

    /// <summary>The site's address: <see cref="Origin"/> with <see cref="BasePath"/>.</summary>
    public Uri Root => new(Origin, BasePath);

    /// <summary>Turns a base path such as <c>app</c> or <c>/app</c> into <c>/app/</c>; null when it is not a plain path.</summary>
    public static string? NormalizeBasePath(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "/";
        }

        var trimmed = value.Trim().Trim('/');
        if (trimmed.Length == 0)
        {
            return "/";
        }

        var segments = trimmed.Split('/');
        if (segments.Any(segment => segment is "" or "." or ".." || segment.IndexOfAny(['?', '#', '\\', '%', '\0']) >= 0))
        {
            return null;
        }

        return "/" + string.Join('/', segments.Select(Uri.EscapeDataString)) + "/";
    }

    public static StaticSite Start(string directory, string basePath = "/", bool spa = false)
    {
        // Symbolic links in the directory's own path are resolved, so that the check against it compares real paths.
        var root = RealPath(Path.GetFullPath(directory)).TrimEnd(Path.DirectorySeparatorChar);
        if (root.Length == 0)
        {
            root = Path.DirectorySeparatorChar.ToString();
        }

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
                return new StaticSite(listener, root, origin, basePath, spa);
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
            if (requestPath + "/" == BasePath ||
                (!requestPath.EndsWith('/') && Relative(requestPath) is { } relative &&
                 Inside(Path.Combine(_root, relative)) is { } dir && Directory.Exists(dir)))
            {
                // As web servers do, so that relative links in the directory's index page resolve inside it.
                response.StatusCode = 301;
                response.RedirectLocation = requestPath + "/" + context.Request.Url?.Query;
                return;
            }

            var status = 200;
            var file = Find(requestPath);
            if (file is null && Spa && Relative(requestPath) is { } route && !HasExtension(route))
            {
                // A route of a single-page app: the app's page, which reads the address and shows the view.
                file = Inside(Path.Combine(_root, "index.html"));
            }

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
        if (Relative(requestPath) is not { } relative)
        {
            return null;
        }

        var candidate = Path.Combine(_root, relative);
        if (Inside(candidate) is { } full)
        {
            return Directory.Exists(full) ? Inside(Path.Combine(full, "index.html")) : full;
        }

        return relative.Length == 0 || relative.EndsWith('/') ? null : Inside(candidate + ".html");
    }

    /// <summary>
    /// The HTML pages in the directory as paths on the site, such as <c>/</c>, <c>/docs/</c> and <c>/about.html</c>,
    /// in a stable order. Hidden files and directories (starting with a dot) and symbolic links are left out, so that
    /// a link cannot lead the search out of the directory or round in a loop.
    /// </summary>
    public IReadOnlyList<string> HtmlPages()
    {
        var pages = new List<string>();
        var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.ReparsePoint, IgnoreInaccessible = true };
        foreach (var file in Directory.EnumerateFiles(_root, "*", options))
        {
            var extension = Path.GetExtension(file);
            if (!extension.Equals(".html", StringComparison.OrdinalIgnoreCase) && !extension.Equals(".htm", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var relative = Path.GetRelativePath(_root, file).Replace(Path.DirectorySeparatorChar, '/');
            var segments = relative.Split('/');
            if (segments.Any(segment => segment.StartsWith('.')) || Inside(file) is null)
            {
                continue;
            }

            // A directory's index page is its address, as links to it are written.
            var name = segments[^1];
            var path = name.Equals("index.html", StringComparison.Ordinal)
                ? string.Join('/', segments[..^1].Select(Uri.EscapeDataString)) + (segments.Length > 1 ? "/" : string.Empty)
                : string.Join('/', segments.Select(Uri.EscapeDataString));
            pages.Add(BasePath + path);
        }

        return [.. pages.Order(StringComparer.Ordinal)];
    }

    /// <summary>The request path below the base path, unescaped and without the leading slash; null outside it.</summary>
    private string? Relative(string requestPath)
    {
        var path = Uri.UnescapeDataString(requestPath).Replace('\\', '/');
        var basePath = Uri.UnescapeDataString(BasePath);
        if (path.Contains('\0', StringComparison.Ordinal) || !(path + "/").StartsWith(basePath, StringComparison.Ordinal))
        {
            return null;
        }

        return path.Length < basePath.Length ? string.Empty : path[basePath.Length..];
    }

    private static bool HasExtension(string relative)
    {
        var slash = relative.LastIndexOf('/');
        return relative.LastIndexOf('.') > slash;
    }

    /// <summary>
    /// The path when it is an existing file inside the directory (or the directory itself), otherwise null. Symbolic
    /// links are followed first, so that a link inside the directory cannot reach a file outside it.
    /// </summary>
    private string? Inside(string path)
    {
        var full = Path.GetFullPath(path);
        if (!Within(full) || !(File.Exists(full) || Directory.Exists(full)))
        {
            return null;
        }

        return Within(RealPath(full)) ? full : null;
    }

    private bool Within(string full)
    {
        var rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar) ? _root : _root + Path.DirectorySeparatorChar;
        return full == _root || full.StartsWith(rootWithSeparator, StringComparison.Ordinal);
    }

    /// <summary>An existing path with every symbolic link along it resolved.</summary>
    private static string RealPath(string full)
    {
        var root = Path.GetPathRoot(full) ?? string.Empty;
        var current = root;
        var parts = full[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < parts.Length; i++)
        {
            var next = Path.Combine(current, parts[i]);
            FileSystemInfo info = Directory.Exists(next) ? new DirectoryInfo(next) : new FileInfo(next);
            if (info.Exists && info.LinkTarget is not null && info.ResolveLinkTarget(returnFinalTarget: true) is { } target)
            {
                next = Path.GetFullPath(target.FullName);
            }

            current = next;
        }

        return current;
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
