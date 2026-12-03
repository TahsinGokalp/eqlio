## What and why

<!-- What the change does and the problem it solves. Link the issue, for example "Closes #12". -->

## How it was tested

<!-- Tests added or run, and anything checked by hand. -->

## Checklist

- [ ] The pull request is against `develop` and covers one topic.
- [ ] Tests cover the change, and the continuous integration checks pass.
- [ ] Documentation in `docs/` is updated if behaviour, settings or the API changed; migrations that rewrite data are listed in the migration notes.
- [ ] User-visible changes are listed under `Unreleased` in `CHANGELOG.md`.
- [ ] New interface text is added in English, Turkish and German and follows the glossary.
- [ ] No wording promises conformance ("fully compliant", "automatic compliance").
- [ ] No secrets, passwords, tokens or keys are committed.

## Accessibility

For changes to the interface, the reports or the visitor toolbar (otherwise write "No interface change"):

- [ ] Everything works with the keyboard alone, in a sensible order, with a visible focus indicator.
- [ ] Every control has an accessible name; form fields have labels, and hints and errors are linked to them.
- [ ] Text and controls meet the contrast requirements in the light and the dark theme.
- [ ] The page works at 320 px width and at 200 % zoom without sideways scrolling.
- [ ] Status messages and changes of content are announced to screen readers where needed.
- [ ] `npm --prefix web test` passes, and `npm run check:browser` in `web` passes for visual changes.
- [ ] Tried with a screen reader (name it): 
