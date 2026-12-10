namespace Eqlio.Core.Ai.Assistant;

/// <summary>
/// A conversation with the assistant about one project. It belongs to the person who started it: nobody else can
/// read it, not even an administrator, and it is deleted with the person, with the project, when they delete it, or
/// when it has not been used for longer than the installation keeps conversations.
/// </summary>
public class AssistantConversation
{
    public const int TitleMaxLength = 120;

    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Guid UserId { get; set; }

    /// <summary>The start of the first question.</summary>
    public required string Title { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>When the last question was asked; the retention period counts from here.</summary>
    public DateTimeOffset UpdatedAt { get; set; }

    public List<AssistantMessage> Messages { get; set; } = [];
}

/// <summary>A question or an answer. Tool calls and their results are not kept, only the links an answer may show.</summary>
public class AssistantMessage
{
    public const int QuestionMaxLength = 2000;
    public const int TextMaxLength = 20000;

    public long Id { get; set; }

    public Guid ConversationId { get; set; }

    /// <summary><c>user</c> or <c>assistant</c>.</summary>
    public required string Role { get; set; }

    public required string Text { get; set; }

    /// <summary>The model that wrote an answer.</summary>
    public string? Model { get; set; }

    /// <summary>The tools an answer read its data with, by name, in the order called.</summary>
    public string[] Tools { get; set; } = [];

    /// <summary>The links the tools offered for an answer; only these are shown as links, in it and in later answers.</summary>
    public string[] Links { get; set; } = [];

    /// <summary>Numbers in an answer that are not in the tools' data or the questions, as written.</summary>
    public string[] UnverifiedNumbers { get; set; } = [];

    /// <summary>Phrases in an answer that state or deny conformance, as written.</summary>
    public string[] ConformanceClaims { get; set; } = [];

    public DateTimeOffset CreatedAt { get; set; }
}
