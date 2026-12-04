"""Drives an Eqlio installation through its API from inside the Compose network (see compose.offline.yml).

    probe.py seed     first-run setup, an AI provider with a key, a project with sign-in details (which the worker
                      must read to scan) and a finished scan of the test site;
                      writes what it made to /state/seed.json
    probe.py verify   signs in and checks that the scan, its issues, a screenshot, the AI key and the sign-in
                      details are readable
    probe.py scan     setup and one scan of the test site (the offline check)
"""
import http.cookiejar
import json
import sys
import time
import urllib.error
import urllib.request

BASE = "http://api:8080"
EMAIL = "admin@example.org"
PASSWORD = "correct horse battery"

jar = http.cookiejar.CookieJar()
opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(jar))


def call(method, path, body=None, expect=(200, 201, 204)):
    data = None if body is None else json.dumps(body).encode()
    request = urllib.request.Request(BASE + path, data=data, method=method)
    request.add_header("Content-Type", "application/json")
    token = next((c.value for c in jar if c.name == "XSRF-TOKEN"), None)
    if token:
        request.add_header("X-XSRF-TOKEN", token)
    try:
        with opener.open(request, timeout=30) as response:
            status, raw = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, raw = error.code, error.read()
    if status not in expect:
        raise SystemExit(f"{method} {path}: {status} {raw[:300]!r}")
    kind = raw[:1]
    return status, (json.loads(raw) if kind in (b"{", b"[") else raw)


def wait_healthy():
    for _ in range(90):
        try:
            if call("GET", "/healthz", expect=(200, 503))[0] == 200:
                return
        except Exception:
            pass
        time.sleep(2)
    raise SystemExit("the API did not become healthy")


def sign_in(setup):
    call("GET", "/api/session")
    if setup:
        call("POST", "/api/setup", {"email": EMAIL, "password": PASSWORD})
    else:
        call("POST", "/api/auth/login", {"email": EMAIL, "password": PASSWORD})
    call("GET", "/api/session")


def findings(scan_id):
    """Every finding of a scan, read a page at a time."""
    items, page = [], 1
    while True:
        _, listed = call("GET", f"/api/scans/{scan_id}/findings?page={page}&pageSize=200")
        items += listed["items"]
        if len(items) >= listed["total"] or not listed["items"]:
            return items
        page += 1


def scan_site(sign_in_details=False):
    _, project = call("POST", "/api/projects", {
        "name": "Offline test site",
        "baseUrl": "http://site/",
        "settings": {"maxPages": 5, "requestDelayMs": 0, "viewports": ["desktop"]},
    })
    if sign_in_details:
        # The test site needs no signing in; the cookie only makes the worker read the sign-in details' key ring.
        call("PUT", f"/api/projects/{project['id']}/authentication", {
            "cookies": [{"name": "session", "value": "backup-check-0123456789"}],
        })
    _, scan = call("POST", f"/api/projects/{project['id']}/scans", {})
    deadline = time.time() + 300
    while time.time() < deadline:
        _, detail = call("GET", f"/api/scans/{scan['id']}")
        status = detail["summary"]["status"]
        if status in ("completed", "failed", "cancelled"):
            break
        time.sleep(2)
    else:
        raise SystemExit("the scan did not finish in 5 minutes")
    if status != "completed":
        raise SystemExit(f"the scan {status}: {detail['summary'].get('error')}")
    pages = detail["checkedPageCount"]
    issues = findings(scan["id"])
    if pages < 2 or not issues:
        raise SystemExit(f"expected two pages with issues, got {pages} pages and {len(issues)} issues")
    print(f"scan {scan['id']}: {pages} pages, {len(issues)} issues")
    return project, scan, issues


def screenshot_of(scan_id, issues):
    for issue in issues:
        status, body = call("GET", f"/api/scans/{scan_id}/issues/{issue['id']}/screenshot", expect=(200, 404))
        if status == 200:
            return issue["id"], len(body)
    raise SystemExit("no issue has a screenshot")


def main(mode):
    wait_healthy()
    if mode == "scan":
        sign_in(setup=True)
        scan_site()
    elif mode == "seed":
        sign_in(setup=True)
        _, provider = call("POST", "/api/ai/providers", {
            "name": "Local models",
            "kind": "openAiCompatible",
            "baseUrl": "http://models.internal:11434/v1",
            "apiKey": "sk-backup-check-0123456789",
        })
        project, scan, issues = scan_site(sign_in_details=True)
        issue_id, size = screenshot_of(scan["id"], issues)
        state = {"project": project["id"], "scan": scan["id"], "issues": len(issues),
                 "screenshotIssue": issue_id, "screenshotBytes": size, "provider": provider["id"]}
        with open("/state/seed.json", "w") as file:
            json.dump(state, file)
        print("seeded", state)
    elif mode == "verify":
        with open("/state/seed.json") as file:
            state = json.load(file)
        sign_in(setup=False)
        _, detail = call("GET", f"/api/scans/{state['scan']}")
        assert detail["summary"]["status"] == "completed", detail["summary"]
        issues = findings(state["scan"])
        assert len(issues) == state["issues"], (len(issues), state["issues"])
        _, shot = call("GET", f"/api/scans/{state['scan']}/issues/{state['screenshotIssue']}/screenshot")
        assert len(shot) == state["screenshotBytes"], "the screenshot differs"
        _, ai = call("GET", "/api/ai")
        provider = next(p for p in ai["providers"] if p["id"] == state["provider"])
        assert provider["hasApiKey"] and not provider.get("apiKeyUnreadable"), provider
        _, auth = call("GET", f"/api/projects/{state['project']}/authentication")
        assert auth["configured"] and not auth["unreadable"] and auth["cookieNames"] == ["session"], auth
        print("verified: scan, issues, screenshot, the encrypted AI key and the sign-in details are readable")
    else:
        raise SystemExit(__doc__)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "")
