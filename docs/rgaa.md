# RGAA

The *Référentiel général d'amélioration de l'accessibilité* (RGAA) is the French government's technical method for checking the accessibility of websites and mobile applications against the requirements of article 47 of law no. 2005-102 of 11 February 2005. It splits the requirements of EN 301 549 for web content (WCAG 2.1, Levels A and AA) into 106 criteria in 13 topics, each with one or more tests, and sets how the results add up to a conformance rate and what the accessibility statement (*déclaration d'accessibilité*) says.

Eqlio offers the RGAA as a standard of its own for an audit: a checklist of its criteria, the rates its method gives, an audit report in its order and the French statement. The criteria are shown in French, as published; the report and the statement are written in French only.

Nothing Eqlio shows or writes is a certification, a label or an official document. The audit covers a sample of pages, and the organisation stays responsible for its statement.

## Sources and licence

Checked on 9 December 2026:

| Source | What Eqlio takes | Status |
|---|---|---|
| [RGAA 4.1.2](https://accessibilite.numerique.gouv.fr/methode/criteres-et-tests/), published on 18 April 2023 by the Direction interministérielle du numérique (DINUM), as data in its [public repository](https://github.com/DISIC/accessibilite.numerique.gouv.fr/blob/main/RGAA/criteres.json) | The topics, the criteria and their tests in French, and the WCAG success criteria the referential gives for each criterion | [Licence Ouverte 2.0](https://www.etalab.gouv.fr/licence-ouverte-open-licence/): reuse, also commercial, with attribution (source and date of last update), without suggesting any endorsement |
| [Évaluation de la conformité](https://accessibilite.numerique.gouv.fr/obligations/evaluation-conformite/) and the audit grid of the [audit kit](https://accessibilite.numerique.gouv.fr/ressources/kit-audit/) (*grille d'audit RGAA 4.1.2*, ODS) | How the rates are computed (below) | Licence Ouverte 2.0 |
| [Déclaration d'accessibilité](https://accessibilite.numerique.gouv.fr/obligations/declaration-accessibilite/) and [schéma pluriannuel](https://accessibilite.numerique.gouv.fr/obligations/schema-pluriannuel/) | The sections of the statement, the status thresholds and the wording of the recourse to the Défenseur des droits | Licence Ouverte 2.0 |
| The model audit report (*modèle de rapport d'audit*, November 2019) | The parts of the audit report | Licence Ouverte 2.0 |

Version 4.1.2 is the version in force. The referential's site announces version 5 for the end of 2026; it was not published when this was checked. A new version is added as a new data file; audits keep the version they were started with.

The attribution is written in the footer of every report: the referential's name and version, its publisher, the date it was published, the licence, the date Eqlio checked it, that the links to its glossary were taken out, and that the reuse implies no endorsement.

## The data

`web/src/rgaa/criteria.json` holds the referential as data, with its version, publication date, the date it was checked, the source and the licence. It is built from the official `criteres.json`: the topics, each criterion's number, question and tests (with the conditions a test lists), and the WCAG criteria its references give. The links to the glossary are taken out of the text, which otherwise stays as published. The server embeds the file (`src/Eqlio.Core/Audits/France/Rgaa.cs`), and the interface reads the same file to show a criterion's tests.

The tests check (`RgaaTests`):

- the version, the 13 topics, 106 criteria and 258 tests, and that every test belongs to its criterion;
- that every criterion maps to at least one WCAG success criterion, and that each is a criterion of WCAG 2.1 at Level A or AA. Every WCAG 2.1 A and AA criterion is mapped from some RGAA criterion except 1.2.4 Captions (Live), which the referential's media criteria do not test;
- the rule engine's RGAA tags: the engine tags some rules with the RGAA tests they check (`RGAA-1.1.1` is test 1 of criterion 1.1). Every such tag must name a test of the referential, and the criterion it belongs to must share a WCAG criterion with the rule's WCAG tags. Four rules do not, and are listed in the test so a change in the engine shows: `area-alt` (test 1.1.2, rule tagged 2.4.4 and 4.1.2), `server-side-image-map` (1.1.4, rule tagged 2.1.1), `aria-meter-name` and `aria-progressbar-name` (11.1.1, rules tagged 1.1.1). The engine ties them to the RGAA test by what they check, which is reasonable; Eqlio uses the tags as they are.

## Audits

Choose **RGAA** as the standard when starting an audit ([audits.md](audits.md)). Through the API: `"standard": "rgaa"`. The audit follows RGAA 4.1.2 and WCAG 2.1 Levels A and AA; a different WCAG version or level is refused.

The checklist lists the 106 criteria in order, addressed as `RGAA-1.1` to `RGAA-13.12` (`/criteria/RGAA-1.1`); `step` carries the plain number (`1.1`). A criterion has no WCAG level (the RGAA has none) and no Understanding page; its page shows its tests and the WCAG criteria it maps to.

Results are given per page of the sample, as the method asks: conforming (pass), non-conforming (fail) or not applicable. A result given for the whole criterion counts on every page that has no result of its own. An issue recorded from a criterion carries its key (`RGAA-1.1`).

What the scan found for a criterion comes from the rules tagged with one of its tests: an image without a text alternative counts for criterion 1.1, not for the fifteen criteria that map to WCAG 1.1.1. Criteria with no tagged rule show nothing from the scan, though they may map to WCAG criteria the scan checks.

### Rates

The rates follow the referential's method and the formulas of its audit grid:

- each criterion's status over the sample is **non-conforming** when it failed on any page, otherwise **conforming** when it was met on any page, otherwise **not tested** while a page has no result, otherwise **not applicable**;
- the **share of criteria met** (*pourcentage de critères respectés*) is the conforming criteria over the conforming and non-conforming ones;
- a page's rate is its conforming criteria over its conforming and non-conforming ones; a page where no criterion applies has none;
- the **average rate** (*taux moyen de conformité du service en ligne*) is the mean of the pages' rates, rounded to one decimal as the grid does;
- neither rate is given while any criterion is not tested on any page (the grid says *Pourcentage indisponible*).

An audit without sample pages counts as one page holding the results of the whole criteria.

The test `Rates_match_the_referentials_audit_grid_on_its_example` checks the calculation against the grid itself: an example of three pages (and seventeen pages not applicable) was filled into the official ODS grid and recalculated in LibreOffice, which gave 59.4059405940594 % of criteria met and an average rate of 75.8 %; Eqlio gives the same, page rates included. The published method has no worked example with numbers, so the grid is the reference. `tests/rgaa/grid-check.py` fills the grid the same way, to repeat the check for a new version (see the comment at its top).

The results table (`GET …/table`) has, for an audit under the RGAA, `rgaa` with each criterion's status, each page's counts and rate, the count of results still open, `percentage` and `average`; each row has `wcag` (the WCAG criteria) and `pageOutcomes`. Its CSV has the columns `rgaa_criterion` and `rgaa_wcag` ([audits.md](audits.md)). The table's own share of criteria met, which counts not applicable criteria as met, is not the RGAA's; the interface shows the RGAA's rates for these audits.

### Report

The audit report of an audit under the RGAA is written in French, whatever language is asked (`POST …/reports` with another language answers `400`; the list's default language is French). It follows the parts of the referential's model audit report:

1. introduction and context: the site, the auditor, the version, the sample, the tool used for the automated analysis;
2. the site's accessibility: the average rate and the share of criteria met, or why they are not available yet, and the count of criteria by status;
3. results by topic and by page, with each page's rate;
4. the non-conforming criteria by topic, with the pages where they fail, the auditor's note, the findings recorded for them, what the scan found and the evidence;
5. every criterion's status, page by page (C, NC, NA, NT);
6. the method and its limits.

The technologies of the site and the test environment are given in the statement, which asks for them.

## Issues

Issues show the RGAA criteria they belong to (`rgaa` in the issue list and an issue's details): from the RGAA tests their rule names, or the criterion an issue was recorded from in an audit under the RGAA. The issue list takes the filter `rgaa=1.1,3.2`: findings whose rule names a test of one of the criteria, and issues recorded from them. Rules the engine does not tag with an RGAA test (Eqlio's own rules among them) have no RGAA criterion, even where their WCAG criterion maps to one.

## Statement

An audit under the RGAA is declared with the French template, and the French template is drafted only from such an audit ([statements.md](statements.md#france)).

## Not covered

- Other versions of the RGAA than 4.1.2; RGAA 5 will be added when it is published.
- The RGAA's particular cases and technical notes are not shown; the published site has them.
- Processes (several pages of one task), for which the method counts a criterion valid on a page only when it is valid on every page of the process, are not modelled: give the same result on each page of the process.
- Derogations for disproportionate burden and exempted content are not marked per criterion; a person chooses not applicable where the method allows and describes them in the statement.
- The mobile application's own statement placement and the home page mention (*Accessibilité : partiellement conforme*) are the organisation's to publish.
