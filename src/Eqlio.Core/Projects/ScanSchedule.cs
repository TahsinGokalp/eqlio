using System.Globalization;
using Cronos;

namespace Eqlio.Core.Projects;

/// <summary>
/// When a project's site is scanned on its own. Stored with the project as JSON; a project without one is only
/// scanned when someone starts a scan.
/// </summary>
public class ScanSchedule
{
    /// <summary><c>daily</c>, <c>weekly</c> or <c>monthly</c>.</summary>
    public string Frequency { get; set; } = ScheduleRules.Daily;

    /// <summary>For a weekly schedule, the days it runs on (<c>monday</c> … <c>sunday</c>), in week order.</summary>
    public List<string> Days { get; set; } = [];

    /// <summary>For a monthly schedule, the day of the month from 1 to 28, or 0 for the last day of the month.</summary>
    public int DayOfMonth { get; set; } = 1;

    /// <summary>The time of day it runs at, as <c>HH:mm</c> in <see cref="TimeZone"/>.</summary>
    public string Time { get; set; } = ScheduleRules.DefaultTime;

    /// <summary>The IANA time zone the time is in, for example <c>Europe/Istanbul</c>.</summary>
    public string TimeZone { get; set; } = ScheduleRules.DefaultTimeZone;

    /// <summary>The schedule as a cron expression, which the background job scheduler runs it by.</summary>
    public string ToCron()
    {
        var hour = int.Parse(Time.AsSpan(0, 2), CultureInfo.InvariantCulture);
        var minute = int.Parse(Time.AsSpan(3, 2), CultureInfo.InvariantCulture);
        var head = $"{minute} {hour}";
        return Frequency switch
        {
            ScheduleRules.Weekly => $"{head} * * {string.Join(',', Days.Select(day => (int)ScheduleRules.DayOfWeek(day)))}",
            ScheduleRules.Monthly => $"{head} {(DayOfMonth == ScheduleRules.LastDayOfMonth ? "L" : DayOfMonth.ToString(CultureInfo.InvariantCulture))} * *",
            _ => $"{head} * * *",
        };
    }

    public TimeZoneInfo Zone() => TimeZoneInfo.FindSystemTimeZoneById(TimeZone);

    /// <summary>
    /// The first run after <paramref name="after"/>. A time the clocks skip when summer time starts runs when they
    /// have moved on; a time that happens twice when it ends runs the first time only.
    /// </summary>
    public DateTimeOffset? NextRunAfter(DateTimeOffset after) =>
        CronExpression.Parse(ToCron()).GetNextOccurrence(after, Zone());

    public ScanSchedule Copy() => new()
    {
        Frequency = Frequency,
        Days = [.. Days],
        DayOfMonth = DayOfMonth,
        Time = Time,
        TimeZone = TimeZone,
    };
}

/// <summary>Allowed values of a scan schedule.</summary>
public static class ScheduleRules
{
    public const string Daily = "daily";
    public const string Weekly = "weekly";
    public const string Monthly = "monthly";

    public const string DefaultTime = "03:00";
    public const string DefaultTimeZone = "UTC";

    /// <summary>The value of <see cref="ScanSchedule.DayOfMonth"/> for the last day of the month.</summary>
    public const int LastDayOfMonth = 0;

    /// <summary>
    /// Days after the 28th are not offered: a month without them would be left out. The last day of the month is
    /// offered instead.
    /// </summary>
    public const int MaxDayOfMonth = 28;

    public static readonly string[] Frequencies = [Daily, Weekly, Monthly];

    public static readonly string[] Days = ["monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday"];

    public static System.DayOfWeek DayOfWeek(string day) => day switch
    {
        "monday" => System.DayOfWeek.Monday,
        "tuesday" => System.DayOfWeek.Tuesday,
        "wednesday" => System.DayOfWeek.Wednesday,
        "thursday" => System.DayOfWeek.Thursday,
        "friday" => System.DayOfWeek.Friday,
        "saturday" => System.DayOfWeek.Saturday,
        "sunday" => System.DayOfWeek.Sunday,
        _ => throw new ArgumentOutOfRangeException(nameof(day), day, "Not a day of the week."),
    };

    /// <summary>Whether the text is a time of day as <c>HH:mm</c>, from 00:00 to 23:59.</summary>
    public static bool IsTime(string time) =>
        time.Length == 5
        && time[2] == ':'
        && int.TryParse(time.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var hour)
        && int.TryParse(time.AsSpan(3, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var minute)
        && hour < 24
        && minute < 60;

    /// <summary>Whether the time zone is known to this system by its IANA name.</summary>
    public static bool IsTimeZone(string id) =>
        id.Length is > 0 and <= 64
        && !id.Contains(' ')
        && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone)
        && (zone.HasIanaId || id == "UTC");
}
