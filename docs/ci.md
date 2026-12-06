# Continuous integration

Eqlio's [command-line tool](cli.md) runs in a CI job as a container image with its browser. A ready GitHub Action and a GitLab CI template wrap it: they check an address, a site the job started or a build directory, keep an HTML report, the JSON results and a Markdown summary, and fail the job when a failure at or above a severity is found. With a [baseline](#baseline) they fail only on failures that are new.

| | GitHub Actions | GitLab CI |
|---|---|---|
| File | [`ci/github-action/action.yml`](../ci/github-action/action.yml) | [`ci/gitlab/eqlio.gitlab-ci.yml`](../ci/gitlab/eqlio.gitlab-ci.yml) |
| Runs | `docker run` of the `eqlio-cli` image on the runner, with the host's network | The job runs in the `eqlio-cli` image |
| Report | Job summary, and an artifact with the report directory | Artifacts, linked from the merge request ("Accessibility report") |
| Needs | A Linux runner with Docker (GitHub's `ubuntu-*` runners have it) | A Docker or Kubernetes executor |

Automated rules find only part of the accessibility problems of a page. A passing job means no failure was found by the rules that ran, not that the pages conform.

## Baseline

A site that already has failures would fail every job until all of them are fixed. A baseline lists the failures accepted for now; with it, only failures that are not in the list count towards the threshold, so a change that adds a failure fails and the others pass. The known failures are still listed, after the new ones.

```sh
# once, and whenever accepted failures should be added or fixed ones taken out
eqlio scan --serve ./dist --crawl --baseline accessibility-baseline.json --update-baseline
git add accessibility-baseline.json
```

The file lists each failure's fingerprint, the same one a server uses to tell whether a scan found an issue again ([issue-grouping.md](issue-grouping.md)), with its rule, severity, page path and selector for people reading it. The JSON results of an earlier scan (`--json`) work as a baseline too. See [cli.md](cli.md#baseline-fail-only-on-new-issues) for the details.

## GitHub Actions

The action is prepared in this repository under `ci/github-action` so that it can be published from a repository of its own. Until then, use it from this repository with a commit or tag:

```yaml
- uses: TahsinGokalp/eqlio/ci/github-action@<tag or commit>
```

### A build directory

```yaml
jobs:
  accessibility:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v7
      - run: npm ci && npm run build          # writes the site to dist/
      - uses: TahsinGokalp/eqlio/ci/github-action@<tag>
        with:
          directory: dist
          crawl: 'true'
          baseline: accessibility-baseline.json
          fail-on: serious
```

The tool serves the directory on the runner and checks it: `index.html` for a directory, `page.html` for `/page`, and `404.html` for anything else. Without `crawl`, `url` or `sitemap` it checks every HTML file in the directory; for a single-page app or a site under a path, add `--spa` or `--base-path /app/` to `args` ([cli.md](cli.md#a-build-directory)).

### A site the job starts

```yaml
      - run: |
          npm ci && npm run build
          npm start &                          # listens on port 3000
          npx --yes wait-on http://localhost:3000/
      - uses: TahsinGokalp/eqlio/ci/github-action@<tag>
        with:
          url: http://localhost:3000/
          crawl: 'true'
          max-pages: '30'
```

The container uses the runner's network, so `localhost` is the runner. A service container (`services:`) is reached on `localhost` at its mapped port in the same way.

### A preview deployment

```yaml
      - id: deploy
        run: echo "url=$(./deploy-preview.sh)" >> "$GITHUB_OUTPUT"    # however the preview is deployed
      - uses: TahsinGokalp/eqlio/ci/github-action@<tag>
        with:
          url: ${{ steps.deploy.outputs.url }}
          sitemap: ${{ steps.deploy.outputs.url }}/sitemap.xml
          baseline: accessibility-baseline.json
```

The baseline stores page paths, not addresses, and is matched by fingerprint, so a preview at a new address every time matches the same baseline.

### A scan on a server

```yaml
      - uses: TahsinGokalp/eqlio/ci/github-action@<tag>
        with:
          server: https://eqlio.example.org
          project: 0193b0e0-…
          token: ${{ secrets.EQLIO_TOKEN }}
          url: ${{ steps.deploy.outputs.url }}
```

The scan is kept on the server like any other; the project's settings decide what is checked ([cli.md](cli.md#starting-a-scan-on-a-server)).

### Inputs

| Input | Default | What it does |
|---|---|---|
| `url` | | The page to check, or where a crawl starts; with `directory`, a path in it such as `/docs/` |
| `directory` | | A build directory to serve on the runner and check |
| `crawl` | `false` | Follow links to other pages of the same site |
| `sitemap` | | A sitemap whose pages are checked; with `directory`, its path such as `/sitemap.xml` |
| `max-pages` | `50` | Most pages to check |
| `fail-on` | `minor` | `critical`, `serious`, `moderate`, `minor` or `none` |
| `baseline` | | A baseline file; only failures not in it count for `fail-on` |
| `update-baseline` | `false` | Write this scan's failures to the baseline file instead of failing on them |
| `viewport`, `wcag`, `level` | `desktop`, `2.2`, `AA` | What is checked, as in [cli.md](cli.md#checking-pages-on-your-own-machine) |
| `lang` | `en` | Language of the summary and the report: `en`, `tr`, `de` or `fr` |
| `args` | | More options for `eqlio scan`, such as `--keyboard --exclude /admin/*` |
| `server`, `project`, `token` | | Start the scan on an Eqlio installation instead |
| `report-dir` | `eqlio-report` | Where `accessibility.html`, `accessibility.json` and `summary.md` are written |
| `job-summary` | `true` | Add the summary to the job summary |
| `artifact-name` | `accessibility-report` | Upload the report directory as an artifact; empty to skip |
| `image` | `ghcr.io/tahsingokalp/eqlio-cli:latest` | The image; pin a version, such as `:0.4.0`, for repeatable runs |

Outputs: `exit-code` (0, 1 or 2 as in [cli.md](cli.md#exit-codes)), `failures`, `new-failures` (with a baseline), `report-html` and `report-json`. The step fails with exit code 1 or 2; to keep the job going and decide later, add `continue-on-error: true` and read `exit-code`.

### The job summary

The summary is Markdown with headings and lists, and every severity and result in words: the address, rules and pages, the counts, the baseline line, the result, and up to 30 failures with their rule (linked to its description), success criteria, number of elements and pages and an example. With a baseline the new failures come first; the known ones are folded away under a "Known failures" disclosure. The HTML report in the artifact has every failure and the results that need review.

## GitLab CI

Include the template and extend its hidden job:

```yaml
include:
  - remote: https://raw.githubusercontent.com/TahsinGokalp/eqlio/<tag>/ci/gitlab/eqlio.gitlab-ci.yml

accessibility:
  extends: .eqlio-scan
  stage: test
  needs: [build]                # the job whose artifacts hold public/
  variables:
    EQLIO_DIRECTORY: public
    EQLIO_CRAWL: "true"
    EQLIO_BASELINE: accessibility-baseline.json
    EQLIO_FAIL_ON: serious
```

The variables match the action's inputs: `EQLIO_URL`, `EQLIO_DIRECTORY`, `EQLIO_CRAWL`, `EQLIO_SITEMAP`, `EQLIO_MAX_PAGES`, `EQLIO_FAIL_ON`, `EQLIO_BASELINE`, `EQLIO_UPDATE_BASELINE`, `EQLIO_VIEWPORT`, `EQLIO_WCAG`, `EQLIO_LEVEL`, `EQLIO_LANG`, `EQLIO_ARGS`, `EQLIO_SERVER` and `EQLIO_PROJECT`, with the API token in a masked CI/CD variable `EQLIO_TOKEN`. The report, results and summary are kept in `eqlio-report/` as artifacts, also when the job fails, and the merge request links to the directory.

A review app:

```yaml
accessibility:
  extends: .eqlio-scan
  needs: [deploy_review]
  variables:
    EQLIO_URL: $CI_ENVIRONMENT_URL
    EQLIO_CRAWL: "true"
```

A site started for the job, as a service:

```yaml
accessibility:
  extends: .eqlio-scan
  services:
    - name: $CI_REGISTRY_IMAGE:$CI_COMMIT_SHA     # the image the pipeline built
      alias: app
  variables:
    EQLIO_URL: http://app:3000/
```

## Privacy and network

Without `server`, nothing leaves the runner: the pages are opened in the container's browser and the results are written to the workspace. The internal-network check is off, as on a developer's machine, so `localhost`, service containers and private preview addresses can be checked; add `--block-private` to `args` on a shared runner that should only reach public sites ([cli.md](cli.md#internal-addresses)).
