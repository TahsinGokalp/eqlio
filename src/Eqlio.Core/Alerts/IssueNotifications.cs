using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Core.Alerts;

/// <summary>Queues e-mails about issues to the people they concern.</summary>
public interface IIssueNotificationQueue
{
    /// <summary>Tells <paramref name="recipient"/> that <paramref name="issueIds"/> were assigned to them by <paramref name="actorId"/>.</summary>
    void Assigned(IReadOnlyCollection<long> issueIds, Guid recipient, Guid actorId);

    /// <summary>Tells <paramref name="recipients"/> that the comment mentions them.</summary>
    void Mentioned(long commentId, IReadOnlyCollection<Guid> recipients);
}

/// <summary>
/// Sends the e-mails about issues, on the alerts queue: to the person an issue was assigned to, and to the people a
/// comment mentions. Nothing is sent without a mail server, to disabled accounts, or to people who turned these
/// e-mails off; each goes in the language the person chose for them.
/// </summary>
public sealed class IssueNotifications(
    EqlioDbContext db,
    SecretProtector secrets,
    IMailSender mail,
    AlertLinks links,
    ILogger<IssueNotifications> logger)
{
    /// <summary>At most this many issues of one bulk assignment are named one by one; one e-mail each.</summary>
    public const int MaxAssignedMails = 10;

    [AutomaticRetry(Attempts = 0)]
    public async Task AssignedAsync(long[] issueIds, Guid recipient, Guid actorId, CancellationToken cancellationToken)
    {
        // Still assigned to them when the job runs; an assignment taken back at once sends nothing.
        var ids = await db.Issues.AsNoTracking()
            .Where(issue => issueIds.Contains(issue.Id) && issue.AssigneeId == recipient)
            .OrderBy(issue => issue.Id)
            .Select(issue => issue.Id)
            .Take(MaxAssignedMails)
            .ToListAsync(cancellationToken);
        foreach (var id in ids)
        {
            await SendAsync(id, [recipient], actorId, comment: null, cancellationToken);
        }
    }

    [AutomaticRetry(Attempts = 0)]
    public async Task MentionedAsync(long commentId, Guid[] recipients, CancellationToken cancellationToken)
    {
        var comment = await db.IssueComments.AsNoTracking().FirstOrDefaultAsync(c => c.Id == commentId, cancellationToken);
        if (comment is null)
        {
            return;
        }

        await SendAsync(comment.IssueId, recipients.Where(id => id != comment.AuthorId).ToArray(), comment.AuthorId, comment.Body, cancellationToken);
    }

    private async Task SendAsync(long issueId, Guid[] recipients, Guid? actorId, string? comment, CancellationToken cancellationToken)
    {
        // Nobody hears about an issue of a project they cannot see, for example one of a team they are not in.
        var team = await db.Issues.AsNoTracking()
            .Where(issue => issue.Id == issueId)
            .Select(issue => db.Projects.Where(p => p.Id == issue.ProjectId).Select(p => p.TeamId).FirstOrDefault())
            .FirstOrDefaultAsync(cancellationToken);
        var viewers = Teams.ProjectAccess.UsersWhoCan(db, team, Accounts.UserRole.Viewer).Select(u => u.Id);
        var people = await db.Users.AsNoTracking()
            .Where(u => recipients.Contains(u.Id) && u.Id != actorId && u.DisabledAt == null && u.IssueNotifications && u.Email != null)
            .Where(u => viewers.Contains(u.Id))
            .Select(u => new { Email = u.Email!, u.MailLanguage })
            .ToListAsync(cancellationToken);
        if (people.Count == 0)
        {
            return;
        }

        var settings = await db.Set<MailSettings>().AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            return;
        }

        string? password = null;
        if (settings.PasswordCipher is { } cipher && (password = secrets.TryUnprotect(cipher, SecretProtector.MailPassword)) is null)
        {
            logger.LogWarning("The mail server password cannot be read (the key ring was lost); issue e-mails are not sent");
            return;
        }

        var issue = await db.Issues.AsNoTracking()
            .Where(i => i.Id == issueId)
            .Select(i => new
            {
                i.Title,
                Project = db.Projects.Where(p => p.Id == i.ProjectId).Select(p => p.Name).First(),
                Help = db.ScanIssues.Where(o => o.IssueId == i.Id).OrderByDescending(o => o.Id).Select(o => o.Help).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (issue is null)
        {
            return;
        }

        var actor = actorId is null ? null : await db.Users.AsNoTracking().Where(u => u.Id == actorId).Select(u => u.Email).FirstOrDefaultAsync(cancellationToken);
        foreach (var person in people)
        {
            var message = AlertMail.ForIssue(
                person.Email, person.MailLanguage, issue.Project, issueId, issue.Title ?? issue.Help ?? string.Empty, actor, comment, links.PublicUrl);
            try
            {
                await mail.SendAsync(settings, password, message, cancellationToken);
            }
            catch (MailException exception)
            {
                logger.LogWarning("An e-mail about issue {IssueId} could not be sent: {Error}", issueId, exception.Message);
            }
        }
    }
}

public sealed class HangfireIssueNotificationQueue(IBackgroundJobClient jobs) : IIssueNotificationQueue
{
    public void Assigned(IReadOnlyCollection<long> issueIds, Guid recipient, Guid actorId)
    {
        var ids = issueIds.ToArray();
        jobs.Enqueue<IssueNotifications>(ScanAlerts.Queue, n => n.AssignedAsync(ids, recipient, actorId, CancellationToken.None));
    }

    public void Mentioned(long commentId, IReadOnlyCollection<Guid> recipients)
    {
        var ids = recipients.ToArray();
        jobs.Enqueue<IssueNotifications>(ScanAlerts.Queue, n => n.MentionedAsync(commentId, ids, CancellationToken.None));
    }
}
