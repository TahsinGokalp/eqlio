# Security policy

## Reporting a vulnerability

Please do not report security problems in public issues, pull requests or discussions.

Report them privately through GitHub instead:

1. Open the **Security** tab of this repository.
2. Choose **Report a vulnerability**.
3. Describe the problem: what an attacker can do, the affected version or commit, and the steps or a small proof of concept to reproduce it.

Only the maintainers can see the report. You will get an answer in the report itself, usually within a week. We will keep you informed while we work on a fix, agree on a disclosure date with you, and credit you in the advisory unless you prefer otherwise.

## Supported versions

Eqlio has not had a release yet. Until version 1.0, only the latest release (and the `main` branch) receives security fixes. A fix is published as a new release with a GitHub security advisory and an entry in [CHANGELOG.md](CHANGELOG.md).

## Scope

Eqlio is installed by an organisation on its own servers. Reports are especially welcome about:

- reaching internal networks or the cloud metadata address through a scan, despite the [internal network check](docs/development.md#scan-targets-and-internal-networks)
- signing in, sessions, API tokens and the request-token check
- reading or changing another project's data, or stored secrets such as AI provider keys
- the visitor toolbar: anything that lets a page or a visitor run script through it on a site that embeds it
- the container images and the production Compose file

Out of scope:

- findings that need an administrator account or access to the server, unless they let someone go beyond those rights
- missing hardening headers or rate limits without a concrete attack
- results of automated scanners without a working example
- denial of service by sending large amounts of traffic
- accessibility problems in Eqlio itself; these are bugs, report them as an issue

## Safe harbour

We will not take action against research done in good faith: test only your own installation, do not access or change other people's data, and give us reasonable time to fix the problem before you publish it.
