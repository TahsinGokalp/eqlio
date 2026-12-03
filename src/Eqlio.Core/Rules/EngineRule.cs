namespace Eqlio.Core.Rules;

/// <summary>One rule of a rule engine version, with the WCAG success criteria it checks.</summary>
public class EngineRule
{
    public long Id { get; set; }

    public required string EngineVersion { get; set; }

    public required string RuleId { get; set; }

    /// <summary>The rule's usual severity: critical, serious, moderate or minor. A single result may differ.</summary>
    public required string Impact { get; set; }

    /// <summary>The rule checks good practice that no WCAG success criterion requires.</summary>
    public bool BestPractice { get; set; }

    /// <summary>The engine runs the rule unless told otherwise.</summary>
    public bool EnabledByDefault { get; set; }

    /// <summary>The engine marks the rule as experimental; such rules are not run.</summary>
    public bool Experimental { get; set; }

    /// <summary>The engine marks the rule as deprecated; such rules are not run.</summary>
    public bool Deprecated { get; set; }

    public required string Help { get; set; }

    public string? Description { get; set; }

    public string? HelpUrl { get; set; }

    /// <summary>The engine's tags for the rule, as it gave them.</summary>
    public string[] Tags { get; set; } = [];

    /// <summary>Numbers of the WCAG success criteria the rule checks, for example <c>1.4.3</c>.</summary>
    public string[] Criteria { get; set; } = [];

    /// <summary>Whether a scan runs the rule: neither experimental nor deprecated.</summary>
    public bool Runnable => !Experimental && !Deprecated;
}
