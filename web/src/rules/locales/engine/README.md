# The rule engine's German, French and Spanish texts

`de.json`, `fr.json` and `es.json` are unchanged copies of `axe-core/locales/de.json`, `axe-core/locales/fr.json` and `axe-core/locales/es.json` from the `axe-core` package (Mozilla Public License 2.0, <https://github.com/dequelabs/axe-core>). They are kept here so the web interface and the reports read the same files: the reports are built by the .NET worker, which has no `node_modules`. Eqlio's own corrections are in `../de.json`, `../fr.json` and `../es.json`, never in these files.

`web/src/rules/ruleText.test.ts` fails when a copy differs from the installed package's file. After an engine upgrade, copy the files again:

```sh
cp web/node_modules/axe-core/locales/de.json web/src/rules/locales/engine/de.json
cp web/node_modules/axe-core/locales/fr.json web/src/rules/locales/engine/fr.json
cp web/node_modules/axe-core/locales/es.json web/src/rules/locales/engine/es.json
```
