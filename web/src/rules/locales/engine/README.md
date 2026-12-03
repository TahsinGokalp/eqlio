# The rule engine's German texts

`de.json` is an unchanged copy of `axe-core/locales/de.json` from the `axe-core` package (Mozilla Public License 2.0, <https://github.com/dequelabs/axe-core>). It is kept here so the web interface and the reports read the same file: the reports are built by the .NET worker, which has no `node_modules`. Eqlio's own corrections are in `../de.json`, never in this file.

`web/src/rules/ruleText.test.ts` fails when this copy differs from the installed package's file. After an engine upgrade, copy the file again:

```sh
cp web/node_modules/axe-core/locales/de.json web/src/rules/locales/engine/de.json
```
