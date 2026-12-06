# Weekly digest

Each user can get one e-mail a week about the projects they follow: how the score changed, how many issues are new and how many were fixed, the three most important new issues, the scans that failed and the open issues assigned to them. The digest needs a mail server ([alerts.md](alerts.md#the-mail-server)); until one is set, the interface hides it and nothing is sent.

## Turning it on

Each user turns the digest on for themselves, in the account menu under **Notifications**, or with `PUT /api/account/notifications`:

```json
{
  "issues": true,
  "language": "de",
  "digest": true,
  "digestWhenQuiet": false,
  "digestProjects": []
}
```

| Field | Rule | Default |
|---|---|---|
| `digest` | Whether the user gets the digest | `false` |
| `digestWhenQuiet` | Whether the digest is sent even in a week in which nothing changed | `false` |
| `digestProjects` | The projects the digest covers, up to 200; empty for every project. Every role sees every project, so any project can be chosen; a deleted project drops out of the choice | empty |
| `language` | The language of the user's e-mails (English, Turkish, German, French or Spanish), shared with the e-mails about issues | `en` |

Leaving out a digest field keeps its value. `GET /api/account/notifications` answers these, whether a mail server is set (`mailConfigured`) and when the installation sends the digest (`schedule`).

## When it is sent

An administrator sets the day, the time and the time zone under **Settings → E-mail**, or with `PUT /api/settings/digest`:

```json
{ "day": "monday", "time": "08:00", "timeZone": "Europe/Berlin" }
```

The default is Monday at 08:00 UTC. A time that the clocks skip when summer time starts is sent when they have moved on.

The API checks every five minutes whether that time has come. The first check after it sends the digest once, for the seven days before that time, to every user who turned it on; the time is recorded, so several API instances or a restart do not send it twice. A digest more than a day late (no API was running) is not sent; the next one follows on time. Changing the time does not send the past week again.

Disabled users and invited users who have not set up their account get nothing.

## What it says

For the seven days before the due time:

| Part | What counts |
|---|---|
| Score | The last completed scan of the week (not a user flow) against the last completed scan before the week of the same kind and address. "No completed scan this week" when there was none; just the score when there is nothing before it or the score formula changed |
| New issues | Issues that a completed scan of the week found new or found again, and that are still open; each issue once |
| Fixed issues | Issues that a completed scan of the week no longer found and that are still fixed |
| Most important new issues | Up to three of the new issues of all the user's projects, most severe first, then on the most pages |
| Failed scans | Scans of the week that failed or were interrupted, with the reason; cancelled scans are left out |
| Assigned to you | Open issues of these projects assigned to the user, the first ten by name, with their number |

As in alerts, issues are those the [score](score.md) counts: failures of WCAG rules, not best practices, ignored issues or false positives. Which issues are new or fixed is decided by the [scan comparison](scan-comparison.md).

**Weeks without changes.** When no score changed, no issue was new or fixed and no scan failed in any of the user's projects, no digest is sent, unless the user asked for it anyway (`digestWhenQuiet`); that digest says that nothing changed. Assigned issues alone do not count as a change.

## The message

The digest has a plain-text part and an HTML part with the same content, in the user's language. The HTML part sets its language, uses headings, tables with captions and header cells, and links that say where they go; it has no images and does not rely on colour. Names that people entered (projects, issue titles) are shown as text, never as markup. A digest that reports a score repeats that the score is not a statement of conformance.

## Stopping it

Every digest ends with a link that turns it off without signing in, **Stop the weekly digest**, and carries the `List-Unsubscribe` and `List-Unsubscribe-Post` headers, so mail programs that offer one-click unsubscribing (RFC 8058) can do it directly.

- The link opens a page in Eqlio that asks for one press of a button, so a mail scanner opening the link does not turn the digest off. The page posts the token to `POST /api/digest/unsubscribe` with `{ "token": "…" }`; a mail program posts to the same address with the token in the query (`?token=…`).
- The token names one user. It is encrypted and signed with the installation's secrets key ring for this purpose only, so it cannot be made for, or changed to, another user; a token made for another purpose is refused. The token is in the part of the link after `#`, so it does not reach a server's access log. It does not expire, and it only ever turns the digest off.
- Answers: `204` when the digest is off (also when the user no longer exists), `400` for a token that is not valid. The address is rate-limited like sign-in.
- A user can turn the digest on again in the notification settings.

Links need the installation's public address (`EQLIO_PUBLIC_URL`, see [install.md](install.md#settings)). Without it, the digest has no link and no unsubscribe headers, and says to turn it off in the notification settings instead.

An e-mail that cannot be sent is logged by the API (without the password) and that user's digest is dropped for the week; the others are still sent.
