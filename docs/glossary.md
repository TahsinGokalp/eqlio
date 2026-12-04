# Glossary

The accessibility terms Eqlio uses in English, Turkish and German. The interface, the rule texts and the rule help pages follow this table; a new translation should add a column here first.

- **Turkish.** No authorised W3C Turkish translation of WCAG exists yet; terms follow common Turkish usage and will be revised when one is published. Where Turkish sources disagree, the term used in Turkish public-sector accessibility guidance wins.
- **German.** Terms follow the authorised German translation of WCAG 2.0 where it has one. Terms it does not cover (screen reader, accessible name, landmark) follow common German usage.
- Only the English text of WCAG is normative.

## Terms

| English | Türkçe | Deutsch | Note |
|---|---|---|---|
| accessibility | erişilebilirlik | Barrierefreiheit | |
| accessible | erişilebilir | barrierefrei | "zugänglich" in "zugänglicher Name" |
| accessible name | erişilebilir ad | zugänglicher Name | The name assistive technology announces. |
| alt text, text alternative | alternatif metin | Alternativtext; Textalternative | German: "Textalternative" for the WCAG concept, "Alternativtext" for the `alt` attribute's text. |
| non-text content | metin dışı içerik | Nicht-Text-Inhalt | |
| assistive technology | yardımcı teknoloji | assistierende Technik | |
| screen reader | ekran okuyucu | Screenreader | |
| braille display | braille ekran | Braillezeile | |
| screen magnifier | ekran büyüteci | Bildschirmlupe | |
| voice control | sesle kontrol | Sprachsteuerung | |
| keyboard | klavye | Tastatur | |
| keyboard focus, focus | klavye odağı, odak | Tastaturfokus, Fokus | |
| focusable | odaklanabilir | fokussierbar | |
| focus order | odak sırası | Fokus-Reihenfolge | |
| tab order | Tab sırası | Tab-Reihenfolge | The order of the Tab key. Not "sekme sırası": "sekme" is the ARIA `tab`. |
| focus indicator | odak göstergesi | Fokusindikator | |
| success criterion | başarı ölçütü | Erfolgskriterium | |
| conformance level, Level A / AA | uyum düzeyi, A / AA düzeyi | Konformitätsstufe, Stufe A / AA | |
| best practice | iyi uygulama | bewährte Praxis | Rules that no success criterion requires. |
| rule | kural | Regel | |
| rule engine | kural motoru | Regel-Engine | |
| check (noun) | denetim | Prüfung | |
| issue | sorun | Problem | |
| element | öğe | Element | |
| attribute | öznitelik | Attribut | |
| `id` value | `id` değeri | ID | Not "kimlik". |
| role | rol | Rolle | |
| state, property | durum, özellik | Zustand, Eigenschaft | ARIA terms. |
| label | etiket | Beschriftung | |
| form field | form alanı | Formularfeld | |
| form element | form öğesi | Formularelement | Any control in a form, not the `<form>` element itself. |
| button | düğme | Schaltfläche | |
| link | bağlantı | Link | |
| link purpose | bağlantı amacı | Linkzweck | |
| heading | başlık | Überschrift | |
| landmark | yer işareti bölgesi | Landmark | |
| list, list item | liste, liste öğesi | Liste, Listenelement | |
| data table | veri tablosu | Datentabelle | |
| header cell | başlık hücresi | Kopfzelle | |
| table caption | tablo başlığı | Tabellenbeschriftung | `<caption>`. A header cell is "başlık hücresi", not "tablo başlığı". |
| frame | çerçeve | Frame | |
| page title | sayfa başlığı | Seitentitel | |
| language of page | sayfanın dili | Sprache der Seite | |
| contrast ratio | kontrast oranı | Kontrastverhältnis | |
| captions | altyazı | Untertitel | |
| audio description | sesli betimleme | Audiodeskription | |
| transcript | metin dökümü | Transkript | |
| keyboard trap | klavye tuzağı | Tastaturfalle | |
| user flow | kullanıcı akışı | Benutzerablauf | A list of declarative steps run in the scan's browser ([user-flows.md](user-flows.md)). |
| sign-in flow | giriş akışı | Anmeldeablauf | The user flow that signs in by the site's form before each scan. |
| journey | gezinti akışı | Nutzungsablauf | A user flow run on request, which scans a page state at each scan step. |
| page state | sayfa durumu | Seitenzustand | A page as a journey's scan step found it, such as a form with an error shown. |
| secret (of a flow) | gizli değer | geheimer Wert | A value such as a password, stored encrypted and never shown again. |
| guided test | yönlendirmeli test | geführter Test | A step-by-step manual check ([guided-tests.md](guided-tests.md)). |
| accessibility statement | erişilebilirlik beyanı | Erklärung zur Barrierefreiheit | Drafted from a completed audit ([statements.md](statements.md)). |
| fully / partially / not compliant | tam / kısmen uyumlu, uyumlu değil | vollständig / teilweise / nicht vereinbar | The compliance status of a statement, as worded in the EU model. |
| disproportionate burden | orantısız yük | unverhältnismäßige Belastung | |
| sign language | işaret dili | Gebärdensprache | |
| bypass blocks, skip link | blokları atlama, içeriğe atlama bağlantısı | Blöcke umgehen, Sprunglink | |
| timing adjustable | zaman ayarlanabilir | Zeiteinteilung anpassbar | |
| target size | hedef boyutu | Zielgröße | |
| zoom | yakınlaştırma | Zoom | |
| reflow | yeniden akış | Umbruch (Reflow) | |
| user agent | kullanıcı aracısı | Benutzeragent | |
| browser | tarayıcı | Browser | |
| programmatically determined | programla belirlenebilir | durch Software bestimmbar | |
| decorative image | süs amaçlı görsel | dekoratives Bild | |
| image | görsel | Bild | |
| viewport | görüntü alanı | Viewport | |
| control (user interface) | kontrol, kontrol öğesi | Bedienelement | Not "check": that is "denetim" / "Prüfung". |
| widget | bileşen | Widget | ARIA widget roles and interface components. |
| checkbox | onay kutusu | Kontrollkästchen | |
| radio button | seçenek düğmesi | Optionsfeld | |
| drop-down list | açılır liste | Auswahlliste | |
| dialog | iletişim kutusu | Dialog | |
| modal dialog | modal iletişim kutusu | modaler Dialog | |
| tab, tab list | sekme, sekme listesi | Tab, Registerkartengruppe | ARIA `tab` role. |
| tooltip | araç ipucu | Tooltip | |
| meter | ölçer | Messanzeige | ARIA `meter` role. |
| progress bar | ilerleme çubuğu | Fortschrittsanzeige | |
| tree grid | ağaç tablo | Tree Grid | |
| description list | tanım listesi | Beschreibungsliste | `<dl>` |
| image map | görsel harita | Imagemap | |
| accessibility tree | erişilebilirlik ağacı | Barrierefreiheitsbaum | |
| switch device | anahtar cihazı | Schaltersteuerung | An input device with one or a few buttons. |
| deprecated | kullanımdan kaldırılmış | veraltet | |
| script | betik | Skript | |

## Words to avoid

The tests (`web/src/rules/glossary.test.ts`) fail when the Turkish or German rule texts or help pages use one of these outside code. Each pattern is a regular expression, matched without regard to case.

| Language | Avoid | Use instead |
|---|---|---|
| tr | `başarı kriter` | başarı ölçütü |
| tr | `metin alternatif` | alternatif metin |
| tr | `\balt metin` | alternatif metin |
| tr | `\beleman` | öğe |
| tr | `\bbuton` | düğme |
| tr | `(?<!öz)nitelik` | öznitelik |
| tr | `\blink` | bağlantı |
| tr | `seviye` | düzey |
| tr | `destekleyici teknoloji` | yardımcı teknoloji |
| tr | `erişilebilir isim` | erişilebilir ad |
| tr | `uyumluluk` | uyum |
| de | `Bildschirmlese` | Screenreader |
| de | `Hilfstechnolog` | assistierende Technik |
| de | `assistive Technolog` | assistierende Technik |
| de | `<form>-Element` | Formularelement |
| de | `(?<![-\w])Button` | Schaltfläche (role names such as `ARIA-button` are fine) |
| de | `Verknüpfung` | Link |

## The rule engine's German texts

The German rule names and descriptions come from the rule engine's own German translation. Where a text there conflicts with this glossary, Eqlio shows its own wording instead (`web/src/rules/locales/de.json`) and leaves the engine's file unchanged. The differences:

- `<form>-Element` is used for any form control; Eqlio says "Formularelement".
- "Bildschirmlesegerät" and "Hilfstechnologien" are used next to "Screenreader"; Eqlio says "Screenreader" and "assistierende Technik".
- The rule `aria-tab-name` has no German text; Eqlio adds one.
