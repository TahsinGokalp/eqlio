# Chat notifications

A project can post its scan and issue events to a Slack, Microsoft Teams or Discord channel as a readable message in the project's language. Chat channels are set up on the project page under **Alerts → Webhooks and chat channels**, next to [webhooks](webhooks.md), and use the same events, retries and delivery record. E-mail alerts are described in [Alerts by e-mail](alerts.md).

## Adding a channel

Choose **Add webhook**, then the type (**Slack**, **Microsoft Teams** or **Discord**), paste the channel's address and choose its events. A project can have up to 10 webhooks and chat channels together, and more than one channel of each service.

| Service | Where the address comes from | The address starts with |
|---|---|---|
| Slack | An app with **Incoming Webhooks** turned on, added to the channel | `https://hooks.slack.com/services/` |
| Microsoft Teams | A workflow in the channel that starts with **When a Teams webhook request is received** and posts the card it receives | `https://….logic.azure.com/` or `https://….environment.api.powerplatform.com/` |
| Discord | **Edit channel → Integrations → Webhooks** | `https://discord.com/api/webhooks/` |

**Send a test message** posts a short message to the channel right away and records it with the channel's deliveries.

## The address is a secret

Anyone who knows a channel's address can post to it, so Eqlio treats it as a secret, like a webhook's signing secret:

- it is stored encrypted with the installation's secrets key ring ([install.md](install.md#encrypting-the-key-rings));
- the API and the interface show only its scheme and host (`https://hooks.slack.com/…`), never the rest;
- the security log records only the host, and the API does not write the address to its logs;
- to change it, paste a new one; leaving the field empty keeps the stored one.

If the key ring is lost, the channel is shown as needing its address again and its messages fail until one is entered.

## Allowed addresses

An address must be on the service's own domains, over HTTPS on the standard port:

| Service | Hosts |
|---|---|
| Slack | `hooks.slack.com`, `hooks.slack-gov.com`, with a path starting `/services/` |
| Microsoft Teams | subdomains of `logic.azure.com`, `logic.azure.us`, `environment.api.powerplatform.com` and `webhook.office.com` |
| Discord | `discord.com`, `discordapp.com`, `canary.discord.com`, `ptb.discord.com`, with a path starting `/api/webhooks/` |

Other addresses are refused, unless their host is listed in `Scanner:AllowedPrivateTargets` (`EQLIO_ALLOWED_PRIVATE_TARGETS`; see [Settings](install.md#settings)): an internal relay or a test receiver. Every address then goes through the same internal-network check as [webhooks](webhooks.md#addresses-on-the-internal-network), when it is saved and at every attempt. The type of a channel cannot be changed; add a new one instead.

## Messages

Each event a channel is subscribed to (`scan.completed`, `scan.failed`, `issues.new`, `issues.fixed`; see [Events](webhooks.md#events)) is one message, in the project's language (English, Turkish, German, French or Spanish). It has:

- a title: the project and what happened, for example "Example site: new issues (3)";
- the project, and for a completed scan the number of new and fixed issues, the new issues by severity, the score (with the one before it, when they can be compared) and the pages checked; the first scan of a project says there is no earlier scan to compare with;
- for a failed scan, why it failed;
- for `issues.new` and `issues.fixed`, the five most severe issues by the rule's name in the project's language, with their severity and pages, and how many more there are;
- a link to the scan, when the installation's public address is set (`EQLIO_PUBLIC_URL`).

Each service gets its own format:

| Service | Format |
|---|---|
| Slack | A message with Block Kit blocks (a header, fields, the list and the link) and a plain `text` for notifications. `<`, `>` and `&` in names are escaped, so a project name cannot add a link or mention a channel |
| Microsoft Teams | A message with one Adaptive Card (version 1.4) that sets its language: a heading, a fact set, the list and a button that opens the scan |
| Discord | A message with one embed (title, description, fields, link to the scan). No mentions are allowed (`allowed_mentions`), so a name such as `@everyone` does not notify anyone, and Markdown characters in names are escaped |

Messages are not signed and carry no Eqlio headers: the services check only the address.

## Retries and the delivery record

Messages go out the same way as [webhook deliveries](webhooks.md#retries-and-the-delivery-record): a failed attempt (no answer, a `5xx`, `408` or `429` status, or a time-out) is tried again after 1 minute, 5 minutes, 30 minutes, 2 hours and 6 hours, and every delivery is recorded and listed under **Deliveries**. Slack answers `200`, Teams workflows usually `202` and Discord `204`; any `2xx` counts as received.

## API

Chat channels use the [webhook API](webhooks.md#api) with a `kind`:

```json
POST /api/projects/{id}/webhooks
{
  "kind": "slack",
  "url": "https://hooks.slack.com/services/T000/B000/XXXX",
  "events": ["scan.failed", "issues.new"],
  "enabled": true
}
```

| Field | Rule |
|---|---|
| `kind` | `webhook` (the default), `slack`, `teams` or `discord`; it cannot be changed with `PUT` |
| `url` | The address the service gives (see [Allowed addresses](#allowed-addresses)); on `PUT`, left out keeps the stored one |
| `secret` | Not accepted for a chat channel |

The answer has `kind`, and `url` holds only the scheme and host followed by `…`. `secretUnreadable` is true when the stored address can no longer be decrypted.
