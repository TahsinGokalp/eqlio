using Eqlio.Core.Projects;
using Eqlio.Core.Wcag;

namespace Eqlio.Cli;

/// <summary>The options of <c>eqlio scan</c>.</summary>
internal sealed class ScanCommandOptions
{
    public const string DefaultTokenVariable = "EQLIO_TOKEN";

    public Uri? Url { get; set; }

    public Uri? Sitemap { get; set; }

    public bool Crawl { get; set; }

    public int MaxPages { get; set; } = 50;

    public int MaxDepth { get; set; } = 3;

    public List<string> Viewports { get; set; } = [ProjectRules.Desktop];

    public string WcagVersion { get; set; } = "2.2";

    public string WcagLevel { get; set; } = "AA";

    public List<string> Include { get; } = [];

    public List<string> Exclude { get; } = [];

    public string Language { get; set; } = "en";

    public string? JsonPath { get; set; }

    public string? HtmlPath { get; set; }

    public string? MarkdownPath { get; set; }

    /// <summary>Where the pull request comment is written: new, fixed and remaining failures in Markdown.</summary>
    public string? CommentPath { get; set; }

    /// <summary>Language of the comment; null for <see cref="Language"/>.</summary>
    public string? CommentLanguage { get; set; }

    /// <summary>Most new failures (and fixed ones) the comment lists.</summary>
    public int CommentMaxIssues { get; set; } = CommentReport.DefaultMaxIssues;

    /// <summary>Where the full report can be found, linked from the comment, such as the CI run's page.</summary>
    public Uri? ReportUrl { get; set; }

    /// <summary>The baseline file: failures in it do not count towards <see cref="FailOn"/>.</summary>
    public string? BaselinePath { get; set; }

    /// <summary>Write the scan's failures to <see cref="BaselinePath"/> instead of failing on them.</summary>
    public bool UpdateBaseline { get; set; }

    /// <summary>A directory to serve on the loopback interface and scan, such as a site's build output.</summary>
    public string? ServeDirectory { get; set; }

    /// <summary>With <see cref="ServeDirectory"/>: the path of the page to check, or where the crawl starts.</summary>
    public string? ServePath { get; set; }

    /// <summary>With <see cref="ServeDirectory"/>: the path of the sitemap to check.</summary>
    public string? ServeSitemapPath { get; set; }

    /// <summary>With <see cref="ServeDirectory"/>: check every HTML file in it (no page, crawl or sitemap given).</summary>
    public bool ServeAllPages { get; set; }

    /// <summary>With <see cref="ServeDirectory"/>: answer unknown paths without a file extension with <c>index.html</c>.</summary>
    public bool Spa { get; set; }

    /// <summary>With <see cref="ServeDirectory"/>: the path the directory is served under, such as <c>/app/</c>.</summary>
    public string BasePath { get; set; } = "/";

    /// <summary>Set while a directory is served with <see cref="ServeAllPages"/>: the addresses of its HTML files.</summary>
    public List<Uri> Pages { get; } = [];

    /// <summary>Set while a directory is served: turns a page address into the path shown in the results.</summary>
    public Func<string, string>? DisplayUrl { get; set; }

    /// <summary>The least severe failure that makes the exit code 1; null never fails.</summary>
    public string? FailOn { get; set; } = "minor";

    public bool BlockPrivate { get; set; }

    public bool IgnoreRobots { get; set; }

    public bool Keyboard { get; set; }

    public bool Layout { get; set; }

    public bool Quiet { get; set; }

    public bool NoColor { get; set; }

    public Uri? Server { get; set; }

    public Guid? Project { get; set; }

    public string TokenVariable { get; set; } = DefaultTokenVariable;

    public int TimeoutMinutes { get; set; } = 60;

    public double PollSeconds { get; set; } = 3;

    /// <summary>Options given that only a scan without a server uses, to warn about them in server mode.</summary>
    public List<string> StandaloneOnly { get; } = [];
}

/// <summary>Reads the command line by hand: few options, and no package to keep up to date.</summary>
internal static class CliParser
{
    public static readonly string[] Severities = ["critical", "serious", "moderate", "minor"];

    public static readonly IReadOnlyList<string> Languages = Eqlio.Core.Localization.InterfaceLanguages.All;

    /// <summary>Parses the arguments after <c>scan</c>; returns an error message, or null.</summary>
    public static string? Parse(IReadOnlyList<string> args, ScanCommandOptions options)
    {
        string? positional = null;
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            string? inline = null;
            if (arg.StartsWith("--", StringComparison.Ordinal) && arg.IndexOf('=', StringComparison.Ordinal) is var eq and > 0)
            {
                inline = arg[(eq + 1)..];
                arg = arg[..eq];
            }

            string? Value()
            {
                if (inline is not null)
                {
                    return inline;
                }

                if (i + 1 < args.Count)
                {
                    return args[++i];
                }

                return null;
            }

            switch (arg)
            {
                case "--sitemap":
                    var sitemapValue = Value();
                    if (sitemapValue is not null && sitemapValue.StartsWith('/'))
                    {
                        options.ServeSitemapPath = sitemapValue;
                    }
                    else if (!TryUrl(sitemapValue, out var sitemap))
                    {
                        return "--sitemap needs a full http or https address (or, with --serve, a path such as /sitemap.xml).";
                    }
                    else
                    {
                        options.Sitemap = sitemap;
                    }

                    options.StandaloneOnly.Add(arg);
                    break;
                case "--crawl":
                    options.Crawl = true;
                    break;
                case "--max-pages":
                    if (!int.TryParse(Value(), out var maxPages) || maxPages is < 1 or > 10_000)
                    {
                        return "--max-pages needs a number from 1 to 10000.";
                    }

                    options.MaxPages = maxPages;
                    options.StandaloneOnly.Add(arg);
                    break;
                case "--max-depth":
                    if (!int.TryParse(Value(), out var maxDepth) || maxDepth is < 0 or > 50)
                    {
                        return "--max-depth needs a number from 0 to 50.";
                    }

                    options.MaxDepth = maxDepth;
                    options.StandaloneOnly.Add(arg);
                    break;
                case "--viewport":
                    options.Viewports = Value() switch
                    {
                        "desktop" => [ProjectRules.Desktop],
                        "mobile" => [ProjectRules.Mobile],
                        "both" => [ProjectRules.Desktop, ProjectRules.Mobile],
                        _ => [],
                    };
                    if (options.Viewports.Count == 0)
                    {
                        return "--viewport takes desktop, mobile or both.";
                    }

                    options.StandaloneOnly.Add(arg);
                    break;
                case "--wcag":
                    var version = Value();
                    if (version is null || !WcagCatalog.Versions.Contains(version))
                    {
                        return "--wcag takes 2.0, 2.1 or 2.2.";
                    }

                    options.WcagVersion = version;
                    options.StandaloneOnly.Add(arg);
                    break;
                case "--level":
                    var level = Value()?.ToUpperInvariant();
                    if (level is null || !WcagCatalog.Levels.Contains(level))
                    {
                        return "--level takes A, AA or AAA.";
                    }

                    options.WcagLevel = level;
                    options.StandaloneOnly.Add(arg);
                    break;
                case "--include":
                case "--exclude":
                    var pattern = Value();
                    if (pattern is null || !pattern.StartsWith('/'))
                    {
                        return $"{arg} needs a path that starts with /, for example /blog/*.";
                    }

                    (arg == "--include" ? options.Include : options.Exclude).Add(pattern);
                    options.StandaloneOnly.Add(arg);
                    break;
                case "--lang":
                    var language = Value();
                    if (language is null || !Languages.Contains(language))
                    {
                        return $"--lang takes {string.Join(", ", Languages)}.";
                    }

                    options.Language = language;
                    break;
                case "--json":
                    options.JsonPath = Value();
                    if (string.IsNullOrEmpty(options.JsonPath))
                    {
                        return "--json needs a file path, or - for standard output.";
                    }

                    break;
                case "--html":
                    options.HtmlPath = Value();
                    if (string.IsNullOrEmpty(options.HtmlPath) || options.HtmlPath == "-")
                    {
                        return "--html needs a file path.";
                    }

                    break;
                case "--markdown":
                    options.MarkdownPath = Value();
                    if (string.IsNullOrEmpty(options.MarkdownPath))
                    {
                        return "--markdown needs a file path, or - for standard output.";
                    }

                    break;
                case "--comment":
                    options.CommentPath = Value();
                    if (string.IsNullOrEmpty(options.CommentPath))
                    {
                        return "--comment needs a file path, or - for standard output.";
                    }

                    break;
                case "--comment-lang":
                    var commentLanguage = Value();
                    if (commentLanguage is null || !Languages.Contains(commentLanguage))
                    {
                        return $"--comment-lang takes {string.Join(", ", Languages)}.";
                    }

                    options.CommentLanguage = commentLanguage;
                    break;
                case "--comment-max":
                    if (!int.TryParse(Value(), out var commentMax) || commentMax is < 1 or > CommentReport.MostIssues)
                    {
                        return $"--comment-max needs a number from 1 to {CommentReport.MostIssues}.";
                    }

                    options.CommentMaxIssues = commentMax;
                    break;
                case "--report-url":
                    if (!TryUrl(Value(), out var reportUrl))
                    {
                        return "--report-url needs a full http or https address.";
                    }

                    options.ReportUrl = reportUrl;
                    break;
                case "--baseline":
                    options.BaselinePath = Value();
                    if (string.IsNullOrEmpty(options.BaselinePath) || options.BaselinePath == "-")
                    {
                        return "--baseline needs a file path.";
                    }

                    break;
                case "--update-baseline":
                    options.UpdateBaseline = true;
                    break;
                case "--serve":
                    options.ServeDirectory = Value();
                    if (string.IsNullOrEmpty(options.ServeDirectory))
                    {
                        return "--serve needs a directory, for example ./dist.";
                    }

                    if (!Directory.Exists(options.ServeDirectory))
                    {
                        return $"--serve: the directory {options.ServeDirectory} does not exist.";
                    }

                    options.StandaloneOnly.Add(arg);
                    break;
                case "--spa":
                    options.Spa = true;
                    options.StandaloneOnly.Add(arg);
                    break;
                case "--base-path":
                    if (StaticSite.NormalizeBasePath(Value()) is not { } basePath)
                    {
                        return "--base-path needs a path such as /app/, without . or .. segments.";
                    }

                    options.BasePath = basePath;
                    options.StandaloneOnly.Add(arg);
                    break;
                case "--fail-on":
                    var failOn = Value();
                    if (failOn == "none")
                    {
                        options.FailOn = null;
                    }
                    else if (failOn is not null && Severities.Contains(failOn))
                    {
                        options.FailOn = failOn;
                    }
                    else
                    {
                        return "--fail-on takes critical, serious, moderate, minor or none.";
                    }

                    break;
                case "--block-private":
                    options.BlockPrivate = true;
                    options.StandaloneOnly.Add(arg);
                    break;
                case "--ignore-robots":
                    options.IgnoreRobots = true;
                    options.StandaloneOnly.Add(arg);
                    break;
                case "--keyboard":
                    options.Keyboard = true;
                    options.StandaloneOnly.Add(arg);
                    break;
                case "--layout":
                    options.Layout = true;
                    options.StandaloneOnly.Add(arg);
                    break;
                case "--quiet":
                case "-q":
                    options.Quiet = true;
                    break;
                case "--no-color":
                    options.NoColor = true;
                    break;
                case "--server":
                    if (!TryUrl(Value(), out var server))
                    {
                        return "--server needs the full address of the Eqlio installation, for example https://eqlio.example.org.";
                    }

                    options.Server = server;
                    break;
                case "--project":
                    if (!Guid.TryParse(Value(), out var project))
                    {
                        return "--project needs the project's id, as shown in its address in Eqlio.";
                    }

                    options.Project = project;
                    break;
                case "--token-env":
                    var variable = Value();
                    if (string.IsNullOrWhiteSpace(variable))
                    {
                        return "--token-env needs the name of an environment variable.";
                    }

                    options.TokenVariable = variable;
                    break;
                case "--token":
                    return $"The API token is read from an environment variable, so it does not end up in the shell history: set {ScanCommandOptions.DefaultTokenVariable} (or name another variable with --token-env).";
                case "--timeout":
                    if (!int.TryParse(Value(), out var timeout) || timeout is < 1 or > 1440)
                    {
                        return "--timeout needs a number of minutes from 1 to 1440.";
                    }

                    options.TimeoutMinutes = timeout;
                    break;
                case "--poll-seconds":
                    if (!double.TryParse(Value(), System.Globalization.CultureInfo.InvariantCulture, out var poll) || poll is < 0.1 or > 300)
                    {
                        return "--poll-seconds needs a number from 0.1 to 300.";
                    }

                    options.PollSeconds = poll;
                    break;
                default:
                    if (arg.StartsWith('-'))
                    {
                        return $"Unknown option {arg}. Run eqlio scan --help for the list.";
                    }

                    if (positional is not null)
                    {
                        return "Give one address; use --crawl or --sitemap to check more pages.";
                    }

                    positional = arg;
                    break;
            }
        }

        // A directory instead of an address: eqlio scan ./dist serves it as --serve ./dist does.
        // With --serve, a positional starting with / is a page path in the directory.
        if (positional is not null && (options.ServeDirectory is null || !positional.StartsWith('/')) && !TryUrl(positional, out _) &&
            Directory.Exists(positional))
        {
            if (options.ServeDirectory is not null)
            {
                return "Give the directory once: either eqlio scan <directory> or --serve <directory>.";
            }

            options.ServeDirectory = positional;
            positional = null;
        }

        if (options.ServeDirectory is null && (options.Spa || options.BasePath != "/"))
        {
            return "--spa and --base-path work only when a directory is scanned, for example eqlio scan ./dist --spa.";
        }

        if (options.UpdateBaseline && options.BaselinePath is null)
        {
            return "--update-baseline needs --baseline with the file to write.";
        }

        if (new[] { options.JsonPath, options.MarkdownPath, options.CommentPath }.Count(path => path == "-") > 1)
        {
            return "Only one of --json, --markdown and --comment can write to standard output.";
        }

        if (options.ServeDirectory is not null)
        {
            if (options.Server is not null)
            {
                return "A directory works only without --server: its pages are served and checked on this machine.";
            }

            if (options.BlockPrivate)
            {
                return "A directory is served on this machine's loopback address, which --block-private refuses.";
            }

            if (options.Sitemap is not null)
            {
                return "With --serve, give the sitemap as a path in the directory, for example --sitemap /sitemap.xml.";
            }

            if (positional is not null && !positional.StartsWith('/'))
            {
                return "With --serve, give the page as a path in the directory, for example /docs/, or leave it out for /.";
            }

            if (positional is not null && options.BasePath != "/" &&
                !(positional + "/").StartsWith(options.BasePath, StringComparison.Ordinal))
            {
                return $"The page {positional} is outside the base path {options.BasePath}.";
            }

            // Nothing named: every HTML file in the directory, or for a single-page app a crawl from its start page,
            // because its views are routes that only its links lead to.
            options.Crawl |= positional is null && options.ServeSitemapPath is null && options.Spa;
            options.ServeAllPages = positional is null && options.ServeSitemapPath is null && !options.Crawl;
            options.ServePath = positional ?? (options.Crawl ? options.BasePath : null);
            return null;
        }

        if (options.ServeSitemapPath is not null)
        {
            return "--sitemap needs a full http or https address; a path works only with --serve.";
        }

        if (positional is not null)
        {
            if (!TryUrl(positional, out var url))
            {
                return $"{positional} is neither a full http or https address nor a directory.";
            }

            options.Url = url;
        }

        if (options.Server is not null)
        {
            if (options.Project is null)
            {
                return "--server needs --project with the project's id.";
            }

            if (options.Sitemap is not null)
            {
                return "--sitemap works only without --server; a server scan reads the sitemap the project names.";
            }

            if (options.Crawl && options.Url is null)
            {
                return "Without an address the server scans the project's whole site; --crawl is for a crawl from a given address.";
            }

            return null;
        }

        if (options.Project is not null)
        {
            return "--project needs --server.";
        }

        if (options.Url is null && options.Sitemap is null)
        {
            return "Give the address to check, or --sitemap. Run eqlio scan --help for examples.";
        }

        if (options.Crawl && options.Url is null)
        {
            return "--crawl needs a start address.";
        }

        return null;
    }

    private static bool TryUrl(string? value, out Uri url)
    {
        url = null!;
        if (value is null || !Uri.TryCreate(value, UriKind.Absolute, out var parsed) || parsed.Scheme is not ("http" or "https") ||
            string.IsNullOrEmpty(parsed.Host))
        {
            return false;
        }

        url = parsed;
        return true;
    }

    public const string ScanHelp = """
        Usage: eqlio scan <address> [options]
               eqlio scan --sitemap <address> [options]
               eqlio scan <directory> [options]
               eqlio scan [path] --serve <directory> [options]
               eqlio scan [address] --server <address> --project <id> [options]

        Checks web pages for accessibility problems with the same browser and rules as an Eqlio server.
        Without --server, the pages are checked on this machine; nothing is sent anywhere else.

        What to check:
          <address>               The page to check, or with --crawl the page a crawl starts from.
          <directory>             A site's build output, served on this machine's loopback address while the scan
                                  runs; every HTML file in it is checked (or a crawl, or its sitemap).
          --crawl                 Follow links on the same site.
          --sitemap <address>     Check the pages of a sitemap or sitemap index.
          --max-pages <n>         Most pages to check (default 50).
          --max-depth <n>         Most links away from the start page a crawl goes (default 3).
          --include <path>        Only check pages whose path matches, for example /blog/*. Repeatable.
          --exclude <path>        Leave out pages whose path matches. Repeatable.
          --ignore-robots         Do not follow the site's robots.txt in a crawl or sitemap scan.

        How to check:
          --viewport <name>       desktop (default), mobile or both.
          --wcag <version>        2.0, 2.1 or 2.2 (default 2.2).
          --level <level>         A, AA (default) or AAA.
          --keyboard              Also press Tab through each page (keyboard checks).
          --layout                Also narrow, zoom and re-space each page (layout checks).
          --block-private         Refuse internal addresses (localhost, private networks), as a server does.
                                  Off by default: a developer usually checks their own machine.
          --serve <directory>     Serve a directory as <directory> does; the address is then a path in it, such
                                  as /docs/ (without one, every HTML file is checked).
          --spa                   For a single-page app: answer paths without a file extension that are not in the
                                  directory with its index.html; without a page or sitemap, crawls from the start.
          --base-path <path>      Serve the directory under a path, such as /app/, when the site expects one.

        Output:
          --json <file>           Write the results as JSON; - writes them to standard output instead of the summary.
          --html <file>           Write a report as one HTML file.
          --markdown <file>       Write a summary in Markdown, for example for a CI job summary; - for standard output.
          --comment <file>        Write a pull request comment in Markdown: new, fixed and remaining failures by
                                  severity (against --baseline), the first new ones in detail; - for standard output.
          --comment-lang <lang>   Language of the comment (default: as --lang).
          --comment-max <n>       Most new and fixed failures the comment lists (default 10, at most 50).
          --report-url <address>  Link the comment to the full report, such as the CI run's page.
          --lang <language>       Language of rule names, criteria and the report: en (default), tr, de, fr, es, it, nl, pt or pl.
          --fail-on <severity>    Exit with 1 when a failure of this severity or worse is found:
                                  critical, serious, moderate, minor (default) or none.
          --quiet, -q             Do not print progress while pages are checked.
          --no-color              No colours. NO_COLOR in the environment does the same.

        Baseline:
          --baseline <file>       Failures listed in this file are known: only new failures count for --fail-on.
          --update-baseline       Write the scan's failures to the --baseline file (created if missing) and
                                  exit with 0 unless the scan could not be run.

        Scan on a server:
          --server <address>      The Eqlio installation, for example https://eqlio.example.org.
          --project <id>          The project to scan. Without an address its whole site is scanned; with one, that
                                  page, or with --crawl a crawl from it. The project's settings decide the rules.
          --token-env <name>      Environment variable holding the API token (default EQLIO_TOKEN).
          --timeout <minutes>     How long to wait for the scan (default 60).

        Exit codes: 0 no failures at or above --fail-on, 1 failures found, 2 the scan could not be run.

        Examples:
          eqlio scan http://localhost:3000/ --html report.html
          eqlio scan https://example.org/ --crawl --max-pages 20 --fail-on serious --json results.json
          eqlio scan ./dist --baseline accessibility-baseline.json
          eqlio scan ./dist --spa --base-path /app/
          EQLIO_TOKEN=... eqlio scan --server https://eqlio.example.org --project 0193b0e0-0000-7000-8000-000000000000
        """;

    public const string MainHelp = """
        Usage: eqlio <command> [options]

        Commands:
          scan               Check pages for accessibility problems (eqlio scan --help).
          comment            Post a comment written by scan --comment to a pull or merge request, or update the
                             one an earlier run posted (eqlio comment --help).
          install-browsers   Download the browser the scanner uses; needed once before the first scan.
                             Add --with-deps to also install its system libraries (Linux, needs root).
          --version          Show the version.
        """;
}
