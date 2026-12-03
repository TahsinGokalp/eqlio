namespace Eqlio.Core.Rules;

/// <summary>The rules of one rule engine version. Built from the engine when a worker first runs that version.</summary>
public class RuleCatalog
{
    /// <summary>The engine's version, for example <c>4.14.0</c>.</summary>
    public required string EngineVersion { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public List<EngineRule> Rules { get; set; } = [];
}
