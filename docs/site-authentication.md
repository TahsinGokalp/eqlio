# Sites that need signing in

Portals, customer and student areas and staging sites often show their pages only after signing in. A project can hold sign-in details that its scans send to the site:

- **HTTP basic authentication**: a user name and password, for sites that ask for them in the browser's own sign-in window before any page.
- **Request headers**, such as `Authorization: Bearer …` or `X-Api-Key: …`, sent with every request to the site.
- **Cookies**, such as a session cookie copied from a signed-in browser.

They can be combined. To sign in by filling in the site's form, add a sign-in flow ([User flows](user-flows.md)); it runs at the start of each scan, with these details sent as usual.

The details are set on the project page under **Signing in to the site**, or with the API below.

## Only the project's site gets them

The details are sent to one origin, the scheme, host and port of the project's home address when they were saved (`https://portal.example.com`), and to nothing else:

- **Basic authentication** is the browser's own, limited to that origin. As in any browser, it is sent when the site asks for it (`401` with `WWW-Authenticate`).
- **Cookies** are host-only cookies of the origin's host: not sent to subdomains, marked secure on `https`, and hidden from the page's scripts. As in any browser, a cookie goes to every port of its host.
- **Headers** are added by the scanner to each request the browser sends to the origin, as it is sent. A redirect is a new request: a hop to another site goes without them, a hop back to the origin gets them again. Service workers are switched off for scans with sign-in details, as their requests would go without the headers.

Images, scripts, frames and data a page loads from other sites, and redirects to them, get none of the details. `robots.txt` and sitemaps are read with them, and the scanner follows their redirects one by one so the same rule applies.

The origin is fixed when the details are saved. If the project's home address later moves to another site, the details are not sent there; the project page says so, and each value has to be entered again. A scan whose start page is on another origin than the details (for example `http://` while the details are for `https://`) runs without them; set the home address to the address the site ends on.

## Storage

The values are encrypted before they are stored, with a key ring of their own: `Secrets:SiteKeysPath`, the `site-keys` volume ([install.md](install.md#limits-and-hardening)). It is kept apart from the database, like the key ring of the installation's other secrets, and apart from that one too. The API never sends them back: it answers which kinds are set and the names of the headers and cookies. The interface takes the values in password fields and leaves them empty afterwards; a field left empty keeps the stored value.

The worker has to send the details, so the `site-keys` volume is mounted into the API and the worker. The worker opens pages from the internet, so it does not get the `keys` volume: the AI provider keys, the mail password and the webhook secrets stay out of its reach. With [encrypted key rings](install.md#encrypting-the-key-rings) the worker needs the certificate too (`compose.key-certificate.yml` gives it to both). If the `site-keys` key ring is lost, the details cannot be read: scans of the project fail with `credentialsUnreadable`, and the project page asks for the details again. Backups include it.

The values are not written to logs, scan results, reports, exports or requests to AI providers. They are not part of the scan's copy of the project settings either: a scan reads the details when it starts. A page itself may of course show something about the signed-in user, such as a name, and that is scanned like any page content.

## When the session ends

A site may sign the scan out half-way: a session cookie expires, or the scan opens a sign-out link. A page then looks signed out when:

- it answers with `401` or `403`; or
- it ends on the sign-in page: an address that matches the project's **sign-in page** pattern (optional, such as `/login*`), or, without a pattern, a redirect to another page of the site that asks for a password.

Such a page alone does not stop the scan, since a page may be closed to the user (`403` for an admin area) or simply link to the sign-in page. The scanner loads the start page again:

- If the start page is still signed in, only that page is marked: a `403` page fails with its status, and a sign-in page is skipped (`signInPage`) and never scanned as a result.
- If the start page looks signed out too, the session ended. The scan stops as **interrupted** with the reason (`sessionLostStatus` or `sessionLostRedirect`, naming the page and the status or the sign-in page). Pages checked until then keep their results.

If the start page itself looks signed out, the site did not accept the details. The scan fails at once with `signInRejected` (a `401` or `403`) or `signInRedirected` (the sign-in page) and checks no other page.

**Sign-out links.** A scan that follows a sign-out link ends its own session. While sign-in details are set, the project page suggests exclude patterns for the usual sign-out addresses that the project does not have yet (`/*logout*`, `/*log-out*`, `/*signout*`, `/*sign-out*`, `/*logoff*`, `/*cikis*`, `/*abmelden*`) and adds them to **Never scan these paths** with one button. Patterns are case-sensitive; add the site's own sign-out address if it differs.

## API

| Method | Path | Purpose |
|---|---|---|
| `GET` | `/api/projects/{id}/authentication` | Which details are set, never their values |
| `PUT` | `/api/projects/{id}/authentication` | Replace the details |
| `DELETE` | `/api/projects/{id}/authentication` | Remove them; the site is scanned signed out (`204`) |

```json
{
  "basic": { "userName": "scanner", "password": "…" },
  "headers": [{ "name": "Authorization", "value": "Bearer …" }],
  "cookies": [{ "name": "session", "value": "…" }],
  "signInPattern": "/login*"
}
```

| Field | Rule |
|---|---|
| `basic` | Left out or `null` for none. Both fields left out (`{}`) keep the stored user name and password. The user name has 1 to 200 characters and no colon; the password up to 500 |
| `headers` | Up to 20. A name is an HTTP token, each name once (ignoring case). Headers the browser sets itself or that would change how the request is sent are refused: `Host`, `Cookie` (use `cookies`), `User-Agent`, `Origin`, `Referer`, `Content-Type`, `Connection`, `Sec-*`, `Proxy-*` and the like. A value has up to 4,000 characters on one line. A value left out (`null`) keeps the stored value of that name |
| `cookies` | Up to 20. A name is an HTTP token, each name once. A value has up to 4,000 characters without spaces, quotes, commas, semicolons or backslashes. A value left out keeps the stored one |
| `signInPattern` | Optional. A path pattern as for the include and exclude patterns, such as `/login*` |

At least one of `basic`, `headers` and `cookies` is needed. Stored values are only kept while the project is on the origin they were saved for; afterwards a kept value is refused with `400` and has to be entered again. Invalid values are refused with `400` and the errors per field (`basic.userName`, `headers[0].value`, `signInPattern`, …).

The answer to all three:

```json
{
  "configured": true,
  "origin": "https://portal.example.com",
  "originMatches": true,
  "hasBasic": true,
  "headerNames": ["Authorization"],
  "cookieNames": ["session"],
  "signInPattern": "/login*",
  "unreadable": false,
  "updatedAt": "2026-12-04T10:00:00Z",
  "suggestedExcludePatterns": ["/*logout*", "/*sign-out*"]
}
```

`originMatches` is `false` once the home address moved to another site, `unreadable` is `true` when the key ring that encrypted the values is gone, and `suggestedExcludePatterns` lists the suggested sign-out patterns the project's exclude patterns do not have yet. A read-only API token can read this but not change it.

## Problem codes

| Code | Where | Meaning |
|---|---|---|
| `signInRejected` | Scan, start page | The start page answered with `401` or `403` (`url`, `status`) |
| `signInRedirected` | Scan, start page | The start page ended on the sign-in page (`url`, `signInUrl`) |
| `sessionLostStatus` | Scan | A page and then the start page answered with `401` or `403`; the scan was interrupted (`url`, `status`) |
| `sessionLostRedirect` | Scan | A page and then the start page ended on the sign-in page; the scan was interrupted (`url`, `signInUrl`) |
| `credentialsUnreadable` | Scan | The stored details cannot be read with the worker's key ring |
| `signInPage` | Page | The address leads to the sign-in page while the session is fine; skipped with the reason `signInPage` (`url`) |

The interface, reports and alert e-mails show each in English, Turkish and German.
