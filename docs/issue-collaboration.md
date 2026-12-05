# Assigning issues and comments

People work on issues together on the issue page: who has an issue, what was said about it, and everything that happened to it.

## Assigning

- An issue can be assigned to one person: a member, administrator or owner whose account is active. Viewers can see who has an issue but are not given issues and cannot assign them.
- Assign one issue on its page, or tick several in the issue list and choose **Assign the selected issues to**. The API also takes an assignee for every issue the list's filters match (`POST …/issues/status` with `assignee`).
- The issue list filters by assignee: anyone, **Me**, **Nobody** or a person (`assignee=me`, `none` or a user's id in the API).
- When an account is disabled or deleted, the issues assigned to it become unassigned, and each issue's activity says so. Enabling the account again does not give them back.

## Comments

- Members and above comment on an issue. A comment is plain text of up to 5000 characters: it is stored as written and always shown as text, so markup in it is never run or drawn. Web addresses (`http` and `https` only) become links that open in a new tab.
- The author changes or deletes their own comments; administrators and owners can change or delete anyone's. A changed comment shows when it was edited. Deleting cannot be undone.
- To mention someone, write `@` followed by their e-mail address, for example `@name@example.org`.

## Activity

Status changes, review decisions, note changes, assignments and comments are listed together on the issue page, oldest first, with who made each and when. The latest 200 entries are shown.

## E-mails

When a mail server is set up ([alerts.md](alerts.md)), Eqlio sends an e-mail to a person when an issue is assigned to them by someone else, and when a comment mentions them (an edit only tells the people it adds). Nobody gets an e-mail for their own action. Each user can turn these e-mails off, and choose their language, under **Notifications** in the account menu (`GET`/`PUT /api/account/notifications`). The e-mails are sent by the API's background jobs on the `alerts` queue; text people entered is encoded, never sent as markup.
