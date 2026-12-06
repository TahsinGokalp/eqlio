# Broken links

A site scan checks the links on its pages and lists those that lead nowhere. Broken links do not count in the score: the list is there to be worked through, not to grade the site. A broken skip link is the exception that names a criterion: it is tied to 2.4.1 (Bypass Blocks).

The check is on for new projects. Two project settings, under **Links**, turn it off or leave out links to other sites. Page scans and user-flow scans do not check links.

## What is found

While a page is checked in the first screen size, the scanner reads its `a` and `area` links with an `http` or `https` address (up to 1,000 per page; `mailto:`, `tel:` and `javascript:` links are left out) and the ids and anchor names on the page. For each link it keeps the page, the text a reader hears for the link (`aria-labelledby`, `aria-label`, the link's text, the text alternatives of its images, or its `title`, up to 300 characters) and whether it is a skip link: one of the first three links of the page, pointing at a place on the same page (`href="#…"`).

Addresses are normalised as page addresses are, but the fragment is kept: `/about#team` and `/about#history` are two links to one address. A link found on several pages is listed once, with every page. At most 5,000 addresses are listed per scan (`Scanner:MaxLinks`).

## What is asked

After the last page (and after the [documents](documents.md)), each address is checked once, however many links point at it and with however many fragments:

- A link to a page the scan checked takes that page's answer; nothing is asked again. This does not apply to a page that was reached through a redirect, whose redirects are counted with a request of its own.
- Every other address gets a `HEAD` request. When the server refuses `HEAD` (or answers it with an error other than 429), it is asked once more with `GET`, reading only the headers.
- Redirects are followed one by one, each hop through the same target checks as the pages, up to ten.
- Each address has 10 seconds to answer, redirects included (`Scanner:LinkTimeoutSeconds`).

All requests go through the scan's filtering proxy: an internal address, or an address `robots.txt` does not allow (unless the project ignores it), is not asked. Requests to the scanned site wait their turn with the project's wait between pages. A `robots.txt` that cannot be read because the site does not answer does not stop the check; the link's own request then shows the site unreachable.

### Other sites

Links to other sites are asked politely:

- one request at a time per host, at least a second apart (`Scanner:ExternalLinkDelayMs`); at most four addresses are checked at once in all (`Scanner:LinkConcurrency`);
- the host's `robots.txt` is followed like the site's own;
- a result is kept by the worker for an hour (`Scanner:ExternalLinkCacheMinutes`, 0 for none), so a link many scans find is not asked again each time;
- places on another site's page (`#…`) are not looked for.

## Results

| Result | When |
|---|---|
| Works | The address answers with 2xx or 3xx, after at most one redirect, and the place the fragment points at exists |
| Redirect chain | The address answers, but only after two or more redirects; link to the final address instead |
| Broken | An error status (4xx, 5xx), no answer in time, a host name that does not exist, a server that cannot be reached, redirects that loop or go on past ten, or a fragment with no element of that id or anchor of that name on the page |
| Not verified | The server turned the check itself away: 429 (too many requests) from any site, or 401, 403 or 999 from another site, which usually block automated requests. These are not counted as broken; open the link yourself |
| Not checked | Not requested: `robots.txt`, the scan target checks, or the project does not check links to other sites |

A fragment counts as found when the page has an element with that id, an `a` element with that name, or when it is `#top`. For a page the scan checked, the ids are read from the page as the browser showed it. For a page on the site the scan did not check (or checked before the scan was resumed), the page is fetched with `GET` and its ids are read from the first 2 MiB of its HTML, so ids that only a script adds are not seen there.

## Interface and API

The scan page links to the list with the number of broken links, and the project page links to the links of its latest completed site scan. The list shows broken links first, filters by result and by place (on the site or on other sites), and downloads as CSV. Each link names its result, its redirects and final address, the pages it is on with its text there, and whether it is a skip link.

- `GET /api/scans/{id}/links?status=ok|warning|broken|unverified|skipped|pending&scope=internal|external`: the count of each result, whether some are still waiting, the number of matching links and the first 1,000 of them with their pages.
- `GET /api/scans/{id}/links/export?status=…&scope=…&lang=…&delimiter=comma|semicolon`: the CSV file with every matching link. Columns: `link`, `external`, `status`, `problem`, `http_status`, `redirects`, `final_url`, `criterion`, `page`, `link_text`, `skip_link`.

Both are open to viewers. Links are stored with the scan and deleted with it.

The project settings are `checkLinks` and `checkExternalLinks` in the project's `settings`, both on by default.
