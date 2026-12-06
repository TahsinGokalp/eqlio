using System.Net;
using Eqlio.Core.Network;

namespace Eqlio.Core.Alerts;

/// <summary>
/// Which addresses a chat channel may post to. A channel's address must be on its service's own domains, over HTTPS,
/// or on a host allowed in <c>Scanner:AllowedPrivateTargets</c> (an internal relay or a test receiver); it then goes
/// through the same internal-network check as every webhook (<see cref="WebhookClient"/>).
/// </summary>
public static class ChatChannels
{
    /// <summary>The service's hosts: an exact name, or a domain starting with a dot that any subdomain of it matches.</summary>
    public static IReadOnlyList<string> Hosts(WebhookKind kind) => kind switch
    {
        WebhookKind.Slack => ["hooks.slack.com", "hooks.slack-gov.com"],
        WebhookKind.Discord => ["discord.com", "discordapp.com", "canary.discord.com", "ptb.discord.com"],

        // Workflows ("When a Teams webhook request is received") give addresses on Logic Apps or Power Platform;
        // older Office 365 connectors on webhook.office.com.
        WebhookKind.Teams => [".logic.azure.com", ".logic.azure.us", ".environment.api.powerplatform.com", ".webhook.office.com"],
        _ => [],
    };

    /// <summary>The path an address on the service's own hosts must start with, if any.</summary>
    private static string? PathPrefix(WebhookKind kind) => kind switch
    {
        WebhookKind.Slack => "/services/",
        WebhookKind.Discord => "/api/webhooks/",
        _ => null,
    };

    public static bool IsServiceHost(WebhookKind kind, string host)
    {
        host = host.TrimEnd('.');
        foreach (var allowed in Hosts(kind))
        {
            if (allowed.StartsWith('.')
                    ? host.EndsWith(allowed, StringComparison.OrdinalIgnoreCase) && host.Length > allowed.Length
                    : host.Equals(allowed, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks a chat channel's address against its service's domains, without resolving it.</summary>
    /// <returns>Null when it may be used, otherwise why not, in English.</returns>
    public static string? CheckAddress(WebhookKind kind, string url, ScanTargetPolicy policy)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return "Enter a full https address.";
        }

        var host = uri.IdnHost;
        if (IsServiceHost(kind, host))
        {
            if (uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort)
            {
                return $"Use the https address that {Name(kind)} gives, without a port.";
            }

            if (PathPrefix(kind) is { } prefix && !uri.AbsolutePath.StartsWith(prefix, StringComparison.Ordinal))
            {
                return $"This is not a {Name(kind)} webhook address; it starts with https://{host}{prefix}.";
            }

            return null;
        }

        // An internal relay or test receiver that the installation allows explicitly.
        if (!policy.AllowInternal && policy.IsAllowed(host, IPAddress.TryParse(host, out var literal) ? literal : null))
        {
            return null;
        }

        return $"{host} is not an address of {Name(kind)}. Use the address the service gives ({string.Join(", ", Hosts(kind).Select(h => h.StartsWith('.') ? "*" + h : h))}), or list an internal host in {ScanTargetPolicy.ConfigurationKey}.";
    }

    public static string Name(WebhookKind kind) => kind switch
    {
        WebhookKind.Slack => "Slack",
        WebhookKind.Teams => "Microsoft Teams",
        WebhookKind.Discord => "Discord",
        _ => "webhook",
    };

    /// <summary>What a chat channel's address is shown as: its scheme and host only, as the rest is its secret.</summary>
    public static string Shown(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) ? $"{uri.Scheme}://{uri.Authority}/…" : "…";
}
