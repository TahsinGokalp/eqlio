using Eqlio.Core.Network;
using Eqlio.Core.Scans;
using Eqlio.Scanner;
using Eqlio.Scanner.Standalone;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eqlio.Cli;

/// <summary>The command line: <c>eqlio scan</c> and <c>eqlio install-browsers</c>.</summary>
internal static class CliApp
{
    public const int Clean = 0;
    public const int ThresholdExceeded = 1;
    public const int Error = 2;

    /// <summary>Where the process's surroundings come from, so tests can replace them.</summary>
    internal sealed record CliEnvironment(
        TextWriter Out,
        TextWriter Err,
        Func<string, string?> Variable,
        bool OutputRedirected,
        HttpMessageHandler? ServerHandler = null,
        Action<Uri>? SiteStarted = null);

    public static Task<int> RunAsync(string[] args, CancellationToken cancellationToken) =>
        RunAsync(args, new CliEnvironment(Console.Out, Console.Error, Environment.GetEnvironmentVariable, Console.IsOutputRedirected), cancellationToken);

    public static async Task<int> RunAsync(string[] args, CliEnvironment env, CancellationToken cancellationToken)
    {
        switch (args)
        {
            case [] or ["--help"] or ["-h"] or ["help"]:
                env.Out.WriteLine(CliParser.MainHelp);
                return args.Length == 0 ? Error : Clean;
            case ["--version"]:
                env.Out.WriteLine(typeof(CliApp).Assembly.GetName().Version?.ToString(3));
                return Clean;
            case ["install-browsers", .. var rest]:
                return InstallBrowsers(rest, env);
            case ["scan", .. var rest] when rest.Contains("--help") || rest.Contains("-h"):
                env.Out.WriteLine(CliParser.ScanHelp);
                return Clean;
            case ["scan", .. var rest]:
                return await ScanAsync(rest, env, cancellationToken);
            case ["comment", .. var rest] when rest.Contains("--help") || rest.Contains("-h"):
                env.Out.WriteLine(CommentPoster.Help);
                return Clean;
            case ["comment", .. var rest]:
                return await CommentPoster.RunAsync(rest, env, cancellationToken);
            default:
                env.Err.WriteLine($"Unknown command {args[0]}.");
                env.Err.WriteLine(CliParser.MainHelp);
                return Error;
        }
    }

    private static int InstallBrowsers(string[] rest, CliEnvironment env)
    {
        if (rest.Any(arg => arg != "--with-deps"))
        {
            env.Err.WriteLine("install-browsers takes only --with-deps.");
            return Error;
        }

        // Scans run headless, so the smaller headless shell is enough, as in the worker image.
        string[] install = rest.Length > 0
            ? ["install", "--with-deps", "--only-shell", "chromium"]
            : ["install", "--only-shell", "chromium"];
        var code = Microsoft.Playwright.Program.Main(install);
        if (code != 0)
        {
            env.Err.WriteLine("The browser could not be installed. On Linux, missing system libraries are installed with: eqlio install-browsers --with-deps (as root).");
            return Error;
        }

        return Clean;
    }

    private static async Task<int> ScanAsync(string[] args, CliEnvironment env, CancellationToken cancellationToken)
    {
        var options = new ScanCommandOptions();
        if (CliParser.Parse(args, options) is { } problem)
        {
            env.Err.WriteLine(problem);
            return Error;
        }

        // Colour only repeats what the words say; it is left out when asked, when the output is not a terminal,
        // and for terminals that cannot show it (https://no-color.org).
        var color = !options.NoColor && !env.OutputRedirected && string.IsNullOrEmpty(env.Variable("NO_COLOR")) &&
                    env.Variable("TERM") != "dumb" && options.JsonPath != "-";
        var progress = env.Err;
        var quiet = options.Quiet;

        CliReport report;
        StaticSite? site = null;
        try
        {
            // Read first, so a missing or broken baseline stops the run before any page is opened.
            IReadOnlyList<BaselineEntry>? known = null;
            if (options.BaselinePath is { } baselinePath && !(options.UpdateBaseline && !File.Exists(baselinePath)))
            {
                known = await BaselineFile.ReadAsync(baselinePath, cancellationToken);
            }

            if (options.ServeDirectory is { } directory)
            {
                site = StaticSite.Start(directory, options.BasePath, options.Spa);
                env.SiteStarted?.Invoke(site.Origin);
                var origin = site.Origin.GetLeftPart(UriPartial.Authority);
                options.DisplayUrl = url => url.StartsWith(origin + "/", StringComparison.Ordinal) ? url[origin.Length..] : url;
                options.Url = options.ServePath is { } path ? new Uri(site.Origin, path) : null;
                options.Sitemap = options.ServeSitemapPath is { } sitemapPath ? new Uri(site.Origin, sitemapPath) : null;
                if (options.ServeAllPages)
                {
                    options.Pages.AddRange(site.HtmlPages().Select(page => new Uri(site.Origin, page)));
                    if (options.Pages.Count == 0)
                    {
                        throw new CliException($"There are no HTML files in {directory}.");
                    }
                }

                if (!quiet)
                {
                    env.Err.WriteLine(options.ServeAllPages
                        ? $"Serving {Path.GetFullPath(directory)} at {site.Root} and checking its {options.Pages.Count} HTML files"
                        : $"Serving {Path.GetFullPath(directory)} at {site.Root}");
                }
            }

            report = options.Server is not null
                ? await ServerAsync(options, env, quiet, cancellationToken)
                : await LocalAsync(options, progress, quiet, cancellationToken);

            if (options.BaselinePath is { } file)
            {
                report = BaselineFile.Apply(report, known ?? [], file, options.UpdateBaseline);
            }
        }
        catch (CliException exception)
        {
            env.Err.WriteLine(exception.Message);
            return Error;
        }
        catch (Exception exception) when (exception is System.Net.HttpListenerException or System.Net.Sockets.SocketException)
        {
            env.Err.WriteLine($"The directory could not be served: {exception.Message}");
            return Error;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            env.Err.WriteLine("Stopped.");
            return Error;
        }
        catch (Exception exception) when (StandaloneScan.IsBrowserMissing(exception))
        {
            env.Err.WriteLine("The browser the scanner uses is not installed. Install it once with: eqlio install-browsers");
            env.Err.WriteLine("On Linux, if it then fails to start, add its system libraries with: eqlio install-browsers --with-deps (as root).");
            return Error;
        }
        catch (Exception exception) when (exception is Microsoft.Playwright.PlaywrightException)
        {
            env.Err.WriteLine($"The browser could not be started: {exception.Message.Split('\n')[0]}");
            env.Err.WriteLine("On Linux, missing system libraries are installed with: eqlio install-browsers --with-deps (as root).");
            return Error;
        }
        finally
        {
            if (site is not null)
            {
                await site.DisposeAsync();
            }
        }

        // A local scan whose pages could all not be checked did not check anything: that is not a clean result,
        // and its empty list of failures must not replace a baseline.
        var nothingChecked = report.Source == "local" && report.Summary.PagesChecked == 0;

        try
        {
            if (options.JsonPath is { } jsonPath)
            {
                var json = JsonReport.Serialize(report);
                if (jsonPath == "-")
                {
                    env.Out.WriteLine(json);
                }
                else
                {
                    await File.WriteAllTextAsync(jsonPath, json, cancellationToken);
                }
            }

            if (options.HtmlPath is { } htmlPath)
            {
                await File.WriteAllTextAsync(htmlPath, HtmlReport.Build(report), cancellationToken);
            }

            if (options.MarkdownPath is { } markdownPath)
            {
                var markdown = MarkdownReport.Build(report);
                if (markdownPath == "-")
                {
                    env.Out.WriteLine(markdown);
                }
                else
                {
                    await File.WriteAllTextAsync(markdownPath, markdown, cancellationToken);
                }
            }

            if (options.CommentPath is { } commentPath)
            {
                var comment = CommentReport.Build(report, options.CommentLanguage ?? report.Language, options.CommentMaxIssues, options.ReportUrl);
                if (commentPath == "-")
                {
                    env.Out.WriteLine(comment);
                }
                else
                {
                    await File.WriteAllTextAsync(commentPath, comment, cancellationToken);
                }
            }

            if (options.UpdateBaseline && !nothingChecked)
            {
                await File.WriteAllTextAsync(options.BaselinePath!, BaselineFile.From(report).Serialize(), cancellationToken);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            env.Err.WriteLine($"The results could not be written: {exception.Message}");
            return Error;
        }

        // With JSON or Markdown on standard output, the summary goes to standard error so the output stays readable by tools.
        var summary = options.JsonPath == "-" || options.MarkdownPath == "-" || options.CommentPath == "-" ? env.Err : env.Out;
        TerminalSummary.Write(summary, report, color);
        var t = new CliTexts(report.Language);
        if (options.JsonPath is { } written && written != "-")
        {
            summary.WriteLine(t.Format("jsonWritten", written));
        }

        if (options.HtmlPath is not null)
        {
            summary.WriteLine(t.Format("htmlWritten", options.HtmlPath));
        }

        if (options.MarkdownPath is { } md && md != "-")
        {
            summary.WriteLine(t.Format("markdownWritten", md));
        }

        if (options.CommentPath is { } cm && cm != "-")
        {
            summary.WriteLine(t.Format("commentWritten", cm));
        }

        if (nothingChecked)
        {
            env.Err.WriteLine(options.UpdateBaseline ? "No page could be checked; the baseline was not changed." : "No page could be checked.");
            return Error;
        }

        if (options.UpdateBaseline)
        {
            summary.WriteLine(t.Format("baselineWritten", options.BaselinePath!, report.Summary.Failures));
        }

        return report.Failed ? ThresholdExceeded : Clean;
    }

    private static async Task<CliReport> ServerAsync(ScanCommandOptions options, CliEnvironment env, bool quiet, CancellationToken cancellationToken)
    {
        var token = env.Variable(options.TokenVariable);
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new CliException(
                $"Set the API token in the {options.TokenVariable} environment variable. Create one in Eqlio under your account's API tokens.");
        }

        if (options.StandaloneOnly.Count > 0 && !quiet)
        {
            env.Err.WriteLine(
                $"On a server the project's settings decide what is checked; these options are not used: {string.Join(", ", options.StandaloneOnly.Distinct())}.");
        }

        using var http = ServerScan.CreateClient(options.Server!, token.Trim(), env.ServerHandler);
        return await new ServerScan(http, env.Err, quiet).RunAsync(options, cancellationToken);
    }

    private static async Task<CliReport> LocalAsync(ScanCommandOptions options, TextWriter progress, bool quiet, CancellationToken cancellationToken)
    {
        // The internal-network check is off unless asked for: a developer usually checks a site on their own machine.
        var policy = new ScanTargetPolicy(resolve: null) { AllowInternal = !options.BlockPrivate, Outbound = OutboundProxy.FromEnvironment() };
        // Screenshots are not part of the command line's results.
        var scannerOptions = new ScannerOptions { ScreenshotsPerRule = 0 };
        await using var scanner = new PageScanner(policy, scannerOptions, NullLogger<PageScanner>.Instance);
        var display = options.DisplayUrl ?? (url => url);
        var scan = new StandaloneScan(scanner, NullLogger.Instance)
        {
            PageDone = quiet ? null : (page, count) => progress.WriteLine(page.Status == ScanPageStatus.Completed
                ? $"[{count}] {display(page.Url)}: {page.Findings.Count(f => f.Kind == ScanIssueKind.Violation)} failures, {page.Findings.Count(f => f.Kind == ScanIssueKind.NeedsReview)} to review"
                : $"[{count}] {display(page.Url)}: {page.Status.ToString().ToLowerInvariant()}, {page.Problem}"),
        };

        var started = DateTimeOffset.UtcNow;
        var result = await scan.RunAsync(new StandaloneScanOptions
        {
            Url = options.Url,
            Sitemap = options.Sitemap,
            Pages = options.Pages,
            Crawl = options.Crawl,
            MaxPages = options.MaxPages,
            MaxDepth = options.MaxDepth,
            Viewports = options.Viewports,
            WcagVersion = options.WcagVersion,
            WcagLevel = options.WcagLevel,
            Include = options.Include,
            Exclude = options.Exclude,
            RespectRobotsTxt = !options.IgnoreRobots,
            KeyboardChecks = options.Keyboard,
            LayoutChecks = options.Layout,
        }, cancellationToken);
        return CliReport.FromLocal(result, options, started, DateTimeOffset.UtcNow);
    }
}
