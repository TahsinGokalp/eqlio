using System.Text;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;

namespace Eqlio.Core.Alerts;

/// <summary>Why a scan's alert is sent; one message lists every reason that applies.</summary>
/// <param name="NewIssues">The new and reopened issues severe enough for the project's rule; empty when that rule is off or none are.</param>
/// <param name="ScoreDrop">The points the score fell by, when that is at least the project's threshold.</param>
public sealed record AlertReasons(bool Failed, IReadOnlyList<AlertIssue> NewIssues, string? NewIssueSeverity, int? ScoreDrop)
{
    public bool Any => Failed || NewIssues.Count > 0 || ScoreDrop is not null;

    /// <summary>Decides which of the project's rules a scan meets.</summary>
    public static AlertReasons For(ScanFacts facts, ProjectAlerts rules)
    {
        var newIssues = facts.Completed && rules.NewIssues is { } least
            ? facts.NewIssues.Where(issue => AlertRules.IsAtLeast(issue.Impact, least)).ToList()
            : [];
        int? drop = facts.Completed && rules.ScoreDrop is { } threshold && facts.ScoreDrop is { } fell && fell >= threshold && fell > 0
            ? fell
            : null;
        return new AlertReasons(facts.Failed && rules.ScanFailed, newIssues, rules.NewIssues, drop);
    }
}

/// <summary>
/// Builds alert e-mails: a plain-text body and an HTML body with the same content. The HTML has the language set,
/// headings, a table with a caption and header cells, link text that says where it goes, and no images, colour-only
/// meaning or layout tables, so it reads the same with a screen reader or with styles stripped.
/// </summary>
public static class AlertMail
{
    /// <summary>The most issues one e-mail lists; the rest are counted.</summary>
    public const int MaxListedIssues = 20;

    public static MailMessage ForScan(ScanFacts facts, AlertReasons reasons, IReadOnlyList<string> to, string? publicUrl)
    {
        var text = AlertText.For(facts.Project.DefaultLanguage);
        var project = facts.Project.Name;
        var subject = reasons.Failed ? text["subject.failed", project]
            : reasons.NewIssues.Count > 0 ? text[reasons.NewIssueSeverity == AlertRules.Serious ? "subject.new.serious" : "subject.new.critical", project, reasons.NewIssues.Count]
            : text["subject.scoreDrop", project, facts.PreviousScore?.Value, facts.Score?.Value];

        var mail = new Builder(text, subject);
        mail.Heading(1, text["heading", project]);
        mail.Paragraph(text[facts.Failed ? "intro.failed" : "intro.completed", facts.Scan.Url, text.Report.Date(facts.Scan.CreatedAt)]);

        if (reasons.Failed)
        {
            mail.Heading(2, text["failed.heading"]);
            mail.Paragraph(text.Report.Problem(facts.Scan.Problem, facts.Scan.Error));
        }

        if (reasons.NewIssues.Count > 0)
        {
            mail.Heading(2, text["new.heading", reasons.NewIssues.Count]);
            mail.Paragraph(text[reasons.NewIssueSeverity == AlertRules.Serious ? "new.serious" : "new.critical"]);
            mail.Table(
                text["new.caption"],
                [text["new.rule"], text.Report["severity"], text["new.pages"], text["new.change"]],
                reasons.NewIssues.Take(MaxListedIssues).Select(issue => (IReadOnlyList<string>)
                [
                    RuleTexts.Help(text.Language, issue.RuleId, issue.Help).Text,
                    text.Report[issue.Impact],
                    text.Report.Number(issue.Pages),
                    text[issue.Change == ScanChangeKind.Reopened ? "change.reopened" : "change.new"],
                ]));
            if (reasons.NewIssues.Count > MaxListedIssues)
            {
                mail.Paragraph(text["new.more", reasons.NewIssues.Count - MaxListedIssues]);
            }
        }

        if (reasons.ScoreDrop is { } drop)
        {
            mail.Heading(2, text["score.heading"]);
            mail.Paragraph(text["score.drop", facts.PreviousScore?.Value, facts.Score?.Value, drop]);
            mail.Paragraph(text.Report["scoreNote"]);
        }

        if (publicUrl is not null)
        {
            mail.Link(text["open"], publicUrl.TrimEnd('/') + $"/scans/{facts.Scan.Id}");
        }
        else
        {
            mail.Paragraph(text["openWithoutLink"]);
        }

        mail.Footer(text["footer", project]);
        return mail.Build(to);
    }

    /// <summary>The message sent by "Send a test message" in the mail settings.</summary>
    public static MailMessage Test(string to, string? language)
    {
        var text = AlertText.For(language);
        var mail = new Builder(text, text["subject.test"]);
        mail.Heading(1, text["test.heading"]);
        mail.Paragraph(text["test.body"]);
        return mail.Build([to]);
    }

    /// <summary>The invitation to a new account, with the one-time link to choose a password.</summary>
    /// <param name="role">owner, admin, member or viewer.</param>
    public static MailMessage Invitation(string to, string? language, string invitedBy, string role, string link, DateTimeOffset expiresAt)
    {
        var text = AlertText.For(language);
        var mail = new Builder(text, text["subject.invitation"]);
        mail.Heading(1, text["invitation.heading"]);
        mail.Paragraph(text["invitation.body", invitedBy, text["role." + role]]);
        mail.Link(text["invitation.open"], link);
        mail.Paragraph(text["invitation.expires", text.Report.Date(expiresAt)]);
        mail.Paragraph(text["invitation.ignore"]);
        return mail.Build([to]);
    }

    /// <summary>
    /// An e-mail to one person about an issue: that it was assigned to them, or that a comment on it mentions them.
    /// Every text that people entered (the issue's title, the project's name, the comment) is encoded, never markup.
    /// </summary>
    /// <param name="actor">Who assigned it or wrote the comment; empty once that account is gone.</param>
    /// <param name="comment">The comment that mentions the person; empty for an assignment.</param>
    public static MailMessage ForIssue(
        string to, string? language, string project, long issueId, string issueTitle, string? actor, string? comment, string? publicUrl)
    {
        var text = AlertText.For(language);
        var mentioned = comment is not null;
        var mail = new Builder(text, text[mentioned ? "subject.issueMentioned" : "subject.issueAssigned", project]);
        mail.Heading(1, text[mentioned ? "issue.mentioned.heading" : "issue.assigned.heading"]);
        mail.Paragraph(text[mentioned ? "issue.mentioned.body" : "issue.assigned.body", actor ?? text["issue.someone"], project]);
        mail.Paragraph(issueTitle);
        if (comment is not null)
        {
            mail.Heading(2, text["issue.comment"]);
            foreach (var paragraph in comment.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                mail.Paragraph(paragraph);
            }
        }

        if (publicUrl is not null)
        {
            mail.Link(text["issue.open"], publicUrl.TrimEnd('/') + $"/issues/{issueId}");
        }
        else
        {
            mail.Paragraph(text["issue.openWithoutLink"]);
        }

        mail.Footer(text["issue.footer"]);
        return mail.Build([to]);
    }

    /// <summary>
    /// One person's weekly digest. Project names and issue titles that people entered are encoded, never markup.
    /// Every message carries the link that turns the digest off without signing in, and the headers that let mail
    /// programs do the same with one click, when the installation's public address is set.
    /// </summary>
    public static MailMessage WeeklyDigest(string to, string? language, WeeklyDigestContent digest, string? publicUrl, string unsubscribeToken)
    {
        var text = AlertText.For(language);
        var report = text.Report;
        var subject = digest.HasChanges
            ? text["subject.digest", digest.NewIssues, digest.FixedIssues]
            : text["subject.digestQuiet"];
        var mail = new Builder(text, subject);
        mail.Heading(1, text["digest.heading"]);
        mail.Paragraph(text["digest.intro", report.Date(digest.From), report.Date(digest.To)]);
        if (!digest.HasChanges)
        {
            mail.Paragraph(text["digest.quiet"]);
        }

        mail.Heading(2, text["digest.projects"]);
        if (digest.Projects.Count == 0)
        {
            mail.Paragraph(text["digest.noProjects"]);
        }
        else
        {
            mail.Table(
                text["digest.projects.caption"],
                [text["digest.project"], text["digest.score"], text["digest.new"], text["digest.fixed"], text["digest.failed"]],
                digest.Projects.Select(project => (IReadOnlyList<string>)
                [
                    project.Name,
                    Score(text, project),
                    report.Number(project.NewIssues.Count),
                    report.Number(project.FixedIssues),
                    report.Number(project.FailedScans.Count),
                ]));
        }

        mail.Heading(2, text["digest.top"]);
        if (digest.TopIssues.Count == 0)
        {
            mail.Paragraph(text["digest.top.none"]);
        }
        else
        {
            mail.Table(
                text["digest.top.caption"],
                [text["new.rule"], text["digest.project"], report["severity"], text["new.pages"]],
                digest.TopIssues.Select(item => (IReadOnlyList<string>)
                [
                    RuleTexts.Help(text.Language, item.Issue.RuleId, item.Issue.Help).Text,
                    item.Project,
                    report[item.Issue.Impact],
                    report.Number(item.Issue.Pages),
                ]));
        }

        var failed = digest.Projects.SelectMany(project => project.FailedScans.Select(scan => (project.Name, Scan: scan))).OrderBy(item => item.Scan.At).ToList();
        mail.Heading(2, text["digest.failedScans", failed.Count]);
        if (failed.Count == 0)
        {
            mail.Paragraph(text["digest.failedScans.none"]);
        }
        else
        {
            foreach (var (project, scan) in failed)
            {
                mail.Paragraph(text["digest.failedScan", project, scan.Url, report.Date(scan.At), report.Problem(scan.Problem, scan.Error)]);
            }
        }

        mail.Heading(2, text["digest.assigned", digest.AssignedTotal]);
        if (digest.AssignedTotal == 0)
        {
            mail.Paragraph(text["digest.assigned.none"]);
        }
        else
        {
            mail.Table(
                text["digest.assigned.caption"],
                [text["digest.issue"], text["digest.project"]],
                digest.Assigned.Select(issue => (IReadOnlyList<string>)
                [
                    issue.Title ?? RuleTexts.Help(text.Language, issue.RuleId, issue.Help ?? issue.RuleId).Text,
                    issue.Project,
                ]));
            if (digest.AssignedTotal > digest.Assigned.Count)
            {
                mail.Paragraph(text["new.more", digest.AssignedTotal - digest.Assigned.Count]);
            }
        }

        if (digest.Projects.Any(project => project.ScoreAfter is not null))
        {
            mail.Paragraph(report["scoreNote"]);
        }

        var headers = new Dictionary<string, string>();
        if (publicUrl is not null)
        {
            mail.Link(text["digest.open"], publicUrl.TrimEnd('/') + "/projects");
            mail.Footer(text["digest.footer"]);
            mail.Link(text["digest.unsubscribe"], DigestUnsubscribe.PageLink(publicUrl, unsubscribeToken));
            headers["List-Unsubscribe"] = $"<{DigestUnsubscribe.OneClickLink(publicUrl, unsubscribeToken)}>";
            headers["List-Unsubscribe-Post"] = "List-Unsubscribe=One-Click";
        }
        else
        {
            mail.Footer(text["digest.footer"] + " " + text["digest.unsubscribeWithoutLink"]);
        }

        return mail.Build([to]) with { Headers = headers };
    }

    private static string Score(AlertText text, DigestProject project)
    {
        var report = text.Report;
        if (project.ScoreAfter is not { Value: { } after })
        {
            return text["digest.score.none"];
        }

        return project.ScoreChange switch
        {
            null => report.Number(after),
            0 => text["digest.score.same", after],
            > 0 and var change => text["digest.score.up", project.ScoreBefore!.Value, after, change],
            var change => text["digest.score.down", project.ScoreBefore!.Value, after, -change],
        };
    }

    private sealed class Builder(AlertText text, string subject)
    {
        private const string Font = "font-family:Arial,Helvetica,sans-serif;";
        private readonly StringBuilder _html = new();
        private readonly StringBuilder _text = new();

        public void Heading(int level, string value)
        {
            var size = level == 1 ? "24px" : "19px";
            _html.Append($"<h{level} style=\"{Font}font-size:{size};line-height:1.3;margin:24px 0 8px;color:#1a1a1a;\">{Encode(value)}</h{level}>\n");
            if (_text.Length > 0)
            {
                _text.AppendLine();
            }

            _text.AppendLine(value);
            _text.AppendLine(new string(level == 1 ? '=' : '-', Math.Min(value.Length, 72)));
            _text.AppendLine();
        }

        public void Paragraph(string value)
        {
            _html.Append($"<p style=\"{Font}font-size:16px;line-height:1.5;margin:0 0 12px;color:#1a1a1a;\">{Encode(value)}</p>\n");
            _text.AppendLine(value);
            _text.AppendLine();
        }

        public void Table(string caption, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
        {
            const string cell = "border:1px solid #767676;padding:6px 8px;text-align:left;vertical-align:top;";
            _html.Append($"<table style=\"{Font}font-size:15px;border-collapse:collapse;margin:0 0 12px;color:#1a1a1a;\">\n");
            _html.Append($"<caption style=\"text-align:left;font-weight:bold;padding:0 0 6px;\">{Encode(caption)}</caption>\n<thead><tr>");
            foreach (var header in headers)
            {
                _html.Append($"<th scope=\"col\" style=\"{cell}background:#f2f2f2;\">{Encode(header)}</th>");
            }

            _html.Append("</tr></thead>\n<tbody>\n");
            foreach (var row in rows)
            {
                _html.Append("<tr>");
                for (var i = 0; i < row.Count; i++)
                {
                    _html.Append(i == 0
                        ? $"<th scope=\"row\" style=\"{cell}font-weight:normal;\">{Encode(row[i])}</th>"
                        : $"<td style=\"{cell}\">{Encode(row[i])}</td>");
                }

                _html.Append("</tr>\n");
                _text.AppendLine("- " + string.Join(" | ", row.Select((value, i) => i == 0 ? value : $"{headers[i]}{text.Report.Colon}{value}")));
            }

            _html.Append("</tbody>\n</table>\n");
            _text.AppendLine();
        }

        public void Link(string label, string url)
        {
            _html.Append($"<p style=\"{Font}font-size:16px;line-height:1.5;margin:16px 0;\"><a href=\"{Encode(url)}\" style=\"color:#1d4ed8;text-decoration:underline;\">{Encode(label)}</a></p>\n");
            _text.AppendLine($"{label}{text.Report.Colon}{url}");
            _text.AppendLine();
        }

        public void Footer(string value)
        {
            _html.Append($"<hr style=\"border:0;border-top:1px solid #767676;margin:24px 0 12px;\">\n<p style=\"{Font}font-size:14px;line-height:1.5;margin:0;color:#404040;\">{Encode(value)}</p>\n");
            _text.AppendLine("--");
            _text.AppendLine(value);
        }

        public MailMessage Build(IReadOnlyList<string> to)
        {
            var html = $"""
                <!DOCTYPE html>
                <html lang="{text.Language}" dir="ltr">
                <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>{Encode(subject)}</title>
                </head>
                <body style="margin:0;padding:16px;background:#ffffff;">
                <div role="article" aria-label="{Encode(subject)}" lang="{text.Language}" style="max-width:640px;">
                {_html}</div>
                </body>
                </html>
                """;
            return new MailMessage(to, subject, _text.ToString().TrimEnd() + "\n", html, text.Language);
        }

        // Only the characters that have a meaning in HTML (attributes are in double quotes); the message is UTF-8, so letters such as ğ or ü stay as they are.
        private static string Encode(string value) => value
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal);
    }
}
