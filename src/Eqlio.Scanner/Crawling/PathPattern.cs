using System.Text;
using System.Text.RegularExpressions;

namespace Eqlio.Scanner.Crawling;

/// <summary>
/// A project's include or exclude pattern: a path that starts with <c>/</c> where <c>*</c> stands for any
/// characters. It is matched against the whole path and query string, case-sensitively, so <c>/blog/*</c>
/// matches <c>/blog/</c> and <c>/blog/2026/post?page=2</c> but not <c>/blog</c>.
/// </summary>
public sealed class PathPattern
{
    private readonly Regex _regex;

    public PathPattern(string pattern)
    {
        Text = pattern;
        var builder = new StringBuilder("^");
        foreach (var part in pattern.Split('*'))
        {
            builder.Append(Regex.Escape(part)).Append(".*");
        }

        builder.Length -= 2;
        builder.Append('$');
        _regex = new Regex(builder.ToString(), RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    }

    public string Text { get; }

    public bool IsMatch(string pathAndQuery) => _regex.IsMatch(pathAndQuery);

    public static PathPattern[] ParseAll(IEnumerable<string> patterns) => [.. patterns.Select(p => new PathPattern(p))];
}

/// <summary>The include and exclude patterns of a scan together.</summary>
public sealed class PathFilter(IEnumerable<string> include, IEnumerable<string> exclude)
{
    private readonly PathPattern[] _include = PathPattern.ParseAll(include);
    private readonly PathPattern[] _exclude = PathPattern.ParseAll(exclude);

    /// <summary>Matches an include pattern (or there are none) and no exclude pattern.</summary>
    public bool Allows(Uri uri)
    {
        var path = CrawlUrl.PathAndQuery(uri);
        return (_include.Length == 0 || _include.Any(p => p.IsMatch(path))) && !_exclude.Any(p => p.IsMatch(path));
    }
}
