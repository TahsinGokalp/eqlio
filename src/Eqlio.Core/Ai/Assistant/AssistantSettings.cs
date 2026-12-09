namespace Eqlio.Core.Ai.Assistant;

/// <summary>How long assistant conversations are kept and how many model requests each person may make per day.</summary>
public class AssistantSettings
{
    public const int DefaultKeepDays = 90;
    public const int MinKeepDays = 1;
    public const int MaxKeepDays = 3650;
    public const int MaxDailyRequests = 100000;

    /// <summary>A conversation not used for this many days is removed by the nightly clean-up and no longer shown.</summary>
    public int KeepDays { get; set; } = DefaultKeepDays;

    /// <summary>
    /// The most requests to the model one person may make in 24 hours (a question needs one request, and one more for
    /// each round of tools); null for no limit.
    /// </summary>
    public int? DailyRequestsPerUser { get; set; }

    public AssistantSettings Copy() => new() { KeepDays = KeepDays, DailyRequestsPerUser = DailyRequestsPerUser };
}
