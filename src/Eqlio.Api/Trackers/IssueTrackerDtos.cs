using System.Text.Json;
using System.Text.RegularExpressions;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Eqlio.Core.Trackers;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Trackers;

/// <param name="UserId">The Eqlio user.</param>
/// <param name="External">The person in the tracker (see <see cref="IssueTrackerAssignee.External"/>).</param>
public record IssueTrackerAssigneeDto(Guid UserId, string External);

/// <summary>
/// The body of creating or changing the connection. <see cref="Token"/> is needed to create it, and again when the kind or
/// the service's address changes, so a stored token is never sent to another host; otherwise left out keeps the stored one.
/// </summary>
/// <param name="Kind">gitHub, gitLab, jiraCloud, jiraDataCenter or azureDevOps.</param>
/// <param name="BaseUrl">The service's address: needed for Jira and self-hosted services; empty for github.com, gitlab.com and dev.azure.com.</param>
/// <param name="Target">owner/repository (GitHub), the project path or id (GitLab), the project key (Jira), organization/project (Azure DevOps).</param>
/// <param name="UserName">The account's e-mail address; Jira Cloud only.</param>
/// <param name="IssueType">The issue type (Jira) or work item type (Azure DevOps); Bug when left out.</param>
/// <param name="Labels">Up to 10 labels every issue gets.</param>
/// <param name="SeverityLabels">Whether issues also get a label such as a11y:critical.</param>
/// <param name="Assignees">The tracker's person for each Eqlio user.</param>
/// <param name="OnFixed">close (the default), comment or nothing: what happens in the tracker when Eqlio's issue is fixed.</param>
/// <param name="AutoOpenCritical">Whether a scan's new critical issues are opened on their own.</param>
/// <param name="Enabled">Whether issues are opened and updated; true when left out.</param>
public record IssueTrackerRequest(
    string? Kind,
    string? BaseUrl,
    string? Target,
    string? UserName,
    string? Token,
    string? IssueType,
    IReadOnlyList<string>? Labels,
    bool? SeverityLabels,
    IReadOnlyList<IssueTrackerAssigneeDto>? Assignees,
    string? OnFixed,
    bool? AutoOpenCritical,
    bool? Enabled)
{
    public static readonly IReadOnlyDictionary<string, IssueTrackerKind> Kinds =
        Enum.GetValues<IssueTrackerKind>().ToDictionary(kind => JsonNamingPolicy.CamelCase.ConvertName(kind.ToString()));

    public static readonly IReadOnlyDictionary<string, IssueTrackerOnFixed> OnFixedValues =
        Enum.GetValues<IssueTrackerOnFixed>().ToDictionary(value => JsonNamingPolicy.CamelCase.ConvertName(value.ToString()));

    /// <param name="Token">The token to store; null keeps the stored one.</param>
    public sealed record Valid(
        IssueTrackerKind Kind,
        string? BaseUrl,
        string Target,
        string? UserName,
        string? Token,
        string? IssueType,
        List<string> Labels,
        bool SeverityLabels,
        List<IssueTrackerAssignee> Assignees,
        IssueTrackerOnFixed OnFixed,
        bool AutoOpenCritical,
        bool Enabled)
    {
        public void ApplyTo(IssueTracker tracker, SecretProtector secrets)
        {
            tracker.Kind = Kind;
            tracker.BaseUrl = BaseUrl;
            tracker.Target = Target;
            tracker.UserName = UserName;
            tracker.IssueType = IssueType;
            tracker.Labels = Labels;
            tracker.SeverityLabels = SeverityLabels;
            tracker.Assignees = Assignees;
            tracker.OnFixed = OnFixed;
            tracker.AutoOpenCritical = AutoOpenCritical;
            tracker.Enabled = Enabled;
            if (Token is not null)
            {
                tracker.TokenCipher = secrets.Protect(Token, SecretProtector.IssueTrackerToken);
            }
        }
    }

    private static readonly Regex GitHubTarget = new(@"^[A-Za-z0-9](?:[A-Za-z0-9-]{0,38})/[A-Za-z0-9._-]{1,100}$", RegexOptions.CultureInvariant);
    private static readonly Regex GitLabTarget = new(@"^(?:\d+|[A-Za-z0-9_.][A-Za-z0-9_.-]*(?:/[A-Za-z0-9_.][A-Za-z0-9_.-]*)+)$", RegexOptions.CultureInvariant);
    private static readonly Regex JiraKey = new(@"^[A-Z][A-Z0-9_]{0,49}$", RegexOptions.CultureInvariant);

    /// <param name="stored">The connection being changed; null when one is added.</param>
    public async Task<(Valid? Valid, Dictionary<string, string[]> Errors)> ValidateAsync(
        EqlioDbContext db, IssueTracker? stored, TrackerHttp http, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (!Kinds.TryGetValue(Kind?.Trim() ?? string.Empty, out var kind))
        {
            errors["kind"] = [$"Choose one of: {string.Join(", ", Kinds.Keys)}."];
            return (null, errors);
        }

        var jira = kind is IssueTrackerKind.JiraCloud or IssueTrackerKind.JiraDataCenter;
        string? baseUrl = string.IsNullOrWhiteSpace(BaseUrl) ? null : BaseUrl.Trim().TrimEnd('/');
        if (baseUrl is null)
        {
            if (jira)
            {
                errors["baseUrl"] = ["Enter the address of the Jira site, for example https://example.atlassian.net."];
            }
        }
        else if (baseUrl.Length > IssueTracker.UrlMaxLength ||
            !Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0)
        {
            errors["baseUrl"] = ["Enter a full https address without a user name, query or fragment."];
        }
        else if (await http.CheckAsync(uri, cancellationToken) is { } refused)
        {
            errors["baseUrl"] = [refused];
        }
        else if (IssueTrackerSync.DefaultUrl(kind) is { } standard && string.Equals(baseUrl, standard, StringComparison.OrdinalIgnoreCase))
        {
            baseUrl = null;
        }

        var target = Target?.Trim() ?? string.Empty;
        if (kind is IssueTrackerKind.JiraCloud or IssueTrackerKind.JiraDataCenter)
        {
            target = target.ToUpperInvariant();
        }

        var targetValid = target.Length is > 0 and <= IssueTracker.TargetMaxLength && kind switch
        {
            IssueTrackerKind.GitHub => GitHubTarget.IsMatch(target),
            IssueTrackerKind.GitLab => GitLabTarget.IsMatch(target),
            IssueTrackerKind.AzureDevOps => target.Split('/') is [{ Length: > 0 } organization, { Length: > 0 } project] &&
                                            organization.Trim() == organization && project.Trim() == project && !target.Any(char.IsControl),
            _ => JiraKey.IsMatch(target),
        };
        if (!targetValid)
        {
            errors["target"] = [kind switch
            {
                IssueTrackerKind.GitHub => "Enter the repository as owner/repository.",
                IssueTrackerKind.GitLab => "Enter the project's path, such as group/project, or its numeric id.",
                IssueTrackerKind.AzureDevOps => "Enter the project as organization/project (on a server: collection/project).",
                _ => "Enter the project key, such as WEB.",
            }];
        }

        var userName = string.IsNullOrWhiteSpace(UserName) ? null : UserName.Trim();
        if (kind == IssueTrackerKind.JiraCloud)
        {
            if (userName is null || userName.Length > IssueTracker.UserNameMaxLength || !userName.Contains('@'))
            {
                errors["userName"] = ["Enter the e-mail address of the Jira account the API token belongs to."];
            }
        }
        else
        {
            userName = null;
        }

        var token = Token;
        var newHost = stored is not null &&
            (stored.Kind != kind || !string.Equals(IssueTrackerSync.BaseUrl(stored).AbsoluteUri, new Uri(baseUrl ?? IssueTrackerSync.DefaultUrl(kind) ?? "https://invalid.invalid").AbsoluteUri, StringComparison.OrdinalIgnoreCase));
        if (string.IsNullOrEmpty(token))
        {
            token = null;
            if (stored is null)
            {
                errors["token"] = ["Enter the access token."];
            }
            else if (newHost && !errors.ContainsKey("baseUrl"))
            {
                errors["token"] = ["Enter the access token again: the service or its address changed."];
            }
        }
        else if (token.Length > IssueTracker.TokenMaxLength || token.Trim() != token || token.Any(char.IsControl))
        {
            errors["token"] = [$"Use up to {IssueTracker.TokenMaxLength} characters, without spaces at either end or line breaks."];
        }

        string? issueType = null;
        if (jira || kind == IssueTrackerKind.AzureDevOps)
        {
            issueType = string.IsNullOrWhiteSpace(IssueType) ? null : IssueType.Trim();
            if (issueType is { Length: > IssueTracker.IssueTypeMaxLength } || issueType?.Any(char.IsControl) == true)
            {
                errors["issueType"] = [$"Use up to {IssueTracker.IssueTypeMaxLength} characters."];
            }
        }

        var labels = new List<string>();
        foreach (var raw in Labels ?? [])
        {
            var label = raw?.Trim() ?? string.Empty;
            if (label.Length == 0)
            {
                continue;
            }

            if (label.Length > IssueTracker.LabelMaxLength || label.Any(c => char.IsControl(c) || c is ',' or ';'))
            {
                errors["labels"] = [$"Use labels of up to {IssueTracker.LabelMaxLength} characters, without commas or semicolons."];
                break;
            }

            if (!labels.Contains(label, StringComparer.Ordinal))
            {
                labels.Add(label);
            }
        }

        if (labels.Count > IssueTracker.MaxLabels)
        {
            errors["labels"] = [$"Use at most {IssueTracker.MaxLabels} labels."];
        }

        var assignees = new List<IssueTrackerAssignee>();
        var mapping = Assignees ?? [];
        if (mapping.Count > IssueTracker.MaxAssignees)
        {
            errors["assignees"] = [$"Map at most {IssueTracker.MaxAssignees} people."];
        }
        else
        {
            var userIds = mapping.Select(a => a.UserId).Distinct().ToList();
            var known = await db.Users.Where(u => userIds.Contains(u.Id)).Select(u => u.Id).ToListAsync(cancellationToken);
            foreach (var entry in mapping)
            {
                var external = entry.External?.Trim() ?? string.Empty;
                if (external.Length == 0)
                {
                    continue;
                }

                if (!known.Contains(entry.UserId) || external.Length > IssueTracker.ExternalUserMaxLength || external.Any(char.IsControl) ||
                    assignees.Any(a => a.UserId == entry.UserId))
                {
                    errors["assignees"] = [$"Map each user once, to a name of up to {IssueTracker.ExternalUserMaxLength} characters."];
                    break;
                }

                assignees.Add(new IssueTrackerAssignee(entry.UserId, external));
            }
        }

        var onFixed = IssueTrackerOnFixed.Close;
        if (!string.IsNullOrWhiteSpace(OnFixed) && !OnFixedValues.TryGetValue(OnFixed.Trim(), out onFixed))
        {
            errors["onFixed"] = [$"Choose one of: {string.Join(", ", OnFixedValues.Keys)}."];
        }

        return errors.Count > 0
            ? (null, errors)
            : (new Valid(kind, baseUrl, target, userName, token, issueType, labels, SeverityLabels ?? false, assignees, onFixed, AutoOpenCritical ?? false, Enabled ?? true), errors);
    }
}

/// <param name="BaseUrl">The address entered; empty for the public service.</param>
/// <param name="TokenUnreadable">The stored token cannot be decrypted (the key ring was lost); it must be entered again. It is never sent back.</param>
/// <param name="SupportsAttachments">Whether the screenshot can be attached in this tracker (not on GitHub).</param>
public record IssueTrackerDto(
    IssueTrackerKind Kind,
    string? BaseUrl,
    string Target,
    string? UserName,
    string? IssueType,
    IReadOnlyList<string> Labels,
    bool SeverityLabels,
    IReadOnlyList<IssueTrackerAssigneeDto> Assignees,
    IssueTrackerOnFixed OnFixed,
    bool AutoOpenCritical,
    bool Enabled,
    bool TokenUnreadable,
    bool SupportsAttachments,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static IssueTrackerDto From(IssueTracker tracker, SecretProtector secrets, IssueTrackerConnectors connectors) => new(
        tracker.Kind,
        tracker.BaseUrl,
        tracker.Target,
        tracker.UserName,
        tracker.IssueType,
        tracker.Labels,
        tracker.SeverityLabels,
        tracker.Assignees.Select(a => new IssueTrackerAssigneeDto(a.UserId, a.External)).ToList(),
        tracker.OnFixed,
        tracker.AutoOpenCritical,
        tracker.Enabled,
        secrets.TryUnprotect(tracker.TokenCipher, SecretProtector.IssueTrackerToken) is null,
        connectors.For(tracker.Kind).SupportsAttachments,
        tracker.CreatedAt,
        tracker.UpdatedAt);
}

/// <param name="Name">The project's name as the tracker shows it, when the check passed.</param>
/// <param name="Error">Why it did not, in English.</param>
public record IssueTrackerTestDto(bool Succeeded, string? Name, string? Error);

/// <param name="IncludeScreenshot">Attach the element's screenshot; off unless asked for, as it may show pages behind a sign-in.</param>
public record OpenInTrackerRequest(bool? IncludeScreenshot);

/// <summary>What the issue's page shows of the project's connection, to anyone who may see the issue.</summary>
/// <param name="SupportsAttachments">Whether a screenshot can be attached (not on GitHub).</param>
public record IssueTrackerSummaryDto(IssueTrackerKind Kind, bool Enabled, bool SupportsAttachments);

/// <param name="Tracker">The project's connection; empty when it has none.</param>
/// <param name="Link">The issue in the tracker; empty while it has not been opened there.</param>
public record IssueTrackerStatusDto(IssueTrackerSummaryDto? Tracker, IssueTrackerLinkDto? Link);

/// <param name="Ids">1 to 100 issues of the project.</param>
public record OpenManyInTrackerRequest(IReadOnlyList<long>? Ids, bool? IncludeScreenshot);

/// <param name="Queued">Issues that will be opened.</param>
/// <param name="Skipped">Issues already opened (or being opened) in the tracker.</param>
public record IssueTrackerBulkDto(int Queued, int Skipped);

/// <param name="Status">pending (being opened), open (opened in the tracker) or failed.</param>
/// <param name="FixStatus">none, pending, done or failed: telling the tracker that the issue is fixed.</param>
/// <param name="ExternalId">The issue number (GitHub, GitLab), key (Jira) or work item id (Azure DevOps).</param>
/// <param name="ExternalClosed">Whether the issue was closed in the tracker when last asked; shown only, Eqlio's status does not follow it.</param>
/// <param name="Error">Why the last attempt failed, or what went wrong after the issue was opened, in English.</param>
public record IssueTrackerLinkDto(
    long IssueId,
    IssueTrackerKind Kind,
    TrackerLinkStatus Status,
    TrackerFixStatus FixStatus,
    string? ExternalId,
    string? Url,
    bool? ExternalClosed,
    DateTimeOffset? StateCheckedAt,
    bool IncludeScreenshot,
    bool Automatic,
    int Attempts,
    string? Error,
    DateTimeOffset? NextAttemptAt,
    DateTimeOffset? FixedSentAt,
    DateTimeOffset CreatedAt)
{
    public static IssueTrackerLinkDto From(IssueTrackerLink link) => new(
        link.IssueId,
        link.Kind,
        link.Status,
        link.FixStatus,
        link.ExternalId,
        link.Url,
        link.ExternalClosed,
        link.StateCheckedAt,
        link.IncludeScreenshot,
        link.Automatic,
        link.Attempts,
        link.Error,
        link.NextAttemptAt,
        link.FixedSentAt,
        link.CreatedAt);
}
