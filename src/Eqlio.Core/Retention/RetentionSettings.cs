namespace Eqlio.Core.Retention;

/// <summary>
/// How long the results of a project's scans are kept (see <c>docs/retention.md</c>). Both limits may be set; a scan
/// past either one has its results removed. With neither set, results are kept for good.
/// </summary>
public class RetentionSettings
{
    /// <summary>Keep the results of this many latest finished scans of a project; empty for no limit.</summary>
    public int? KeepScans { get; set; }

    /// <summary>Keep the results of scans started in this many days; empty for no limit.</summary>
    public int? KeepDays { get; set; }

    public bool Unlimited => KeepScans is null && KeepDays is null;

    public RetentionSettings Copy() => new() { KeepScans = KeepScans, KeepDays = KeepDays };
}

public static class RetentionRules
{
    public const int MaxKeepScans = 10_000;

    public const int MaxKeepDays = 36_500;

    /// <summary>Checks the two limits; an empty one means no limit.</summary>
    public static RetentionSettings? Validate(int? keepScans, int? keepDays, Dictionary<string, string[]> errors)
    {
        if (keepScans is < 1 or > MaxKeepScans)
        {
            errors["keepScans"] = [$"Enter a whole number from 1 to {MaxKeepScans}, or leave it empty."];
        }

        if (keepDays is < 1 or > MaxKeepDays)
        {
            errors["keepDays"] = [$"Enter a whole number from 1 to {MaxKeepDays}, or leave it empty."];
        }

        return errors.Count > 0 ? null : new RetentionSettings { KeepScans = keepScans, KeepDays = keepDays };
    }
}
