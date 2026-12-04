# User flows

Some pages are only reached by doing something: signing in with the site's form, going through the steps of an application form, opening a dialog, or sending a form that shows an error. A user flow is a list of steps that does this in the scan's browser, so those page states can be scanned too.

A flow is a **declarative list of steps** in JSON. Each step is one of six fixed actions; no script written by a user is ever run in the browser or on the server.

There are two kinds:

- **Sign-in flow** (`signIn`): signs in by the site's form. It runs **once at the start of every scan** of the project, on a page of its own; the session it leaves (cookies and the site's local storage) is given to every browser context of the scan, at every screen size, so all pages are scanned signed in. A project has at most one. It has no `scan` steps.
- **Journey** (`journey`): steps a visitor takes, with `scan` steps that check the page as it is at that moment. It runs when someone starts it, as a scan of its own (mode `flow`); if the project has a sign-in flow, that runs first on the same page.

Flows are set on the project page under **User flows**, or with the API below. They can be combined with the [sign-in details](site-authentication.md) (basic authentication, headers, cookies): those are sent as usual while the flow runs.

## Steps

```json
{
  "name": "Apply for a card",
  "kind": "journey",
  "steps": [
    { "action": "goto", "url": "/apply" },
    { "action": "fill", "target": { "label": "Name" }, "text": "Ada" },
    { "action": "scan", "state": "Step 1" },
    { "action": "click", "target": { "role": "button", "name": "Next" } },
    { "action": "select", "target": { "label": "Plan" }, "option": "Pro" },
    { "action": "scan", "state": "Step 2 — plan" },
    { "action": "click", "target": { "role": "button", "name": "Send" } },
    { "action": "wait", "target": { "role": "alert" } },
    { "action": "scan", "state": "Step 3 — error shown" }
  ],
  "secrets": []
}
```

| Action | Fields | What it does |
|---|---|---|
| `goto` | `url` | Opens an address: a full `http` or `https` address, or a path on the project's site starting with `/`. Waits for the page to load; an HTTP status of 400 or more fails the step. The first step of every flow is a `goto`. |
| `click` | `target` | Clicks the element, then waits for a page it opens to load. |
| `fill` | `target`, and `text` or `secret` | Types into a field, replacing what it held. `text` is stored and shown as it is; `secret` names one of the flow's secrets. |
| `select` | `target`, `option` | Chooses an option of a list box, by its label, or else by its value. |
| `wait` | `target` or `milliseconds` | Waits until the element is visible (up to 30 seconds), or for 1 to 30,000 milliseconds. |
| `scan` | `state` | Checks the page as it is now, as a page state of its own (journeys only). |

**Finding the element.** A `target` names exactly one way to find it:

| Field | Example | Finds |
|---|---|---|
| `role`, with an optional `name` | `{ "role": "button", "name": "Sign in" }` | An element with that ARIA role and accessible name, as assistive technologies see it. Part of the name is enough and case does not matter. Hidden elements are left out. |
| `label` | `{ "label": "Email" }` | A form field by the text of its label. |
| `css` | `{ "css": "#plan" }` | An element by a CSS selector. |

The role and the label are preferred: they find the element the way a person using a screen reader would, and they keep working when the markup changes. A step that finds no element within 15 seconds (30 for `wait`) fails, and so does a step that finds more than one: describe the element more closely.

**Limits.** At most 20 flows per project and 50 steps per flow; names of flows and page states up to 100 characters; texts up to 1,000; targets and options up to 300; up to 10 secrets per flow. Page state names are unique within a flow, ignoring case.

## Page states

Each `scan` step stores the page as a page of the scan, with the state's name. Its address is the page's address with `#state=` and the name (`https://example.com/apply#state=Step%201`), so:

- several states on one address (a form whose steps stay on the same address) stay apart;
- the same state is compared across runs of the journey: each completed run of a journey is compared with the run before it, state by state, and an issue found in a state is fixed when a later run checked that state and did not find it;
- states never mix with pages a site scan opens by address.

A state is checked in the first screen size of the project's settings, with the same rules, screenshots and issue grouping as any page. Its links are not followed and its page inventory (for the guided tests) is not read. A journey's scan does not change the project's score or trend, and audits do not take their sample from it.

## When a step fails

The flow stops at the step. The scan is **failed** with `flowStepFailed`, naming the flow, the step (counted from 1) and its action, and each step has its own result:

| Status | Meaning |
|---|---|
| `passed` | Done |
| `failed` | The step could not be done; its `problem` says why, and a screenshot of the page at that moment is kept |
| `notRun` | A step after the one that failed |

Page states checked before the failure keep their results. A sign-in flow that fails stops the site scan before any page is checked. If every step of a sign-in flow goes through but the site did not take the session, the scan fails on its start page as with the other sign-in details (`signInRejected` or `signInRedirected`).

Step problems, besides those of loading a page (`timeout`, `httpStatus`, `privateAddress`, …):

| Code | Meaning |
|---|---|
| `flowElementNotFound` | No element was found for the target in time (`target`, `seconds`) |
| `flowElementAmbiguous` | More than one element was found for the target (`target`, `count`) |
| `flowOptionNotFound` | The list has no such option (`option`) |
| `flowSecretMissing` | The secret has no value (`name`) |
| `flowSecretOrigin` | The secret would be typed into a page of another site (`url`, `origin`) |
| `flowActionFailed` | The browser could not do the step (`detail`) |

Scan problems: `flowStepFailed` (`flow`, `step`, `action`), `flowNotFound` (the flow was deleted before the scan ran), `flowSecretsUnreadable` (the key ring that encrypted the secrets is gone; enter them again). The interface, reports and alert e-mails show each in English, Turkish and German.

## Trying a flow

**Try the flow** on the flow's page, or `POST /api/projects/{id}/flows/{flowId}/run`, runs the saved flow as a scan of its own and shows each step's result, the reason of a failed step and its screenshot. Trying a sign-in flow runs its steps and then opens the project's home address on the same page to see whether the site took the session (a step with the action `verify`).

## Secrets

Passwords and other private values are kept as the flow's **secrets** and typed by a `fill` step that names them:

- They are encrypted with the `site-keys` key ring, as the [sign-in details](site-authentication.md#storage) are, and never sent back: the API answers only their names. A value left out when the flow is saved keeps the stored one.
- They are typed only into pages of the origin of the project's home address when they were saved. A step that would type one into a page of another site fails with `flowSecretOrigin`, wherever the steps before have led. If the home address later moves to another site, the flow page says so and each value has to be entered again.
- They are not written to step results (a step is described by its action and element, never by what it types), logs, scan pages, issues, reports, exports or requests to AI providers: any text read from a page that contains one, such as an element's HTML or an address, has it replaced by `••••` before it is stored.
- Screenshots of a flow's pages, of failed steps and of issues alike, cover password fields and fields holding a secret with an opaque box.

Texts typed with `text` are not secret: they are stored with the steps and shown in the interface.

## Safety

- **Steps act on the real site.** A step that sends a form, places an order or changes an account does so every time the flow runs, and a sign-in flow runs with every scan. The interface says so on the flow's page. Use a test account, and a staging site where you can.
- **The internal-network check applies to every step.** A `goto` is checked before the page is opened; after every step, any connection the scanner's proxy refused during it (a click that leads to an internal address, a form sent there) fails the step, and the page's address is checked again. Flows reach exactly what a scan may reach (`Scanner:AllowedPrivateTargets`).
- Each step has a time limit, and a flow has at most 50 steps; cancelling the scan stops it at once.
- A resumed flow scan (after a worker restart) starts again from the first step.
- The session a sign-in flow leaves is kept in the worker's memory for that scan only; it is never stored.
- `robots.txt` and sitemaps are read without the session of a sign-in flow (they get the other sign-in details as before).

## API

| Method | Path | Purpose |
|---|---|---|
| `GET` | `/api/projects/{id}/flows` | The project's flows, the sign-in flow first, each with its latest run |
| `POST` | `/api/projects/{id}/flows` | Add a flow (`201`) |
| `GET` | `/api/projects/{id}/flows/{flowId}` | One flow with its latest run |
| `PUT` | `/api/projects/{id}/flows/{flowId}` | Replace the name, kind, steps and secrets |
| `DELETE` | `/api/projects/{id}/flows/{flowId}` | Delete the flow; the scans it ran stay (`204`) |
| `POST` | `/api/projects/{id}/flows/{flowId}/run` | Run it as a scan (`201`, the queued scan) |
| `GET` | `/api/scans/{id}/flow-steps/{position}/screenshot` | The screenshot of a failed step |

The body of `POST` and `PUT` is the flow as above, with its secrets:

```json
{
  "name": "Sign in",
  "kind": "signIn",
  "steps": [
    { "action": "goto", "url": "/login" },
    { "action": "fill", "target": { "label": "Email" }, "text": "tester@example.org" },
    { "action": "fill", "target": { "label": "Password" }, "secret": "password" },
    { "action": "click", "target": { "role": "button", "name": "Sign in" } }
  ],
  "secrets": [{ "name": "password", "value": "…" }]
}
```

`secrets` lists every secret of the flow; one not listed is removed, and `"value": null` keeps the stored value. A secret's name starts with a letter and has letters, digits, `_` and `-` (up to 50 characters); its value has 1 to 1,000 characters. Invalid values are refused with `400` and the errors per field (`name`, `kind`, `steps[2].target`, `steps[4].state`, `secrets[0].value`, …); a second sign-in flow is refused on `kind`.

The answer:

```json
{
  "id": "…",
  "name": "Sign in",
  "kind": "signIn",
  "steps": [ … ],
  "secretNames": ["password"],
  "secretsOrigin": "https://example.com",
  "secretsOriginMatches": true,
  "secretsUnreadable": false,
  "createdAt": "2026-12-04T10:00:00Z",
  "updatedAt": "2026-12-04T10:00:00Z",
  "lastRun": {
    "scanId": "…",
    "status": "failed",
    "problem": { "code": "flowStepFailed", "args": { "flow": "Sign in", "step": "5", "action": "verify" } },
    "createdAt": "…",
    "finishedAt": "…",
    "steps": [
      { "position": 0, "flow": "signIn", "index": 0, "action": "goto", "description": "/login", "status": "passed", "url": "https://example.com/login", "durationMs": 840, "problem": null, "hasScreenshot": false }
    ]
  }
}
```

A scan that ran flows has `flowSteps` in `GET /api/scans/{id}`, in the same form as `lastRun.steps`; its summary has `flowId` and `flowName` for a journey's scan, and its pages have `state`. `POST /api/projects/{id}/scans` does not take the mode `flow`; journeys are run through their own endpoint. A read-only API token can read flows but not change or run them.
