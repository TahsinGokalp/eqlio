namespace Eqlio.Core.Issues;

/// <summary>
/// A comment on an issue. The text is stored as it was written and is always shown as plain text; addresses in it are
/// turned into links by the interface, never markup in it.
/// </summary>
public class IssueComment
{
    public const int BodyMaxLength = 5000;

    public long Id { get; set; }

    public long IssueId { get; set; }

    /// <summary>The person who wrote it; empty once the account is deleted.</summary>
    public Guid? AuthorId { get; set; }

    public required string Body { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>When the text was last changed; empty while it never was.</summary>
    public DateTimeOffset? EditedAt { get; set; }
}
