using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Audits;

/// <summary>
/// The assistive technology and user test sessions of an audit as a report shows them: each session with its tasks,
/// and the coverage of assistive technology and browser combinations. Testers are named "Tester 1", "Tester 2"… in
/// the order of the sessions unless the report asks for the names as entered; a disability category appears only when
/// consent was recorded (the database refuses it otherwise).
/// </summary>
public sealed record UserTestSummary(IReadOnlyList<UserTestSummary.Session> Sessions, IReadOnlyList<UserTestSummary.Combination> Coverage)
{
    public static readonly UserTestSummary Empty = new([], []);

    /// <param name="Tester">The name as entered, or null when the report keeps testers anonymous.</param>
    /// <param name="Number">The tester's number in the report, the same for every session of the same entered name.</param>
    public sealed record Session(
        DateOnly Date,
        int Number,
        string? Tester,
        bool Participant,
        DisabilityCategory? DisabilityCategory,
        AssistiveTechnologyKind AssistiveTechnology,
        string? AssistiveTechnologyName,
        string? AssistiveTechnologyVersion,
        string? Browser,
        string? OperatingSystem,
        string? Device,
        string? Observations,
        IReadOnlyList<TaskRow> Tasks);

    public sealed record TaskRow(string Title, TestTaskOutcome? Outcome, string? Observation);

    /// <summary>One combination of assistive technology, browser and operating system, with how its tasks went.</summary>
    public sealed record Combination(
        AssistiveTechnologyKind AssistiveTechnology,
        string? AssistiveTechnologyName,
        string? Browser,
        string? OperatingSystem,
        int Sessions,
        int Completed,
        int Struggled,
        int NotCompleted,
        int NotTried);

    /// <param name="nameTesters">Whether to keep the testers' names as entered; otherwise they are numbered only.</param>
    public static async Task<UserTestSummary> LoadAsync(EqlioDbContext db, Guid auditId, bool nameTesters, CancellationToken cancellationToken)
    {
        var sessions = await db.AuditTestSessions.AsNoTracking()
            .Where(s => s.AuditId == auditId)
            .Include(s => s.Tasks)
            .OrderBy(s => s.Date)
            .ThenBy(s => s.Id)
            .ToListAsync(cancellationToken);
        return From(sessions, nameTesters);
    }

    public static UserTestSummary From(IReadOnlyList<AuditTestSession> sessions, bool nameTesters)
    {
        var numbers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<Session>();
        foreach (var session in sessions)
        {
            var key = session.Tester.Trim();
            if (!numbers.TryGetValue(key, out var number))
            {
                number = numbers.Count + 1;
                numbers[key] = number;
            }

            rows.Add(new Session(
                session.Date,
                number,
                nameTesters ? session.Tester : null,
                session.Participant,
                session.Consent ? session.DisabilityCategory : null,
                session.AssistiveTechnology,
                session.AssistiveTechnologyName,
                session.AssistiveTechnologyVersion,
                session.Browser,
                session.OperatingSystem,
                session.Device,
                session.Observations,
                [.. session.Tasks.OrderBy(t => t.Position).Select(t => new TaskRow(t.Title, t.Outcome, t.Observation))]));
        }

        var coverage = rows
            .GroupBy(s => (s.AssistiveTechnology, Name: Fold(s.AssistiveTechnologyName), Browser: Fold(s.Browser), System: Fold(s.OperatingSystem)))
            .Select(g =>
            {
                var first = g.First();
                var tasks = g.SelectMany(s => s.Tasks).ToList();
                return new Combination(
                    first.AssistiveTechnology,
                    first.AssistiveTechnologyName,
                    first.Browser,
                    first.OperatingSystem,
                    g.Count(),
                    tasks.Count(t => t.Outcome == TestTaskOutcome.Completed),
                    tasks.Count(t => t.Outcome == TestTaskOutcome.Struggled),
                    tasks.Count(t => t.Outcome == TestTaskOutcome.NotCompleted),
                    tasks.Count(t => t.Outcome is null));
            })
            .OrderBy(c => c.AssistiveTechnology)
            .ThenBy(c => c.AssistiveTechnologyName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(c => c.Browser, StringComparer.OrdinalIgnoreCase)
            .ThenBy(c => c.OperatingSystem, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return new UserTestSummary(rows, coverage);
    }

    /// <summary>The same product or browser written in another case or with extra spaces counts once.</summary>
    private static string Fold(string? value) => (value ?? string.Empty).Trim().ToLowerInvariant();
}
