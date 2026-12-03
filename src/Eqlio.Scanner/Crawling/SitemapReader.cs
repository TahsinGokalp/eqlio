using System.IO.Compression;
using System.Xml;

namespace Eqlio.Scanner.Crawling;

/// <summary>What one sitemap file lists: page addresses (<c>urlset</c>) or further sitemaps (<c>sitemapindex</c>).</summary>
public sealed record SitemapContent(IReadOnlyList<string> Pages, IReadOnlyList<string> Sitemaps);

/// <summary>Reads sitemap files (sitemaps.org protocol), plain or gzip-compressed, without loading them whole.</summary>
public static class SitemapReader
{
    /// <summary>The largest sitemap the protocol allows, uncompressed.</summary>
    public const long MaxLength = 50L * 1024 * 1024;

    /// <param name="stream">The file as downloaded.</param>
    /// <param name="maxEntries">Stop after this many entries.</param>
    public static async Task<SitemapContent> ReadAsync(Stream stream, int maxEntries, CancellationToken cancellationToken)
    {
        var buffered = new BufferedStream(stream, 4096);
        var magic = new byte[2];
        var peeked = await buffered.ReadAsync(magic, cancellationToken);
        Stream source = new PrefixedStream(magic.AsMemory(0, peeked), buffered);
        if (peeked == 2 && magic[0] == 0x1f && magic[1] == 0x8b)
        {
            source = new GZipStream(source, CompressionMode.Decompress);
        }

        await using var limited = new LimitedStream(source, MaxLength);
        using var reader = XmlReader.Create(limited, new XmlReaderSettings
        {
            Async = true,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true,
            IgnoreProcessingInstructions = true,
        });

        var pages = new List<string>();
        var sitemaps = new List<string>();
        var depth = new Stack<string>();

        // Reading an element's content leaves the reader on the next node already, so do not read past it.
        var positioned = false;
        while (positioned || await reader.ReadAsync())
        {
            positioned = false;
            if (reader.EOF)
            {
                break;
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (reader.NodeType == XmlNodeType.Element)
            {
                var name = reader.LocalName;
                if (name == "loc" && depth.Count > 0 && depth.Peek() is "url" or "sitemap")
                {
                    var parent = depth.Peek();
                    var value = (await reader.ReadElementContentAsStringAsync()).Trim();
                    if (value.Length > 0)
                    {
                        (parent == "sitemap" ? sitemaps : pages).Add(value);
                        if (pages.Count + sitemaps.Count >= maxEntries)
                        {
                            break;
                        }
                    }

                    positioned = true;
                    continue;
                }

                if (!reader.IsEmptyElement)
                {
                    depth.Push(name);
                }
            }
            else if (reader.NodeType == XmlNodeType.EndElement && depth.Count > 0)
            {
                depth.Pop();
            }
        }

        // Only "url" entries are pages; "loc" inside image or video extensions is ignored.
        return new SitemapContent(pages, sitemaps);
    }

    /// <summary>Puts bytes already read back in front of the rest of the stream.</summary>
    private sealed class PrefixedStream(ReadOnlyMemory<byte> prefix, Stream inner) : Stream
    {
        private ReadOnlyMemory<byte> _prefix = prefix;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        public override int Read(Span<byte> buffer)
        {
            if (_prefix.Length > 0)
            {
                var n = Math.Min(buffer.Length, _prefix.Length);
                _prefix.Span[..n].CopyTo(buffer);
                _prefix = _prefix[n..];
                return n;
            }

            return inner.Read(buffer);
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_prefix.Length > 0)
            {
                var n = Math.Min(buffer.Length, _prefix.Length);
                _prefix[..n].CopyTo(buffer);
                _prefix = _prefix[n..];
                return n;
            }

            return await inner.ReadAsync(buffer, cancellationToken);
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

/// <summary>Fails once more than a set number of bytes has been read, so a huge or endless body cannot fill memory.</summary>
public sealed class LimitedStream(Stream inner, long limit) : Stream
{
    private long _read;

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));

    public override int Read(Span<byte> buffer) => Count(inner.Read(buffer));

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
        Count(await inner.ReadAsync(buffer, cancellationToken));

    public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        Count(await inner.ReadAsync(buffer.AsMemory(offset, count), cancellationToken));

    private int Count(int read)
    {
        _read += read;
        if (_read > limit)
        {
            throw new InvalidDataException($"The file is larger than {limit} bytes.");
        }

        return read;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            inner.Dispose();
        }

        base.Dispose(disposing);
    }
}
