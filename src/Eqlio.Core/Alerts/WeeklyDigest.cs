using Cronos;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Organization;
using Eqlio.Core.Projects;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Core.Alerts;

/// <summary>When the weekly digest is sent: one day of the week and a time in a time zone, for the whole installation.</summary>
public class DigestSchedule
{
    /// <summary><c>monday</c> … <c>sunday</c>.</summary>
    public string Day { get; set; } = "monday";

    /// <summary>The time of day as <c>HH:mm</c> in <see cref="TimeZone"/>.</summary>
    public string Time { get; set; } = "08:00";

    /// <summary>The IANA time zone, for example <c>Europe/Istanbul</c>.</summary>
    public string TimeZone { get; set; } = ScheduleRules.DefaultTimeZone;

    public string ToCron() =>
        $"{int.Parse(Time.AsSpan(3, 2), System.Globalization.CultureInfo.InvariantCulture)} {int.Parse(Time.AsSpan(0, 2), System.Globalization.CultureInfo.InvariantCulture)} * * {(int)ScheduleRules.DayOfWeek(Day)}";

    /// <summary>The last time the digest was due at or before <paramref name="now"/>, within the past eight days, in UTC.</summary>
    public DateTimeOffset? LastDueAt(DateTimeOffset now) =>
        CronExpression.Parse(ToCron())
            .GetOccurrences(now.AddDays(-8), now, TimeZoneInfo.FindSystemTimeZoneById(TimeZone), fromInclusive: true, toInclusive: true)
            .Select(due => (DateTimeOffset?)due.ToUniversalTime())
            .LastOrDefault();

    /// <summary>Checks the values; the errors are keyed by the request's field names.</summary>
    public static bool TryCreate(string? day, string? time, string? timeZone, out DigestSchedule schedule, out Dictionary<string, string[]> errors)
    {
        errors = [];
        schedule = new DigestSchedule();
        if (day is null || !ScheduleRules.Days.Contains(day))
        {
            errors["day"] = [$"Use one of: {string.Join(", ", ScheduleRules.Days)}."];
        }

        if (time is null || !ScheduleRules.IsTime(time))
        {
            errors["time"] = ["Use a time of day as HH:mm, from 00:00 to 23:59."];
        }

        if (timeZone is null || !ScheduleRules.IsTimeZone(timeZone))
        {
            errors["timeZone"] = ["Use a time zone by its IANA name, for example Europe/Istanbul or UTC."];
        }

        if (errors.Count > 0)
        {
            return false;
        }

        schedule = new DigestSchedule { Day = day!, Time = time!, TimeZone = timeZone! };
        return true;
    }
}

/// <summary>A scan of the week that failed or was interrupted.</summary>
public sealed record DigestFailedScan(Guid Id, string Url, DateTimeOffset At, ScanProblem? Problem, string? Error);

/// <summary>What changed in one project during the week.</summary>
/// <param name="ScoreBefore">The score of the last completed scan before the week, of the same kind and address as <paramref name="ScoreAfter"/>.</param>
/// <param name="ScoreAfter">The score of the last completed scan of the week; empty when no scan of the project completed.</param>
/// <param name="NewIssues">Issues found new or found again during the week and still open, most severe first.</param>
/// <param name="FixedIssues">How many issues scans of the week no longer found and that are still fixed.</param>
public sealed record DigestProject(
    Guid Id,
    string Name,
    ScanScore? ScoreBefore,
    ScanScore? ScoreAfter,
    IReadOnlyList<AlertIssue> NewIssues,
    int FixedIssues,
    IReadOnlyList<DigestFailedScan> FailedScans)
{
    /// <summary>The points the score rose (positive) or fell (negative) by; empty when the two cannot be compared.</summary>
    public int? ScoreChange =>
        ScoreBefore is { Value: { } before } && ScoreAfter is { Value: { } after } && ScoreBefore.Version == ScoreAfter.Version
            ? after - before
            : null;

    /// <summary>Whether anything the digest reports changed: the score, new or fixed issues, or a failed scan.</summary>
    public bool Changed => NewIssues.Count > 0 || FixedIssues > 0 || FailedScans.Count > 0 || ScoreChange is not (null or 0);
}

/// <summary>An open issue assigned to the person the digest is for.</summary>
public sealed record DigestAssignedIssue(long Id, string Project, string RuleId, string? Title, string? Help);

/// <summary>An issue among the most important new ones, with its project.</summary>
public sealed record DigestTopIssue(string Project, AlertIssue Issue);

/// <summary>The content of one person's weekly digest.</summary>
/// <param name="From">The start of the week, inclusive.</param>
/// <param name="To">The end of the week (the time the digest was due), exclusive.</param>
/// <param name="AssignedTotal">Every open issue assigned to the person in these projects; <paramref name="Assigned"/> lists the first of them.</param>
public sealed record WeeklyDigestContent(
    DateTimeOffset From,
    DateTimeOffset To,
    IReadOnlyList<DigestProject> Projects,
    IReadOnlyList<DigestTopIssue> TopIssues,
    IReadOnlyList<DigestAssignedIssue> Assigned,
    int AssignedTotal)
{
    /// <summary>The most new issues the digest names; the rest are counted per project.</summary>
    public const int TopIssueCount = 3;

    /// <summary>The most assigned issues the digest names.</summary>
    public const int MaxAssigned = 10;

    public bool HasChanges => Projects.Any(project => project.Changed);

    public int NewIssues => Projects.Sum(project => project.NewIssues.Count);

    public int FixedIssues => Projects.Sum(project => project.FixedIssues);

    /// <summary>One person's digest from the week's facts of the projects they get it for.</summary>
    public static WeeklyDigestContent For(
        DateTimeOffset from, DateTimeOffset to, IReadOnlyList<DigestProject> projects, IReadOnlyList<DigestAssignedIssue> assigned, int assignedTotal)
    {
        var top = projects
            .SelectMany(project => project.NewIssues.Select(issue => new DigestTopIssue(project.Name, issue)))
            .OrderBy(item => Rank(item.Issue.Impact))
            .ThenByDescending(item => item.Issue.Pages)
            .ThenBy(item => item.Project, StringComparer.CurrentCulture)
            .ThenBy(item => item.Issue.Id)
            .Take(TopIssueCount)
            .ToList();
        return new WeeklyDigestContent(from, to, projects, top, assigned, assignedTotal);
    }

    private static int Rank(string impact) => impact switch
    {
        "critical" => 0,
        "serious" => 1,
        "moderate" => 2,
        _ => 3,
    };
}

/// <summary>Reads what changed in projects during a week.</summary>
public static class DigestFacts
{
    public static async Task<IReadOnlyList<DigestProject>> LoadAsync(
        EqlioDbContext db, IReadOnlyCollection<Guid> projectIds, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var projects = await db.Projects.AsNoTracking()
            .Where(project => projectIds.Contains(project.Id))
            .OrderBy(project => project.Name)
            .Select(project => new { project.Id, project.Name })
            .ToListAsync(cancellationToken);

        var scans = await db.Scans.AsNoTracking()
            .Where(scan => projectIds.Contains(scan.ProjectId))
            .Where(scan => scan.Status == ScanStatus.Completed || scan.Status == ScanStatus.Failed || scan.Status == ScanStatus.Interrupted)
            .Where(scan => (scan.FinishedAt ?? scan.CreatedAt) < to)
            .Where(scan => (scan.FinishedAt ?? scan.CreatedAt) >= from || scan.Status == ScanStatus.Completed)
            .Select(scan => new
            {
                scan.Id,
                scan.ProjectId,
                scan.Url,
                scan.Mode,
                scan.Status,
                scan.Problem,
                scan.Error,
                At = scan.FinishedAt ?? scan.CreatedAt,
            })
            .ToListAsync(cancellationToken);

        var result = new List<DigestProject>();
        foreach (var project in projects)
        {
            var own = scans.Where(scan => scan.ProjectId == project.Id).ToList();
            var week = own.Where(scan => scan.At >= from).OrderBy(scan => scan.At).ToList();

            var failed = week
                .Where(scan => scan.Status != ScanStatus.Completed)
                .Select(scan => new DigestFailedScan(scan.Id, scan.Url, scan.At, scan.Problem, scan.Error))
                .ToList();

            // New and fixed issues of every completed scan of the week, each issue once, as it was last reported.
            var newIssues = new Dictionary<long, AlertIssue>();
            var fixedIssues = new HashSet<long>();
            foreach (var scan in week.Where(scan => scan.Status == ScanStatus.Completed))
            {
                if (await ScanFacts.LoadAsync(db, scan.Id, cancellationToken) is not { } facts)
                {
                    continue;
                }

                foreach (var issue in facts.NewIssues)
                {
                    newIssues[issue.Id] = issue;
                }

                fixedIssues.UnionWith(facts.FixedIssues.Select(issue => issue.Id));
            }

            fixedIssues.ExceptWith(newIssues.Keys);

            // The score: the week's last completed scan against the last one before the week of the same kind and address.
            var latest = week.LastOrDefault(scan => scan.Status == ScanStatus.Completed && scan.Mode != ScanMode.Flow);
            var baseline = latest is null
                ? null
                : own.Where(scan => scan.At < from && scan.Status == ScanStatus.Completed && scan.Mode == latest.Mode && scan.Url == latest.Url)
                    .MaxBy(scan => scan.At);
            Dictionary<Guid, ScanScore> scores = latest is null
                ? []
                : await ScoreQuery.ForScansAsync(db, baseline is null ? [latest.Id] : [latest.Id, baseline.Id], cancellationToken);

            result.Add(new DigestProject(
                project.Id,
                project.Name,
                baseline is null ? null : scores[baseline.Id],
                latest is null ? null : scores[latest.Id],
                newIssues.Values
                    .OrderBy(issue => issue.Impact switch { "critical" => 0, "serious" => 1, "moderate" => 2, _ => 3 })
                    .ThenByDescending(issue => issue.Pages)
                    .ThenBy(issue => issue.Id)
                    .ToList(),
                fixedIssues.Count,
                failed));
        }

        return result;
    }

    /// <summary>The open issues assigned to a person in the given projects: the first <paramref name="take"/> and how many there are.</summary>
    public static async Task<(IReadOnlyList<DigestAssignedIssue> Issues, int Total)> AssignedAsync(
        EqlioDbContext db, Guid userId, IReadOnlyCollection<Guid> projectIds, int take, CancellationToken cancellationToken)
    {
        var query = db.Issues.AsNoTracking()
            .Where(issue => issue.AssigneeId == userId && issue.Status == IssueStatus.Open && projectIds.Contains(issue.ProjectId));
        var total = await query.CountAsync(cancellationToken);
        var issues = await query
            .OrderBy(issue => issue.Id)
            .Take(take)
            .Select(issue => new DigestAssignedIssue(
                issue.Id,
                db.Projects.Where(p => p.Id == issue.ProjectId).Select(p => p.Name).First(),
                issue.RuleId,
                issue.Title,
                db.ScanIssues.Where(o => o.IssueId == issue.Id).OrderByDescending(o => o.Id).Select(o => o.Help).FirstOrDefault()))
            .ToListAsync(cancellationToken);
        return (issues, total);
    }
}

/// <summary>
/// The link in each digest that turns the digest off without signing in. The token names one user and is encrypted
/// and signed with the installation's secrets key ring for this purpose only, so it cannot be made for, or changed to,
/// another user.
/// </summary>
public sealed class DigestUnsubscribe(SecretProtector secrets)
{
    public const string Purpose = "Eqlio.WeeklyDigest.Unsubscribe.v1";

    public string TokenFor(Guid userId) => secrets.Protect(userId.ToString("N"), Purpose);

    /// <summary>The user the token was made for, or null when it is not one of ours.</summary>
    public Guid? Read(string? token) =>
        string.IsNullOrWhiteSpace(token) || token.Length > 1024
            ? null
            : secrets.TryUnprotect(token, Purpose) is { } value && Guid.TryParseExact(value, "N", out var id) ? id : null;

    /// <summary>The page that turns the digest off; the token is after <c>#</c>, so it does not reach access logs.</summary>
    public static string PageLink(string publicUrl, string token) => publicUrl.TrimEnd('/') + "/unsubscribe#" + token;

    /// <summary>The address mail programs post to for one-click unsubscribing (RFC 8058).</summary>
    public static string OneClickLink(string publicUrl, string token) =>
        publicUrl.TrimEnd('/') + "/api/digest/unsubscribe?token=" + Uri.EscapeDataString(token);
}

/// <summary>
/// Sends the weekly digest. A recurring job checks every few minutes whether the installation's digest time has come;
/// the first check after it sends the digest for the seven days before that time, once, to every user who turned it on.
/// A digest more than a day late (the API was not running) is skipped. Runs on the API's job server, which holds the
/// key ring the mail password is encrypted with.
/// </summary>
public sealed class WeeklyDigests(
    EqlioDbContext db,
    SecretProtector secrets,
    IMailSender mail,
    DigestUnsubscribe unsubscribe,
    AlertLinks links,
    TimeProvider time,
    ILogger<WeeklyDigests> logger)
{
    public const string JobId = "weekly-digest";

    /// <summary>A digest due longer ago than this is not sent any more.</summary>
    public static readonly TimeSpan MaxDelay = TimeSpan.FromDays(1);

    public static void Register(IRecurringJobManager recurring) =>
        recurring.AddOrUpdate<WeeklyDigests>(
            JobId,
            ScanAlerts.Queue,
            digests => digests.RunAsync(CancellationToken.None),
            "*/5 * * * *",
            new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc, MisfireHandling = MisfireHandlingMode.Relaxed });

    /// <summary>Sends the digest when it is due and was not sent for this time yet; returns how many e-mails were sent.</summary>
    [AutomaticRetry(Attempts = 0)]
    [DisableConcurrentExecution(60)]
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var settings = await db.OrganizationSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        var schedule = settings?.Digest ?? new DigestSchedule();
        if (schedule.LastDueAt(now) is not { } due || now - due > MaxDelay || settings?.DigestSentFor >= due)
        {
            return 0;
        }

        var server = await db.MailSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (server is null)
        {
            return 0;
        }

        // Claimed once: two job servers that see the same due time send one digest.
        if (settings is null)
        {
            db.OrganizationSettings.Add(new OrganizationSettings { UpdatedAt = now });
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                db.ChangeTracker.Clear();
            }
        }

        var claimed = await db.OrganizationSettings
            .Where(s => s.DigestSentFor == null || s.DigestSentFor < due)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.DigestSentFor, due), cancellationToken);
        if (claimed == 0)
        {
            return 0;
        }

        string? password = null;
        if (server.PasswordCipher is { } cipher && (password = secrets.TryUnprotect(cipher, SecretProtector.MailPassword)) is null)
        {
            logger.LogWarning("The mail server password cannot be read (the key ring was lost); the weekly digest is not sent");
            return 0;
        }

        return await SendAsync(server, password, due.AddDays(-7), due, cancellationToken);
    }

    private async Task<int> SendAsync(MailSettings server, string? password, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var people = await db.Users.AsNoTracking()
            .Where(u => u.WeeklyDigest && u.DisabledAt == null && u.Email != null && u.InvitationHash == null)
            .Select(u => new { u.Id, Email = u.Email!, u.MailLanguage, u.DigestWhenQuiet, u.DigestProjects, u.Role })
            .ToListAsync(cancellationToken);
        if (people.Count == 0)
        {
            return 0;
        }

        // Each person gets the projects they can see (general ones and their teams'), or the ones of those they chose.
        var all = await db.Projects.AsNoTracking().Select(p => new { p.Id, p.TeamId }).ToListAsync(cancellationToken);
        var facts = (await DigestFacts.LoadAsync(db, [.. all.Select(p => p.Id)], from, to, cancellationToken)).ToDictionary(p => p.Id);

        var sent = 0;
        foreach (var person in people)
        {
            var access = await Teams.ProjectAccess.ForAsync(db, person.Id, person.Role, cancellationToken);
            var visible = all.Where(p => access.CanSee(p.TeamId)).Select(p => p.Id).ToList();
            var chosen = person.DigestProjects.Count == 0 ? visible : person.DigestProjects.Where(id => facts.ContainsKey(id) && visible.Contains(id)).ToList();
            var projects = facts.Values.Where(p => chosen.Contains(p.Id)).ToList();
            var (assigned, total) = await DigestFacts.AssignedAsync(db, person.Id, chosen, WeeklyDigestContent.MaxAssigned, cancellationToken);
            var content = WeeklyDigestContent.For(from, to, projects, assigned, total);
            if (!content.HasChanges && !person.DigestWhenQuiet)
            {
                continue;
            }

            var message = AlertMail.WeeklyDigest(person.Email, person.MailLanguage, content, links.PublicUrl, unsubscribe.TokenFor(person.Id));
            try
            {
                await mail.SendAsync(server, password, message, cancellationToken);
                sent++;
            }
            catch (MailException exception)
            {
                logger.LogWarning("The weekly digest to user {UserId} could not be sent: {Error}", person.Id, exception.Message);
            }
        }

        logger.LogInformation("Sent the weekly digest for {From} to {To} to {Count} users", from, to, sent);
        return sent;
    }
}
