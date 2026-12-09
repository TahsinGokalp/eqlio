using Eqlio.Core.Network;
using Eqlio.Core.Trackers;
using Microsoft.Extensions.Configuration;

namespace Eqlio.Tests.Trackers;

internal static class TrackerSamples
{
    /// <summary>A tracker client that may reach the fake trackers on the loopback interface.</summary>
    public static TrackerHttp Http(bool allowLoopback = true)
    {
        var settings = new Dictionary<string, string?>();
        if (allowLoopback)
        {
            settings[ScanTargetPolicy.ConfigurationKey] = "127.0.0.1";
        }

        return new TrackerHttp(ScanTargetPolicy.FromConfiguration(new ConfigurationBuilder().AddInMemoryCollection(settings).Build()));
    }

    public static TicketContent Content(bool screenshot = false) => new(
        "Images must have alternative text (image-alt) on /about",
        "Images must have alternative text",
        "image-alt",
        "Ensures <img> elements have alternate text or a role of none or presentation",
        "https://dequeuniversity.com/rules/axe/4.10/image-alt",
        "critical",
        false,
        [new TicketCriterion("1.1.1", "Non-text Content", "A")],
        ["https://example.com/about"],
        1,
        "#logo > img",
        "<img src=\"logo.png\">",
        "https://eqlio.example.org/issues/7",
        screenshot);

    public static TrackerTicket Ticket(IReadOnlyList<string> labels, string? assignee, TrackerAttachment? screenshot = null) =>
        new(Content(screenshot is not null), labels, assignee, screenshot);

    public static TrackerAttachment Screenshot() => new("issue-7.webp", "image/webp", [0x52, 0x49, 0x46, 0x46, 1, 2, 3, 4]);
}
