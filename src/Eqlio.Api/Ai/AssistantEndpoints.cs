using System.Text;
using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Ai.Assistant;
using Eqlio.Core.Ai.Summary;
using Eqlio.Core.Data;
using Eqlio.Core.Organization;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Ai;

/// <param name="Question">1 to 2,000 characters.</param>
/// <param name="Conversation">The conversation to continue; a new one is started without it.</param>
/// <param name="Lang">The language to answer in, the interface's: <c>en</c>, <c>tr</c>, <c>de</c> and the others.</param>
public record AssistantQuestionRequest(string? Question, Guid? Conversation, string? Lang);

/// <param name="KeepDays">1 to 3,650 days after its last question a conversation is removed.</param>
/// <param name="DailyRequestsPerUser">1 to 100,000 requests to the model per person in 24 hours; null for no limit.</param>
public record AssistantSettingsRequest(int? KeepDays, int? DailyRequestsPerUser);

public record AssistantSettingsDto(int KeepDays, int? DailyRequestsPerUser);

public record AssistantConversationDto(Guid Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public record AssistantConversationDetailDto(
    Guid Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, IReadOnlyList<AssistantMessageDto> Messages);

/// <param name="Role"><c>user</c> or <c>assistant</c>.</param>
/// <param name="Links">The links the answer may show; any other link was turned into text before it was stored.</param>
/// <param name="UnverifiedNumbers">Numbers in the answer not found in the tools' data or the conversation.</param>
/// <param name="ConformanceClaims">Phrases in the answer that state or deny conformance.</param>
public record AssistantMessageDto(
    long Id,
    string Role,
    string Text,
    string? Model,
    IReadOnlyList<string> Tools,
    IReadOnlyList<string> Links,
    IReadOnlyList<string> UnverifiedNumbers,
    IReadOnlyList<string> ConformanceClaims,
    DateTimeOffset CreatedAt)
{
    public static AssistantMessageDto From(AssistantMessage message) => new(
        message.Id, message.Role, message.Text, message.Model, message.Tools, message.Links,
        message.UnverifiedNumbers, message.ConformanceClaims, message.CreatedAt);
}

/// <summary>
/// The assistant (AI-07): questions about one project's results, answered by the model of the <c>assistant</c> task
/// with read-only tools bound to that project (<see cref="AssistantTools"/>). Conversations belong to the person who
/// asked and are only ever shown to them.
/// </summary>
public static class AssistantEndpoints
{
    public static void MapAssistantEndpoints(this RouteGroupBuilder api)
    {
        var assistant = api.MapGroup("/projects/{id:guid}/assistant").WithTags("AI");

        assistant.MapPost("/questions", Ask)
            .RequireRole(UserRole.Viewer)
            .WithSummary("Ask the assistant about the project's results; streamed as NDJSON lines")
            .Produces(StatusCodes.Status200OK, contentType: "application/x-ndjson")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict)
            .Produces<ErrorCodeDto>(StatusCodes.Status429TooManyRequests)
            .Produces<ErrorCodeDto>(StatusCodes.Status502BadGateway);
        assistant.MapGet("/conversations", Conversations)
            .WithSummary("Your conversations with the assistant about the project, newest first")
            .Produces<List<AssistantConversationDto>>();
        assistant.MapGet("/conversations/{conversationId:guid}", Conversation)
            .WithSummary("One of your conversations with its questions and answers")
            .Produces<AssistantConversationDetailDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        assistant.MapDelete("/conversations/{conversationId:guid}", Delete)
            .RequireRole(UserRole.Viewer)
            .WithSummary("Delete one of your conversations")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        assistant.MapDelete("/conversations", DeleteAll)
            .RequireRole(UserRole.Viewer)
            .WithSummary("Delete all your conversations about the project")
            .Produces(StatusCodes.Status204NoContent);

        api.MapGet("/ai/assistant", Settings).RequireRole(UserRole.Admin).WithTags("AI")
            .WithSummary("How long assistant conversations are kept and the daily request limit per person")
            .Produces<AssistantSettingsDto>();
        api.MapPut("/ai/assistant", SaveSettings).RequireRole(UserRole.Admin).WithTags("AI")
            .WithSummary("Set how long assistant conversations are kept and the daily request limit per person")
            .Produces<AssistantSettingsDto>()
            .ProducesValidationProblem();
    }

    /// <summary>
    /// Answers newline-delimited JSON: <c>{"type":"tool","tools":[…]}</c> each time the model reads data,
    /// <c>{"type":"text","text":…}</c> for each piece of the answer as it is written, then <c>{"type":"done",
    /// "conversation":…,"message":…}</c> with the checked answer as stored, or <c>{"type":"error","code":"failed"}</c>.
    /// </summary>
    private static async Task<IResult> Ask(
        Guid id,
        AssistantQuestionRequest? request,
        HttpContext context,
        EqlioDbContext db,
        AiService ai,
        ScanSummarizer summarizer,
        TimeProvider time,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var logger = loggers.CreateLogger(typeof(AssistantEndpoints));
        var language = request?.Lang ?? "en";
        var question = request?.Question?.Trim() ?? string.Empty;
        var errors = new Dictionary<string, string[]>();
        if (!ExplanationPrompt.SupportedLanguages.Contains(language))
        {
            errors["lang"] = [$"Use one of: {string.Join(", ", ExplanationPrompt.SupportedLanguages)}."];
        }

        if (question.Length == 0)
        {
            errors["question"] = ["Enter a question."];
        }
        else if (question.Length > AssistantMessage.QuestionMaxLength)
        {
            errors["question"] = [$"Use at most {AssistantMessage.QuestionMaxLength} characters."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var project = await db.Projects.AsNoTracking().Where(p => p.Id == id).Select(p => p.Name).FirstOrDefaultAsync(cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        try
        {
            await ai.ModelAsync(AiTask.Assistant, cancellationToken);
        }
        catch (AiNotConfiguredException)
        {
            return Results.Conflict(new { code = "notConfigured" });
        }

        var userId = context.CurrentUser().Id;
        var now = time.GetUtcNow();
        var settings = await AssistantRetention.SettingsAsync(db, cancellationToken);
        if (settings.DailyRequestsPerUser is { } limit)
        {
            var since = now.AddDays(-1);
            var used = await db.AiUsages.CountAsync(
                u => u.UserId == userId && u.Task == AiTask.Assistant && u.StartedAt >= since, cancellationToken);
            if (used >= limit)
            {
                return Results.Json(new { code = "limitReached" }, statusCode: StatusCodes.Status429TooManyRequests);
            }
        }

        var cutoff = AssistantRetention.Cutoff(settings, now);
        AssistantConversation? conversation = null;
        List<AssistantMessage> history = [];
        if (request!.Conversation is { } conversationId)
        {
            conversation = await db.AssistantConversations.FirstOrDefaultAsync(
                c => c.Id == conversationId && c.ProjectId == id && c.UserId == userId && c.UpdatedAt >= cutoff, cancellationToken);
            if (conversation is null)
            {
                return Results.NotFound();
            }

            history = await db.AssistantMessages
                .AsNoTracking()
                .Where(m => m.ConversationId == conversationId)
                .OrderByDescending(m => m.Id)
                .Take(AssistantPrompt.MaxHistoryMessages)
                .ToListAsync(cancellationToken);
            history.Reverse();
        }

        var known = new StringBuilder(question);
        var links = new HashSet<string>(StringComparer.Ordinal);
        foreach (var message in history)
        {
            known.Append('\n').Append(message.Text);
            links.UnionWith(message.Links);
        }

        var messages = new List<AiMessage>(history.Select(m => m.Role == "user" ? AiMessage.User(m.Text) : AiMessage.Assistant(m.Text)))
        {
            AiMessage.User(question),
        };
        var system = AssistantPrompt.System(language, project);
        var tools = new AssistantTools(db, summarizer, id, language);
        var newLinks = new List<string>();
        var named = new List<(string Text, string Link)>();
        var toolsUsed = new List<string>();
        var answer = new StringBuilder();
        var started = false;
        string? model = null;

        async Task WriteAsync(object line)
        {
            if (!started)
            {
                started = true;
                await ExplanationEndpoints.StartAsync(context);
            }

            await ExplanationEndpoints.WriteAsync(context, line, cancellationToken);
        }

        try
        {
            for (var round = 0; round <= AssistantPrompt.MaxToolRounds; round++)
            {
                // The last round offers no tools, so the model answers with what it has read.
                var offered = round < AssistantPrompt.MaxToolRounds ? AssistantTools.Definitions : null;
                var roundText = new StringBuilder();
                var result = await ai.StreamAsync(
                    AiTask.Assistant,
                    new AiPrompt(system, messages, AssistantPrompt.MaxTokens, offered, RequireTool: round == 0),
                    async piece =>
                    {
                        roundText.Append(piece);
                        await WriteAsync(new { type = "text", text = piece });
                    },
                    cancellationToken,
                    userId);
                model = result.Model;

                if (result.ToolCalls is not { Count: > 0 } calls || offered is null)
                {
                    answer.Append(roundText);
                    break;
                }

                // Text written before asking for tools ("let me look that up") is not part of the answer; the
                // interface drops it when the tools are announced, and the answer is written after they ran.

                await WriteAsync(new { type = "tool", tools = calls.Select(c => c.Name).Distinct().ToList() });
                var results = new List<AiToolResult>();
                for (var index = 0; index < calls.Count; index++)
                {
                    var call = calls[index];
                    string content;
                    if (index >= AssistantPrompt.MaxCallsPerRound)
                    {
                        content = AssistantPrompt.Result(
                            $"{{\"error\":\"At most {AssistantPrompt.MaxCallsPerRound} tool calls at a time; ask again for this one.\"}}");
                    }
                    else
                    {
                        var outcome = await tools.RunAsync(call, cancellationToken);
                        logger.LogDebug(
                            "Assistant tool {Tool} with {Arguments}: {Outcome}",
                            call.Name, call.Arguments.ToJsonString(), outcome.Failed ? "error" : "ok");
                        if (db.ChangeTracker.HasChanges())
                        {
                            // The tools only read; a tracked change would be saved with the next usage record.
                            throw new InvalidOperationException($"The assistant tool '{call.Name}' changed data.");
                        }

                        var json = AssistantTools.Serialize(outcome.Result);
                        known.Append('\n').Append(json);
                        named.AddRange(AssistantPrompt.NamedLinksIn(outcome.Result));
                        foreach (var link in AssistantPrompt.LinksIn(outcome.Result))
                        {
                            if (links.Add(link))
                            {
                                newLinks.Add(link);
                            }
                        }

                        toolsUsed.Add(call.Name);
                        content = AssistantPrompt.Result(json);
                    }

                    results.Add(new AiToolResult(call.Id, content));
                }

                messages.Add(AiMessage.AssistantCalls(result.Text, calls));
                messages.Add(AiMessage.Results(results));
            }
        }
        catch (AiNotConfiguredException)
        {
            return started ? await FailAsync(context, cancellationToken) : Results.Conflict(new { code = "notConfigured" });
        }
        catch (AiRequestFailedException)
        {
            // The reason is in the usage records; it is in English and may name the provider's address.
            return started ? await FailAsync(context, cancellationToken) : Results.Json(new { code = "failed" }, statusCode: 502);
        }

        var check = AssistantPrompt.Check(AssistantPrompt.AddLinks(answer.ToString(), named), links, known.ToString());
        if (check.Text.Length == 0)
        {
            return started ? await FailAsync(context, cancellationToken) : Results.Json(new { code = "failed" }, statusCode: 502);
        }

        now = time.GetUtcNow();
        if (conversation is null)
        {
            conversation = new AssistantConversation
            {
                Id = Guid.CreateVersion7(),
                ProjectId = id,
                UserId = userId,
                Title = AssistantPrompt.Title(question),
                CreatedAt = now,
                UpdatedAt = now,
            };
            db.AssistantConversations.Add(conversation);
        }
        else
        {
            conversation.UpdatedAt = now;
        }

        db.AssistantMessages.Add(new AssistantMessage
        {
            ConversationId = conversation.Id,
            Role = "user",
            Text = question,
            CreatedAt = now,
        });
        var reply = new AssistantMessage
        {
            ConversationId = conversation.Id,
            Role = "assistant",
            Text = check.Text.Length <= AssistantMessage.TextMaxLength ? check.Text : check.Text[..AssistantMessage.TextMaxLength],
            Model = model,
            Tools = [.. toolsUsed.Distinct()],
            Links = [.. newLinks],
            UnverifiedNumbers = [.. check.UnverifiedNumbers],
            ConformanceClaims = [.. check.ConformanceClaims],
            CreatedAt = now,
        };
        db.AssistantMessages.Add(reply);
        await db.SaveChangesAsync(CancellationToken.None);

        // Links offered in earlier answers of the conversation stay valid; the message lists them all.
        var shown = AssistantMessageDto.From(reply) with { Links = [.. links] };
        await WriteAsync(new
        {
            type = "done",
            conversation = new AssistantConversationDto(conversation.Id, conversation.Title, conversation.CreatedAt, conversation.UpdatedAt),
            message = shown,
        });
        return Results.Empty;
    }

    private static async Task<IResult> FailAsync(HttpContext context, CancellationToken cancellationToken)
    {
        await ExplanationEndpoints.WriteAsync(context, new { type = "error", code = "failed" }, cancellationToken);
        return Results.Empty;
    }

    private static async Task<IResult> Conversations(
        Guid id, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var userId = context.CurrentUser().Id;
        var cutoff = AssistantRetention.Cutoff(await AssistantRetention.SettingsAsync(db, cancellationToken), time.GetUtcNow());
        var list = await db.AssistantConversations
            .AsNoTracking()
            .Where(c => c.ProjectId == id && c.UserId == userId && c.UpdatedAt >= cutoff)
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new AssistantConversationDto(c.Id, c.Title, c.CreatedAt, c.UpdatedAt))
            .ToListAsync(cancellationToken);
        return Results.Ok(list);
    }

    private static async Task<IResult> Conversation(
        Guid id, Guid conversationId, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var userId = context.CurrentUser().Id;
        var cutoff = AssistantRetention.Cutoff(await AssistantRetention.SettingsAsync(db, cancellationToken), time.GetUtcNow());
        var conversation = await db.AssistantConversations
            .AsNoTracking()
            .Include(c => c.Messages.OrderBy(m => m.Id))
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.ProjectId == id && c.UserId == userId && c.UpdatedAt >= cutoff, cancellationToken);
        if (conversation is null)
        {
            return Results.NotFound();
        }

        // Every answer may show the links offered up to it in the conversation.
        var links = new List<string>();
        var messages = new List<AssistantMessageDto>();
        foreach (var message in conversation.Messages)
        {
            links.AddRange(message.Links.Where(link => !links.Contains(link)));
            messages.Add(AssistantMessageDto.From(message) with { Links = message.Role == "assistant" ? [.. links] : [] });
        }

        return Results.Ok(new AssistantConversationDetailDto(
            conversation.Id, conversation.Title, conversation.CreatedAt, conversation.UpdatedAt, messages));
    }

    private static async Task<IResult> Delete(
        Guid id, Guid conversationId, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var userId = context.CurrentUser().Id;
        var deleted = await db.AssistantConversations
            .Where(c => c.Id == conversationId && c.ProjectId == id && c.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted == 0 ? Results.NotFound() : Results.NoContent();
    }

    private static async Task<IResult> DeleteAll(Guid id, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var userId = context.CurrentUser().Id;
        await db.AssistantConversations.Where(c => c.ProjectId == id && c.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> Settings(EqlioDbContext db, CancellationToken cancellationToken)
    {
        var settings = await AssistantRetention.SettingsAsync(db, cancellationToken);
        return Results.Ok(new AssistantSettingsDto(settings.KeepDays, settings.DailyRequestsPerUser));
    }

    private static async Task<IResult> SaveSettings(
        AssistantSettingsRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.KeepDays is not { } keepDays || keepDays < AssistantSettings.MinKeepDays || keepDays > AssistantSettings.MaxKeepDays)
        {
            errors["keepDays"] = [$"Enter a whole number from {AssistantSettings.MinKeepDays} to {AssistantSettings.MaxKeepDays}."];
        }

        if (request.DailyRequestsPerUser is { } daily && (daily < 1 || daily > AssistantSettings.MaxDailyRequests))
        {
            errors["dailyRequestsPerUser"] = [$"Enter a whole number from 1 to {AssistantSettings.MaxDailyRequests}, or leave it empty for no limit."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var settings = await db.OrganizationSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = new OrganizationSettings();
            db.OrganizationSettings.Add(settings);
        }

        settings.Assistant = new AssistantSettings { KeepDays = request.KeepDays!.Value, DailyRequestsPerUser = request.DailyRequestsPerUser };
        settings.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new AssistantSettingsDto(settings.Assistant.KeepDays, settings.Assistant.DailyRequestsPerUser));
    }
}
