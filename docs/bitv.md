# BITV 2.0 test steps

The *Barrierefreie-Informationstechnik-Verordnung* (BITV 2.0) sets the accessibility requirements for the websites and mobile applications of public bodies of the German federation; the federal states have their own laws that refer to it or follow it. § 3 BITV 2.0 presumes its requirements are met when the harmonised standard cited in the Official Journal of the EU is met, which for websites is EN 301 549 ([en-301-549.md](en-301-549.md)). § 4 and § 7 add requirements of their own for websites.

In Germany, websites of public bodies are usually audited step by step: the requirements of EN 301 549 for web content are split into test steps, each checked on a sample of pages, and the result is given per step. Eqlio offers this as a standard of its own for an audit, **BITV 2.0 test steps**, with a checklist, a results table and an audit report in the order of the steps, in every interface language, German included.

Nothing Eqlio shows or writes is an official test procedure, a test mark, a seal or a certificate. The steps are Eqlio's own, the audit covers a sample of pages, and the organisation stays responsible for its accessibility statement.

## Sources and licence

Checked on 5 December 2026:

| Source | What Eqlio takes | Status |
|---|---|---|
| [BITV 2.0](https://www.gesetze-im-internet.de/bitv_2_0/) at the federal law portal: [§ 3](https://www.gesetze-im-internet.de/bitv_2_0/__3.html), [§ 4](https://www.gesetze-im-internet.de/bitv_2_0/__4.html), [§ 7](https://www.gesetze-im-internet.de/bitv_2_0/__7.html), [Anlage 2](https://www.gesetze-im-internet.de/bitv_2_0/anlage_2.html) | The four checks of BITV 2.0 below, named and described in Eqlio's words, with their paragraph | Statutes are official works and free of copyright in Germany (§ 5 UrhG) |
| [§ 12b BGG](https://www.gesetze-im-internet.de/bgg/__12b.html) | The feedback mechanism the statement must offer | As above |
| EN 301 549 V3.2.1 and V4.1.1 | The clauses and their WCAG criteria, as for an audit against EN 301 549 | Clause numbers and short names only ([en-301-549.md](en-301-549.md#copyright)) |

The test procedure most used for public bodies in Germany publishes its test steps in a public repository. When this was checked (its release of 1 October 2026, based on EN 301 549 V3.2.1, with about a hundred steps numbered after the clauses, such as 9.1.1.1a), it carried **no open licence**: its terms allow using the steps only within that procedure, done by its own test centres with their quality assurance, or for internal self-assessment, and not for commercial test assignments; its name and the name of its test are registered trademarks, and the owner treats similar names for similar services as an infringement.

So Eqlio takes none of that procedure's text: no step descriptions, test instructions or step titles, and not its name. Eqlio's steps are derived from EN 301 549 directly, named and described by Eqlio, and their numbers are the clause numbers, with a letter for each part of a clause Eqlio splits. Neither the interface nor any report names another procedure or suggests that an audit in Eqlio is one.

## The steps

`src/Eqlio.Core/Audits/Europe/BitvSteps.cs` holds the steps as data, with the version of the list (`ListVersion`, now 1) and the date the sources were checked (`Checked`). An audit follows a version of EN 301 549 (V3.2.1 by default, or V4.1.1), chosen when it is started, which fixes its WCAG version and level as for an audit against EN 301 549. The steps are, in order:

- **Every clause of the version** that an audit against EN 301 549 lists ([en-301-549.md](en-301-549.md#the-mapping-as-data)): the clauses of chapter 9 with their WCAG criterion, and the clauses outside it, which only a person checks.
- **Two clauses split into parts**, as the broadest criteria are in practice:

| Clause | WCAG | Parts |
|---|---|---|
| 9.1.1.1 | 1.1.1 Non-text Content | a: image controls; b: informative images and objects; c: decorative images hidden from assistive technology; d: CAPTCHAs |
| 9.1.3.1 | 1.3.1 Info and Relationships | a: headings; b: lists; c: quotations; d: page regions and groups; e: header cells of data tables; f: data cells tied to their headers; g: layout tables without table semantics; h: form fields with associated labels |

- **The checks of BITV 2.0** for websites of public bodies, last:

| Step | Check | Source |
|---|---|---|
| BITV-4.1 | Explanations in German Sign Language on the home page: the main content, navigation, the essentials of the accessibility statement and other content in sign language | § 4, Anlage 2 Teil 1 |
| BITV-4.2 | Explanations in Easy Language (Leichte Sprache) on the home page, with the same content | § 4, Anlage 2 Teil 2 |
| BITV-7.1 | The accessibility statement is reachable from the home page and from every page | § 7 (1) |
| BITV-7.2 | The feedback mechanism is directly reachable from every page and easy to use | § 7 (2), § 12b (2) no. 2 BGG |

The tests check that every step except the checks of BITV 2.0 is tied to a clause the version lists and to that clause's WCAG criterion, that every clause has at least one step, and that step numbers are unique (`BitvStepsTests`).

Each part and each check of BITV 2.0 has a short guide of what to check in the interface, written by Eqlio; a whole clause shows the guide of its criterion, or the guide for clauses checked by hand.

## Audits

Choose **BITV 2.0 test steps** as the standard when starting an audit ([audits.md](audits.md)), and the version of EN 301 549. Through the API: `"standard": "bitv"` and `"checklistVersion": "3.2.1"` or `"4.1.1"` (left out: 3.2.1).

The checklist lists every step in order. Each item carries `step` (the step number shown) and `clause` (its EN 301 549 clause; null for a check of BITV 2.0). Items are addressed by:

- a whole clause of chapter 9: the WCAG criterion's number (`/criteria/1.4.3`, step 9.1.4.3), so it takes results, evidence, what the scan found and the guided tests exactly as in a WCAG audit;
- a part of a clause: the step number (`/criteria/9.1.1.1a`). It keeps the criterion's level and Understanding page, and shows what the scan found for the whole criterion: the rules do not tell the parts apart;
- a clause outside chapter 9: the clause number (`/criteria/12.1.1`);
- a check of BITV 2.0: its number (`/criteria/BITV-4.1`). It has no level and no rule, and is not applicable where the website is not one of a public body.

For BITV-4.1, the project's **Sign language** page says whether a recorded German Sign Language video is bound to the whole home page and which other pages have one ([sign-language.md](sign-language.md#coverage)). That helps the check but does not replace it: whether the video explains the content, the navigation and the essentials of the statement is for a person to judge.

An issue recorded from a part carries the whole criterion (1.1.1 for 9.1.1.1a), so it joins the project's issues for that criterion and its clause filter; the page of each part of a criterion lists the issues recorded from any of its parts in the audit. An issue recorded from a check of BITV 2.0 carries the check's number.

The results table and its CSV download follow the steps; the CSV has the column `bitv_step`. The share of criteria met counts every step. The audit report names each row with its step, name, clause and WCAG criterion (*9.1.1.1a Grafische Bedienelemente haben eine Textalternative (EN 9.1.1.1, WCAG 1.1.1, Stufe A)*), or with its paragraph for a check of BITV 2.0, and says among its limits where the steps come from and that it is no test mark, seal or certificate.

A statement drafted from the audit ([statements.md](statements.md#germany)) lists the failed steps as non-accessible content.

## Not covered

- Guided tests record their results only into steps that are whole criteria; a part of 1.1.1 or 1.3.1 takes a person's result directly.
- Mobile applications: the checks of BITV 2.0 are for websites; § 7 (1) has its own rule for where the statement of an app is published.
- The laws of the federal states, where they differ from BITV 2.0.
