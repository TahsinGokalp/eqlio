# Webhooks

A project can send its scan and issue events to other systems: Eqlio posts each event as JSON to an address, signed with a secret the receiver knows. Webhooks are set up on the project page under **Alerts**, or through the API ([below](#api)). E-mail alerts are described in [Alerts by e-mail](alerts.md); messages to Slack, Microsoft Teams and Discord channels, which use the same events and delivery record, in [Chat notifications](chat-notifications.md).

## Events

| Event | Sent when |
|---|---|
| `scan.completed` | A scan completed: at least one page was checked |
| `scan.failed` | A scan failed (no page could be checked) or was interrupted because its worker stopped too often |
| `issues.new` | A completed scan found issues that the scan it is compared with did not find: new ones, and ones that are back after they were fixed |
| `issues.fixed` | A completed scan no longer found issues that the scan it is compared with found |
| `ping` | Someone pressed **Send a test event**; it cannot be subscribed to |

A cancelled scan sends nothing. Which issues count as new or fixed is decided by the [scan comparison](scan-comparison.md): a completed scan is compared with the project's completed scan before it, on the pages both checked. The first scan of a project has nothing to compare with, so it sends `scan.completed` only.

`issues.new` and `issues.fixed` list the issues the [score](score.md) counts: failures of WCAG rules (not best practices, not results the engine could not decide on) on checked pages. A new issue that was already ignored or marked a false positive is not listed.

Each event is sent once per scan. A webhook receives only the events it is subscribed to; a webhook that is turned off receives none.

## Requests

Each event is one `POST` with a JSON body (`Content-Type: application/json; charset=utf-8`) and these headers:

| Header | Value |
|---|---|
| `Eqlio-Event` | The event, for example `issues.new` |
| `Eqlio-Delivery` | The delivery's id; the same on every attempt, and the body's `id`. A receiver can use it to ignore a repeat |
| `Eqlio-Signature` | `t=<Unix time in seconds>,v1=<signature>` ([below](#checking-the-signature)) |
| `User-Agent` | `Eqlio-Webhook/1` |

Any `2xx` answer counts as received; the answer's body is not read. Redirects are not followed and count as a failure. The receiver has 15 seconds to answer.

## Checking the signature

The signature is the HMAC-SHA256 of the timestamp, a full stop and the body exactly as received, with the webhook's secret as the key, written in lower-case hexadecimal:

```
v1 = hex(HMAC-SHA256(key = secret, message = t + "." + body))
```

To check a request:

1. Read `t` and `v1` from `Eqlio-Signature`. Ignore other names in the header; a later version may add them.
2. Refuse the request if `t` is more than 5 minutes away from your clock, so a recorded request cannot be replayed later.
3. Compute the signature over the raw body, before parsing or re-encoding it, and compare it with `v1` in constant time.

### Example

With the secret `example-secret-0123456789`, this request:

```
Eqlio-Event: ping
Eqlio-Delivery: 0193a8f2-7c41-7d2e-9b1a-4f0e6c2d8a17
Eqlio-Signature: t=1796378400,v1=bd78642c136ea01fbc2605ad5ab0412263b438591a780f51b445ee2e10ae9639
```

<!-- signature-example-body -->
```json
{"id":"0193a8f2-7c41-7d2e-9b1a-4f0e6c2d8a17","schemaVersion":1,"type":"ping","createdAt":"2026-12-04T10:00:00+00:00","project":{"id":"0193a8f0-1b2c-7a3d-8e4f-5a6b7c8d9e0f","name":"Example site","baseUrl":"https://example.com/"}}
```

is signed over `1796378400.{"id":"0193a8f2-…` and its signature is `bd78642c136ea01fbc2605ad5ab0412263b438591a780f51b445ee2e10ae9639`. The tests of Eqlio check that it signs this body to this value.

Node.js:

```js
import { createHmac, timingSafeEqual } from 'node:crypto'

// rawBody: the request body as a string, exactly as received.
export function verify(secret, header, rawBody, now = Date.now() / 1000) {
  const parts = Object.fromEntries(header.split(',').map((part) => part.trim().split('=', 2)))
  const t = Number(parts.t)
  if (!Number.isInteger(t) || Math.abs(now - t) > 300 || !parts.v1) return false
  const expected = createHmac('sha256', secret).update(`${t}.${rawBody}`).digest('hex')
  return expected.length === parts.v1.length && timingSafeEqual(Buffer.from(expected), Buffer.from(parts.v1))
}
```

Python:

```python
import hashlib, hmac, time

def verify(secret: str, header: str, raw_body: bytes, now: float | None = None) -> bool:
    parts = dict(part.strip().split("=", 1) for part in header.split(",") if "=" in part)
    try:
        t = int(parts["t"])
    except (KeyError, ValueError):
        return False
    if abs((now or time.time()) - t) > 300 or "v1" not in parts:
        return False
    expected = hmac.new(secret.encode(), f"{t}.".encode() + raw_body, hashlib.sha256).hexdigest()
    return hmac.compare_digest(expected, parts["v1"])
```

## Retries and the delivery record

A delivery that fails (no answer, a `5xx`, `408` or `429` status, or a time-out) is tried again after 1 minute, 5 minutes, 30 minutes, 2 hours and 6 hours: six attempts in all, the same body and delivery id each time, a new timestamp and signature. Other `4xx` answers, redirects and refused addresses are not tried again.

Every delivery is recorded with its event, the scan, its state (`pending`, `succeeded` or `failed`), the number of attempts, the last answer's status and why the last attempt failed. The project page shows the latest deliveries of each webhook; `GET /api/projects/{id}/webhooks/{webhookId}/deliveries` gives the 50 most recent. Deliveries are removed with their webhook.

Deliveries are sent by the API's background job server (see [Alerts by e-mail](alerts.md#how-alerts-are-sent)); a delivery that is waiting when the API stops is sent when it starts again.

## Addresses on the internal network

A webhook's address goes through the same check as a scanned site: an address that is not on the public internet (loopback, private networks, link-local addresses including cloud metadata, and their IPv6 counterparts) is refused, unless it is allowed in `Scanner:AllowedPrivateTargets` (`EQLIO_ALLOWED_PRIVATE_TARGETS` in the Compose stack, which gives it to the API and the worker; see [Settings](install.md#settings) and [Scan targets and internal networks](development.md#scan-targets-and-internal-networks)).

The address is checked when the webhook is saved and again at every attempt, and the request goes to exactly the addresses that were checked, so a name cannot resolve to a public address for the check and to an internal one for the request. Through an organisation's proxy (`HTTPS_PROXY` and so on), the host is checked first and the proxy then connects; the proxy itself should refuse internal destinations it can reach (see [install.md](install.md#outgoing-proxy)).

## Secrets

The secret is entered when the webhook is added: 16 to 256 characters, without spaces at either end. The interface offers a random one to copy. It is stored encrypted with the installation's secrets key ring, like AI provider keys ([install.md](install.md#encrypting-the-key-rings)), and the API never sends it back: to change it, enter a new one. If the key ring is lost, the webhook is shown as needing a new secret and its deliveries fail until one is entered.

## Event bodies

Schema version 1. Every body is a JSON object with these fields:

| Field | Type | Description |
|---|---|---|
| `id` | string | The delivery's id (also `Eqlio-Delivery`) |
| `schemaVersion` | number | `1` |
| `type` | string | The event (also `Eqlio-Event`) |
| `createdAt` | string | When the event was made, ISO 8601 |
| `project` | object | `id`, `name`, `baseUrl` |
| `scan` | object | Not in `ping`; see below |
| `changes` | object | In `scan.completed` when the scan was compared: `new`, `reopened` and `fixed` counts |
| `issues` | array | In `issues.new` and `issues.fixed`: at most 100 issues, most severe first; see below |
| `issueCount` | number | In `issues.new` and `issues.fixed`: all the issues, also those not listed |
| `truncated` | boolean | In `issues.new` and `issues.fixed`: whether some were left out of `issues` |

`scan`:

| Field | Type | Description |
|---|---|---|
| `id` | string | |
| `url` | string | The address the scan started at |
| `mode` | string | `page`, `site`, or `flow` for a journey of [user flows](user-flows.md) |
| `trigger` | string | `manual` or `scheduled` |
| `status` | string | `completed`, `failed` or `interrupted` |
| `createdAt`, `finishedAt` | string | ISO 8601 |
| `checkedPages` | number | Pages checked |
| `score` | object | `value` (0 to 100) and `version` of the [score](score.md); not in `scan.failed` |
| `comparedScanId` | string | The scan it was compared with, if any |
| `comparedScore` | object | That scan's score, if any; scores of different versions do not compare |
| `problem` | object | In `scan.failed`: `code` and an English `message` |
| `link` | string | The scan in the interface; only when the installation's `PublicUrl` is set |

An issue in `issues`:

| Field | Type | Description |
|---|---|---|
| `id` | number | The issue's id in the project |
| `ruleId` | string | The rule, for example `image-alt` |
| `impact` | string | `critical`, `serious`, `moderate` or `minor`: the most severe of its occurrences |
| `help` | string | The rule's short name in English |
| `change` | string | `new` or `reopened` in `issues.new`; `fixed` in `issues.fixed` |
| `pages` | number | The pages it was found on, in the scan that found it |
| `link` | string | The issue in the interface; only when `PublicUrl` is set |

Fields without a value are left out rather than sent as `null`.

Example `issues.new`:

```json
{
  "id": "0193a8f2-9d10-7b44-a1c2-3e4f5a6b7c8d",
  "schemaVersion": 1,
  "type": "issues.new",
  "createdAt": "2026-12-04T10:12:31.204+00:00",
  "project": { "id": "0193a8f0-1b2c-7a3d-8e4f-5a6b7c8d9e0f", "name": "Example site", "baseUrl": "https://example.com/" },
  "scan": {
    "id": "0193a8f1-55aa-7c3e-b0d1-2f3e4d5c6b7a",
    "url": "https://example.com/",
    "mode": "site",
    "trigger": "scheduled",
    "status": "completed",
    "createdAt": "2026-12-04T10:00:00+00:00",
    "finishedAt": "2026-12-04T10:12:30.871+00:00",
    "checkedPages": 42,
    "score": { "value": 81, "version": 1 },
    "comparedScanId": "0193a3c4-0a1b-7c2d-9e3f-4a5b6c7d8e9f",
    "comparedScore": { "value": 86, "version": 1 },
    "link": "https://eqlio.example.org/scans/0193a8f1-55aa-7c3e-b0d1-2f3e4d5c6b7a"
  },
  "issues": [
    {
      "id": 1874,
      "ruleId": "image-alt",
      "impact": "critical",
      "help": "Images must have alternative text",
      "change": "new",
      "pages": 3,
      "link": "https://eqlio.example.org/issues/1874"
    }
  ],
  "issueCount": 1,
  "truncated": false
}
```

### Versions

`schemaVersion` changes when a field is removed, renamed or changes its meaning; such a change is listed in the [changelog](../CHANGELOG.md). New fields and new events may be added within a version, so a receiver should ignore what it does not know.

## API

| Method | Path | Description |
|---|---|---|
| `GET` | `/api/projects/{id}/webhooks` | The project's webhooks, each with its last delivery |
| `POST` | `/api/projects/{id}/webhooks` | Add one: `url`, `secret`, `events` (at least one) and `enabled` (default `true`); at most 10 per project |
| `PUT` | `/api/projects/{id}/webhooks/{webhookId}` | Replace its address, events and state; `secret` left out keeps the stored one |
| `DELETE` | `/api/projects/{id}/webhooks/{webhookId}` | Remove it with its deliveries |
| `POST` | `/api/projects/{id}/webhooks/{webhookId}/test` | Send a `ping` now, once (also when the webhook is turned off), and answer with the delivery |
| `GET` | `/api/projects/{id}/webhooks/{webhookId}/deliveries` | The 50 most recent deliveries, newest first |
