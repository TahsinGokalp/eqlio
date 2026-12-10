# Tests with assistive technology and users

Rules and a person's checklist find much, but not how the site works for someone who uses it with a screen reader, a magnifier, voice control or switches. An audit, whatever its standard (WCAG, EN 301 549, the BITV 2.0 test steps or Türkiye's Level A checklist), can record sessions in which an expert using assistive technology, or a user with a disability, tries tasks on the site.

Open an audit and choose **Open the test sessions**.

For an audit against Türkiye's Level A checklist, the three stages the directive asks for are recorded on the review's commission and tests page ([turkey-checklist.md](turkey-checklist.md)); the sessions here are a more detailed record that works alongside them for every standard.

## A session

| Field | Meaning |
|---|---|
| Date | The day of the session |
| Tester | A pseudonym or role, such as "Tester A" or "screen reader user". A real name is not needed |
| Kind of test | An expert using assistive technology, or a user with a disability |
| Disability category | For a user with a disability only, as a general category: vision, hearing, physical or motor, cognitive, speech, or more than one. Only with recorded consent (see below) |
| Assistive technology | Screen reader, screen magnifier, voice control, switch access, other, or none (keyboard only, for example), with the product (NVDA, JAWS, VoiceOver, TalkBack, ZoomText, Dragon…) and its version |
| Browser, operating system, device | With their versions, such as "Firefox 133", "Windows 11", "laptop" |
| Tasks | Up to 30, in order. Each has a result: completed, completed with difficulty, not completed, or not tried yet, and an observation |
| Observations | What was seen during the session as a whole |
| Evidence files | Up to 20 images per session (PNG, JPEG or WebP, up to 10 MB each), checked by their content, not by their name |

**Common combination** fills in the assistive technology, browser, operating system and device for the usual pairs: NVDA with Firefox or Chrome, JAWS with Chrome and Narrator with Edge on Windows, VoiceOver with Safari on macOS and iOS, TalkBack with Chrome on Android, ZoomText, Windows Magnifier and the macOS zoom, Dragon, Voice Control on iOS, Switch Access on Android, and keyboard only. **Add the common tasks** adds four ready-made tasks that suit every combination: signing in, searching and opening a result, filling in and sending a form (including correcting an error) and moving through the main menu and back. Their titles are written in the interface language and can be changed.

Sessions are kept with the audit and deleted with it. Once the audit is locked as completed, its sessions can no longer be added, changed or deleted ([audits.md](audits.md#locking-a-completed-audit)).

## Issues from observations

From a session, a member records an issue of the project against a success criterion of the audit (for EN 301 549 and BITV 2.0, an item of its checklist), optionally naming the task, the page and the element. The issue is a manual issue, like one recorded from a failed criterion ([audits.md](audits.md#issues-from-failed-criteria)): it appears in the project's issue list marked **From a user test**, links back to the session and takes statuses, notes and assignees like any issue. Deleting the session keeps the issue without the link. As from failed criteria, issues can still be recorded once the audit is locked.

## In the audit report

When an audit has sessions, its results report has a section **Tests with assistive technology and users**:

- A coverage table: each combination of assistive technology, browser and operating system with its number of sessions and of tasks completed, completed with difficulty, not completed and not tried. The same product or browser written in another case counts once.
- Each session with its date, kind, assistive technology, browser, operating system, device, observations and its tasks with their results.

Testers are numbered ("Tester 1", "Tester 2"), and the same pseudonym keeps its number across sessions. Their entries are named only when the person creating the report ticks **Name the testers of the user test sessions** (`nameTesters` in the API); that is off by default. A disability category appears only as the general category recorded with consent.

## Personal data

A test with users records data about people, and a disability category is health data, a special category of personal data under the GDPR (article 9) and Türkiye's KVKK (article 6). Eqlio keeps it to a minimum:

- **As little as possible.** A tester is a pseudonym or role; no name, contact details or birth date is asked for. The form says not to write names, contact details or health details in observations, and that evidence images should not show the participant.
- **Only with consent.** A disability category is accepted only for a participant with a disability and only when **The participant gave explicit consent** is ticked. The server refuses it otherwise (`400` on `disabilityCategory`), and the database refuses it too, so no other path can store it. Taking consent away removes the category. Only general categories exist, never a diagnosis.
- **Anonymous in reports by default.** See above.
- **Can be deleted.** Deleting a session deletes its tasks, files and every personal detail in it at once; issues recorded from it stay without the link. Deleting the audit deletes all its sessions.

How consent is asked for and documented, and on which legal basis the institution processes the data, stays the institution's responsibility; Eqlio records only that consent was given. Sessions are not covered by the audit log's field history, and backups made before a deletion still hold the deleted data until they expire ([install.md](install.md)).

The interface shows the same note, in every interface language, above the sessions and on each session:

| Language | Note |
|---|---|
| English | Record as little about people as you can: a pseudonym or role instead of a name. A disability category is health data; it is recorded only as a general category and only with the participant's explicit consent. Reports number the testers and leave their names out unless you choose otherwise. A session can be deleted at any time with its tasks, files and personal data. |
| Türkçe | Kişiler hakkında olabildiğince az bilgi kaydedin: ad yerine rumuz ya da rol. Engel grubu sağlık verisidir; yalnızca genel kategoriyle ve yalnızca katılımcının açık rızasıyla kaydedilir. Raporlar, aksini seçmedikçe test edenleri numaralandırır ve adlarını yazmaz. Bir oturum görevleri, dosyaları ve kişisel verileriyle her zaman silinebilir. |
| Deutsch | Erfassen Sie so wenig wie möglich über Personen: ein Pseudonym oder eine Rolle statt eines Namens. Eine Behinderungskategorie ist ein Gesundheitsdatum; sie wird nur als allgemeine Kategorie und nur mit ausdrücklicher Einwilligung erfasst. Berichte nummerieren die Testpersonen und nennen keine Namen, sofern Sie nichts anderes wählen. Eine Sitzung kann jederzeit mit Aufgaben, Dateien und personenbezogenen Daten gelöscht werden. |
| Français | Enregistrez le moins possible sur les personnes : un pseudonyme ou un rôle plutôt qu'un nom. Une catégorie de handicap est une donnée de santé ; elle n'est enregistrée que comme catégorie générale et seulement avec le consentement explicite du participant. Les rapports numérotent les testeurs et omettent leur nom, sauf choix contraire. Une session peut être supprimée à tout moment avec ses tâches, fichiers et données personnelles. |
| Español | Registre lo menos posible sobre las personas: un seudónimo o un rol en lugar de un nombre. Una categoría de discapacidad es un dato de salud; solo se registra como categoría general y solo con el consentimiento explícito del participante. Los informes numeran a los evaluadores y omiten sus nombres, salvo que elija otra cosa. Una sesión puede eliminarse en cualquier momento con sus tareas, archivos y datos personales. |
| Italiano | Registra il meno possibile sulle persone: uno pseudonimo o un ruolo invece di un nome. Una categoria di disabilità è un dato sanitario; viene registrata solo come categoria generale e solo con il consenso esplicito del partecipante. I report numerano i tester e ne omettono il nome, salvo scelta diversa. Una sessione può essere eliminata in qualsiasi momento con attività, file e dati personali. |
| Nederlands | Leg zo weinig mogelijk over mensen vast: een pseudoniem of rol in plaats van een naam. Een categorie van beperking is een gezondheidsgegeven; ze wordt alleen als algemene categorie en alleen met uitdrukkelijke toestemming vastgelegd. Rapporten nummeren de testers en laten namen weg, tenzij u anders kiest. Een sessie kan altijd worden verwijderd met haar taken, bestanden en persoonsgegevens. |
| Português | Registe o mínimo possível sobre as pessoas: um pseudónimo ou uma função em vez de um nome. Uma categoria de deficiência é um dado de saúde; só é registada como categoria geral e apenas com o consentimento explícito do participante. Os relatórios numeram os avaliadores e omitem os nomes, salvo outra escolha. Uma sessão pode ser eliminada a qualquer momento com as suas tarefas, ficheiros e dados pessoais. |
| Polski | Zapisuj jak najmniej o osobach: pseudonim lub rola zamiast nazwiska. Kategoria niepełnosprawności to dane o zdrowiu; zapisuje się ją tylko jako kategorię ogólną i tylko za wyraźną zgodą uczestnika. Raporty numerują testerów i pomijają nazwiska, chyba że wybierzesz inaczej. Sesję można w każdej chwili usunąć wraz z zadaniami, plikami i danymi osobowymi. |

## API

Reading needs a viewer, everything else a member ([roles.md](roles.md)). Requests that change a session of a locked audit answer `409` with the code `locked`.

| Method | Path | What it does |
|---|---|---|
| `GET` | `/api/projects/{id}/audits/{auditId}/user-tests` | The sessions in short, with `coverage`: each combination of `assistiveTechnology`, `assistiveTechnologyName`, `browser` and `operatingSystem` with `sessions`, `completed`, `struggled`, `notCompleted` and `notTried` |
| `POST` | `/api/projects/{id}/audits/{auditId}/user-tests` | Record a session (`201`). Body: `{ "date", "tester", "participant", "consent", "disabilityCategory", "assistiveTechnology", "assistiveTechnologyName", "assistiveTechnologyVersion", "browser", "operatingSystem", "device", "observations", "tasks": [{ "id", "title", "outcome", "observation" }] }`. `assistiveTechnology` is `screenReader`, `magnifier`, `voiceControl`, `switchAccess`, `other` or `none`; `disabilityCategory` is `vision`, `hearing`, `mobility`, `cognitive`, `speech` or `multiple`, and needs `participant` and `consent`; a task's `outcome` is `completed`, `struggled`, `notCompleted` or left out |
| `GET` | `/api/projects/{id}/audits/{auditId}/user-tests/{sessionId}` | A session with its `tasks`, `files` and `issues` |
| `PUT` | `/api/projects/{id}/audits/{auditId}/user-tests/{sessionId}` | Change a session; the body is the same as for `POST`. The tasks sent replace the stored ones; a task sent with its `id` keeps it, and the issues that name it keep the link |
| `DELETE` | `/api/projects/{id}/audits/{auditId}/user-tests/{sessionId}` | Delete a session with its tasks, files and personal data (`204`) |
| `POST` | `/api/projects/{id}/audits/{auditId}/user-tests/{sessionId}/files` | Upload an evidence image as `multipart/form-data` with the field `file` (`201`) |
| `GET`, `DELETE` | `/api/projects/{id}/audits/{auditId}/user-tests/{sessionId}/files/{fileId}` | Download or remove an evidence image |
| `POST` | `/api/projects/{id}/audits/{auditId}/user-tests/{sessionId}/issues` | Record an issue (`201`). Body: `{ "criterion", "title", "taskId", "pageUrl", "selector", "impact", "note" }`; `criterion` must be an item of the audit's checklist. Also once the audit is locked |
| `POST` | `/api/projects/{id}/audits/{auditId}/reports` | With `"nameTesters": true`, a results report names the testers as entered; left out, they are numbered |

Issues recorded from a session carry `testSessionId` in the issue list and the issue's details.
