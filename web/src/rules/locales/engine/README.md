# The rule engine's translations

`de.json`, `fr.json`, `es.json`, `it.json`, `nl.json` and `pl.json` are unchanged copies of the files of the same name in `axe-core/locales`, and `pt.json` is an unchanged copy of `axe-core/locales/pt_PT.json` (European Portuguese), from the `axe-core` package (Mozilla Public License 2.0, <https://github.com/dequelabs/axe-core>). They are kept here so the web interface and the reports read the same files: the reports are built by the .NET worker, which has no `node_modules`. Eqlio's own corrections are in the files of the same name one folder up (`../de.json` …), never in these files.

`web/src/rules/ruleText.test.ts` fails when a copy differs from the installed package's file. After an engine upgrade, copy the files again:

```sh
for language in de fr es it nl pl; do
  cp web/node_modules/axe-core/locales/$language.json web/src/rules/locales/engine/$language.json
done
cp web/node_modules/axe-core/locales/pt_PT.json web/src/rules/locales/engine/pt.json
```
