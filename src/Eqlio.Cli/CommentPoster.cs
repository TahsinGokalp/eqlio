using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Eqlio.Cli;

/// <summary>
/// <c>eqlio comment</c>: posts the comment <c>eqlio scan --comment</c> wrote to a GitHub pull request or a GitLab
/// merge request, or updates the one an earlier run posted (found by <see cref="CommentReport.Marker"/>), so a
/// request keeps a single comment however often its pipeline runs.
/// </summary>
internal static class CommentPoster
{
    /// <summary>GitHub's limit for a comment's body.</summary>
    public const int MaxBody = 65_536;

    /// <summary>Most pages of 100 comments searched for an earlier comment.</summary>
    private const int MaxPages = 30;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private enum Platform
    {
        GitHub,
        GitLab,
    }

    public static async Task<int> RunAsync(string[] args, CliApp.CliEnvironment env, CancellationToken cancellationToken)
    {
        string? file = null;
        Platform? platform = null;
        string? number = null;
        string? target = null;
        string? apiUrl = null;
        string? tokenVariable = null;
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            string? Value() => i + 1 < args.Length ? args[++i] : null;
            switch (arg)
            {
                case "--github":
                    platform = Platform.GitHub;
                    break;
                case "--gitlab":
                    platform = Platform.GitLab;
                    break;
                case "--pr" or "--merge-request":
                    number = Value();
                    break;
                case "--repo" or "--project":
                    target = Value();
                    break;
                case "--api-url":
                    apiUrl = Value();
                    break;
                case "--token-env":
                    tokenVariable = Value();
                    break;
                default:
                    if (arg.StartsWith('-') || file is not null)
                    {
                        env.Err.WriteLine($"Unknown option {arg}. Run eqlio comment --help for the list.");
                        return CliApp.Error;
                    }

                    file = arg;
                    break;
            }
        }

        if (file is null || platform is null)
        {
            env.Err.WriteLine("Give the comment file and --github or --gitlab. Run eqlio comment --help for the list.");
            return CliApp.Error;
        }

        string body;
        try
        {
            body = await File.ReadAllTextAsync(file, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            env.Err.WriteLine($"The comment {file} could not be read: {exception.Message}");
            return CliApp.Error;
        }

        // Only comments this tool wrote are posted, so the marker that finds them again is always there.
        if (!body.StartsWith(CommentReport.Marker, StringComparison.Ordinal))
        {
            env.Err.WriteLine($"{file} is not a comment written by eqlio scan --comment.");
            return CliApp.Error;
        }

        if (body.Length > MaxBody)
        {
            env.Err.WriteLine($"The comment is longer than {MaxBody} characters.");
            return CliApp.Error;
        }

        var gitHub = platform == Platform.GitHub;
        number ??= gitHub ? PullRequestFromEvent(env.Variable("GITHUB_EVENT_PATH")) : env.Variable("CI_MERGE_REQUEST_IID");
        target ??= env.Variable(gitHub ? "GITHUB_REPOSITORY" : "CI_PROJECT_ID");
        apiUrl ??= env.Variable(gitHub ? "GITHUB_API_URL" : "CI_API_V4_URL") ?? (gitHub ? "https://api.github.com" : null);
        tokenVariable ??= gitHub ? "GITHUB_TOKEN" : "EQLIO_GITLAB_TOKEN";
        var token = env.Variable(tokenVariable);

        if (string.IsNullOrWhiteSpace(number))
        {
            env.Out.WriteLine(gitHub
                ? "This run is not for a pull request; no comment was posted."
                : "This pipeline is not for a merge request (CI_MERGE_REQUEST_IID is not set); no comment was posted.");
            return CliApp.Clean;
        }

        if (!int.TryParse(number, out var requestNumber) || requestNumber < 1)
        {
            env.Err.WriteLine($"{number} is not a pull or merge request number.");
            return CliApp.Error;
        }

        if (string.IsNullOrWhiteSpace(target) || !Uri.TryCreate(apiUrl, UriKind.Absolute, out var api) || api.Scheme is not ("https" or "http"))
        {
            env.Err.WriteLine(gitHub
                ? "Give the repository (--repo owner/name or GITHUB_REPOSITORY) and an http or https API address."
                : "Give the project (--project or CI_PROJECT_ID) and an http or https API address (--api-url or CI_API_V4_URL).");
            return CliApp.Error;
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            // A merge request from a fork runs without the project's variables: that is a reason to skip, not to fail.
            env.Out.WriteLine($"{tokenVariable} is not set, so no comment was posted.");
            return CliApp.Clean;
        }

        using var http = env.ServerHandler is null ? new HttpClient() : new HttpClient(env.ServerHandler, disposeHandler: false);
        http.Timeout = TimeSpan.FromSeconds(60);
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("eqlio-cli", typeof(CommentPoster).Assembly.GetName().Version?.ToString(3) ?? "0"));
        if (gitHub)
        {
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
            http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        }
        else
        {
            http.DefaultRequestHeaders.Add("PRIVATE-TOKEN", token.Trim());
        }

        var root = api.AbsoluteUri.TrimEnd('/');
        var list = gitHub
            ? $"{root}/repos/{target}/issues/{requestNumber}/comments"
            : $"{root}/projects/{Uri.EscapeDataString(target)}/merge_requests/{requestNumber}/notes";
        string Item(long id) => gitHub ? $"{root}/repos/{target}/issues/comments/{id}" : $"{list}/{id}";

        try
        {
            var existing = await FindAsync(http, list, gitHub, cancellationToken);
            if (existing is { } id)
            {
                using var update = await http.SendAsync(
                    new HttpRequestMessage(gitHub ? HttpMethod.Patch : HttpMethod.Put, Item(id)) { Content = BodyContent(body) },
                    cancellationToken);
                if (update.IsSuccessStatusCode)
                {
                    env.Out.WriteLine($"Updated the comment {await LinkAsync(update, gitHub, cancellationToken) ?? id.ToString(System.Globalization.CultureInfo.InvariantCulture)}.");
                    return CliApp.Clean;
                }

                // A comment someone else wrote with the marker cannot be edited with this token: add one instead.
                if (update.StatusCode is not (HttpStatusCode.Forbidden or HttpStatusCode.NotFound))
                {
                    return Failed(env, "updated", update);
                }
            }

            using var create = await http.PostAsync(list, BodyContent(body), cancellationToken);
            if (create.IsSuccessStatusCode)
            {
                env.Out.WriteLine($"Posted the comment {await LinkAsync(create, gitHub, cancellationToken) ?? string.Empty}".TrimEnd() + ".");
                return CliApp.Clean;
            }

            return Failed(env, "posted", create);
        }
        catch (PermissionException exception)
        {
            return Skipped(env, exception.Status);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            env.Err.WriteLine($"The comment could not be posted: {exception.Message}");
            return CliApp.Error;
        }
    }

    /// <summary>The comment as JSON with a known length: some proxies refuse chunked request bodies.</summary>
    private static StringContent BodyContent(string body) =>
        new(JsonSerializer.Serialize(new { body }), System.Text.Encoding.UTF8, "application/json");

    private static int Failed(CliApp.CliEnvironment env, string what, HttpResponseMessage response)
    {
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return Skipped(env, response.StatusCode);
        }

        env.Err.WriteLine($"The comment could not be {what}: the API answered {(int)response.StatusCode} {response.ReasonPhrase}.");
        return CliApp.Error;
    }

    /// <summary>
    /// The token may not write: a pull request from a fork gets a read-only token. The job's summary and report are
    /// still there, so this is not a failure.
    /// </summary>
    private static int Skipped(CliApp.CliEnvironment env, HttpStatusCode status)
    {
        env.Out.WriteLine(
            $"The API refused the token ({(int)status}): it may not write comments, as for a pull request from a fork. No comment was posted; the job summary and the report are unchanged.");
        return CliApp.Clean;
    }

    /// <summary>The id of the first comment that starts with the marker, or null.</summary>
    private static async Task<long?> FindAsync(HttpClient http, string list, bool gitHub, CancellationToken cancellationToken)
    {
        for (var page = 1; page <= MaxPages; page++)
        {
            var url = gitHub
                ? $"{list}?per_page=100&page={page}"
                : $"{list}?per_page=100&page={page}&sort=asc&order_by=created_at";
            using var response = await http.GetAsync(url, cancellationToken);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                throw new PermissionException(response.StatusCode);
            }

            response.EnsureSuccessStatusCode();
            var comments = await response.Content.ReadFromJsonAsync<List<Comment>>(Json, cancellationToken) ?? [];
            if (comments.FirstOrDefault(c => c.System != true && c.Body?.StartsWith(CommentReport.Marker, StringComparison.Ordinal) == true) is { } found)
            {
                return found.Id;
            }

            if (comments.Count < 100)
            {
                return null;
            }
        }

        return null;
    }

    private static async Task<string?> LinkAsync(HttpResponseMessage response, bool gitHub, CancellationToken cancellationToken)
    {
        if (!gitHub)
        {
            return null;
        }

        try
        {
            var comment = await response.Content.ReadFromJsonAsync<Comment>(Json, cancellationToken);
            return comment?.HtmlUrl;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The pull request's number from the event file GitHub Actions writes, when it is readable.</summary>
    private static string? PullRequestFromEvent(string? path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            return document.RootElement.TryGetProperty("pull_request", out var pr) && pr.TryGetProperty("number", out var n)
                ? n.GetRawText()
                : null;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private sealed record Comment(long Id, string? Body, bool? System, [property: System.Text.Json.Serialization.JsonPropertyName("html_url")] string? HtmlUrl);

    private sealed class PermissionException(HttpStatusCode status) : Exception
    {
        public HttpStatusCode Status { get; } = status;
    }

    public const string Help = """
        Usage: eqlio comment <file> --github [--pr <number>] [--repo <owner/name>]
               eqlio comment <file> --gitlab [--merge-request <iid>] [--project <id>]

        Posts the comment eqlio scan --comment wrote to a pull request (GitHub) or a merge request (GitLab). When an
        earlier run already posted one, that comment is updated instead, so the request keeps a single comment.

        Options:
          --github                The pull request on GitHub. The token is read from GITHUB_TOKEN, the repository
                                  from GITHUB_REPOSITORY and the number from GitHub Actions' event file.
          --gitlab                The merge request on GitLab. The token (with the api scope) is read from
                                  EQLIO_GITLAB_TOKEN, the project from CI_PROJECT_ID and the request from
                                  CI_MERGE_REQUEST_IID, which is set in merge request pipelines.
          --pr, --merge-request   The pull or merge request's number.
          --repo, --project       The repository (owner/name) or the project's id or path.
          --api-url <address>     The API's address (default GITHUB_API_URL or https://api.github.com; CI_API_V4_URL).
          --token-env <name>      Environment variable holding the token.

        Without a request number or a token, or when the token may not write comments (a pull request from a fork),
        nothing is posted and the exit code is 0. Exit code 2: the comment could not be read or posted.
        """;
}
