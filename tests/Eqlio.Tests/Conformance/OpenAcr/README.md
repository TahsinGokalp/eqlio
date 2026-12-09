# OpenACR files used by the tests

Copied unchanged from the GSA's OpenACR project, <https://github.com/GSA/openacr> (branch `main`, last changed 12 March 2024), on 9 December 2026:

| File | Source |
|---|---|
| `openacr-0.1.0.json` | `schema/openacr-0.1.0.json`, the JSON Schema an OpenACR file follows |
| `508.yaml` | `catalog/data/508.yaml`, the Revised Section 508 chapters |
| `en-301-549.yaml` | `catalog/data/en-301-549.yaml`, the EN 301 549 clauses |

As a work of the United States government these files are in the public domain within the United States, and the project waives copyright and related rights worldwide through the CC0 1.0 Universal public domain dedication (the project's `LICENSE.md`).

The tests check that every OpenACR file Eqlio writes is valid against the schema, and that the criteria Eqlio lists in the Section 508 and EN 301 549 chapters are those of the two catalog files.
