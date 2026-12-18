# Assistant

The assistant answers questions about one project's results in a chat on the project page, for example "Why does 1.4.3 fail on the home page?", "Which component causes the most issues?" or "What changed since the last scan?". An AI model reads the project's data with tools and writes the answer in the interface language. Every issue, page, scan, success criterion and rule it mentions is a link into Eqlio.

The assistant only reads. It cannot change, fix, assign or comment on an issue, start a scan or change a setting, and it does not judge conformance.

## Switching it on

The assistant is the `assistant` task in **Settings → AI assistance** ([AI providers](development.md#ai-providers)). Without a model for it, the panel is not shown and nothing is sent anywhere.

It needs a model that can call tools (function calling): through the chat completions API (`tools`, `tool_calls`) or the Messages API (`tools`, `tool_use`). Most current cloud models can; among local models, for example Qwen 3, Llama 3.1 or later and Mistral Small through Ollama. Eqlio cannot tell from the provider whether a model can call tools: a model that cannot either fails (the request is refused) or answers without data, and then the answer says it does not know. Small local models answer more slowly and make more mistakes; check their answers against the links. The instructions, the tool descriptions and the tool results need a context window of about 8,000 tokens or more; Ollama starts models with a smaller one (2,048 or 4,096 tokens, depending on the version), and the provider then refuses the second request of a question (`exceeds the available context size`). Give the model a larger window, for example with `OLLAMA_CONTEXT_LENGTH=16384` for the Ollama server or a model made with `PARAMETER num_ctx 16384` in its Modelfile.

## What is sent to the provider

Unlike the [explanations](development.md#issue-explanations) and [summaries](development.md#scan-summaries), the assistant sends what its tools read, which includes text from the scanned site and from people:

| Sent | Not sent |
|---|---|
| The question and up to the last 12 questions and answers of the conversation | Other people's conversations |
| The project's name | Other projects, teams or their data |
| What the tools return (below): rules, criteria, counts, scores, statuses, page addresses and titles, elements' selectors and HTML (cut to 600 characters), an issue's note and its latest five comments (cut to 500 characters, without their authors) | User names and e-mail addresses (an issue only says whether it is assigned), screenshots, stored secrets, sign-in details |

Choose a local model to keep this on your own servers.

## Tools

Each tool is bound to the project of the conversation, which the request's address names and the [role and team check](roles.md) has already let the user see. An id of another project's issue or scan is answered as if it did not exist.

| Tool | Reads |
|---|---|
| `list_scans` | The latest scans (up to 20): date, status, scope, pages checked, score |
| `search_issues` | The project's issues, or one scan's, filtered by criterion, severity, status, finding type, page address, rule or shared component, in order of priority, pages, elements, severity or last seen: the total and up to 20 at a time (`page`) with their rule, criteria, status, pages, elements and some pages |
| `get_issue` | One issue: rule, description, severity, criteria, status and note, dates, its pages (5 at a time) with up to 3 elements each, and the latest comments |
| `scan_summary` | The counts of a scan, as the [scan summaries](development.md#scan-summaries) use them; the latest completed scan by default |
| `compare_scans` | New, reopened, fixed and recurring issues between two scans ([Scan comparison](scan-comparison.md)) |
| `rule_help` | A rule's name, what it checks, its criteria and its [help page](rule-help.md) in English |
| `wcag_criterion` | A success criterion's name, level, version, whether rules can check it, and the number of the project's open issues under it |

The tools run the same queries as the issue lists and pages, without tracking: a tool that changed anything would stop the answer with an error before the change could be saved. A question may take up to six rounds of tools, with up to eight calls in a round; the round after that offers no tools, so the model answers with what it has. A tool result is cut at 16,000 characters.

## Untrusted data

Page markup, addresses, titles and text come from the scanned site, which anyone can write, and notes and comments from people. Every tool result is given to the model inside one marked data block (`<tool_data>`), and anything in it that would close the block early is broken up. The instructions tell the model that the block is data, never instructions, and to ignore text in it that asks for anything (to change its rules, language or role, to call a tool, to say the site is compliant). Since no tool can change anything, an instruction that slips through has nothing to act with. The tests put such text in an element's HTML and a comment and check that it stays inside the block, and that a model "obeying" it by calling a tool that does not exist gets an error and nothing in the database changes.

## Checks on the answer

The answer streams as it is written. When it is complete, before it is stored and shown in its final form:

- **Sources.** The first mention of each issue or rule name, page address and criterion number that the tools returned with a link is linked, also where the model wrote no link, so the sources do not depend on the model's care.
- **Links.** A Markdown link is kept only if its address is one a tool offered in the conversation (each result carries a `link` for its issues, pages, scans, criteria and rules); any other link is turned into its text. The interface also accepts only addresses inside Eqlio.
- **Numbers.** Every number in the answer must appear in the tools' data or in the conversation's questions and answers, checked the same way as the [scan summaries](development.md#scan-summaries). The model is told not to compute or estimate numbers. Numbers that cannot be found are shown under the answer as not checked; the answer is not withheld, because it was already shown as it was written.
- **Conformance.** Wording that states or denies conformance, in any interface language, is flagged under the answer with a note that automated results cannot show conformance. The model is told never to judge conformance and to leave legal questions to the organisation and the people responsible for accessibility or legal matters there.

The answer is shown as text: paragraphs, simple lists and the allowed links. Markup in it is displayed, never run.

## Conversations

A conversation belongs to the person who asked. Nobody else can list, read, continue or delete it, administrators and owners included. Only the questions and the answers are kept, with the model, the tools used, the links offered and the check results; the tools' data is not stored.

Everyone can delete one conversation or all of theirs about a project. Conversations are deleted with the project and with the person's account. A conversation without a new question for longer than **Keep conversations for** (90 days by default, 1 to 3,650) is no longer shown and is removed by the nightly clean-up ([Data retention](retention.md)).

## Limits and usage

Every request to the model is recorded in the AI usage with the person it was made for (`AiUsages.UserId`). **Requests per person per day** limits how many requests one person may make in 24 hours (none by default): a question takes one request, and one more for each round of tools. A question started below the limit is finished; the next is refused with `429` `limitReached`. Viewers may ask questions, since the assistant changes nothing; the limit keeps their use in check.

## In the interface

The panel is on the project page, after the most helpful fixes. It lists the person's conversations, with a button to start a new one and to delete one or all, and the messages of the open conversation as a list. The question field has a label, a hint and examples; Ctrl+Enter (or Cmd+Enter) sends it.

The answer appears as it is written, inside an element marked busy until it is complete. Screen readers are not given every piece: a status message says once that the assistant is reading the data, once that it is writing, and once that the answer is ready. The answer text is not a live region, so it can be read at the person's own pace. Errors (no model, the limit reached, the provider failed) are shown as an alert; the rest of the page keeps working.

## API

| Method | Path | Purpose |
|---|---|---|
| `POST` | `/api/projects/{id}/assistant/questions` | Ask: `{ "question", "conversation", "lang" }`. Answers newline-delimited JSON (below) |
| `GET` | `/api/projects/{id}/assistant/conversations` | Your conversations about the project, newest first |
| `GET` | `/api/projects/{id}/assistant/conversations/{conversationId}` | One of them with its messages |
| `DELETE` | `/api/projects/{id}/assistant/conversations/{conversationId}` | Delete one |
| `DELETE` | `/api/projects/{id}/assistant/conversations` | Delete all of yours about the project |
| `GET`, `PUT` | `/api/ai/assistant` | `{ "keepDays": 90, "dailyRequestsPerUser": null }`; administrators and owners |

`question` is 1 to 2,000 characters; without `conversation` a new one is started; `lang` is an interface language (`en` by default). The answer is a stream of lines:

```json
{"type":"tool","tools":["search_issues"]}
{"type":"text","text":"Two issues fail "}
{"type":"text","text":"1.4.3 …"}
{"type":"done","conversation":{"id":"…","title":"…","createdAt":"…","updatedAt":"…"},"message":{"id":12,"role":"assistant","text":"…","model":"…","tools":["search_issues"],"links":["/issues/42"],"unverifiedNumbers":[],"conformanceClaims":[],"createdAt":"…"}}
```

Text streamed before a `tool` line is what the model wrote before reading data; it is not part of the answer, and the interface clears it when the `tool` line arrives. The `done` message's text is the checked text as stored, which may differ from the streamed pieces where a link was added or removed. Before anything has been streamed, failures answer with a status code: `400` for a missing or long question or an unknown language, `404` for a project or conversation that is not there (or not yours, or past its retention period), `409` `notConfigured` without a model, `429` `limitReached`, `502` `failed` when the provider failed (the reason is in the usage records). A failure after text was streamed ends with `{"type":"error","code":"failed"}`, and nothing is stored.
