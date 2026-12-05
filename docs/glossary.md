# Glossary

The accessibility terms Eqlio uses in English, Turkish, German and French. The interface, the rule texts and the rule help pages follow this table; a new translation should add a column here first.

- **Turkish.** No authorised W3C Turkish translation of WCAG exists yet; terms follow common Turkish usage and will be revised when one is published. Where Turkish sources disagree, the term used in Turkish public-sector accessibility guidance wins.
- **German.** Terms follow the authorised German translation of WCAG 2.0 where it has one. Terms it does not cover (screen reader, accessible name, landmark) follow common German usage.
- **French.** Terms follow the W3C authorised French translation of WCAG 2.1 and the wording of the RGAA (the French accessibility audit method), which French accessibility auditors know. Where the two differ, the RGAA wins for words used in daily audit work ("alternative textuelle", "titre", "image réactive"); this is noted in the table.
- Only the English text of WCAG is normative.

## Terms

| English | Türkçe | Deutsch | Français | Note |
|---|---|---|---|---|
| accessibility | erişilebilirlik | Barrierefreiheit | accessibilité | |
| accessible | erişilebilir | barrierefrei | accessible | "zugänglich" in "zugänglicher Name" |
| accessible name | erişilebilir ad | zugänglicher Name | nom accessible | The name assistive technology announces. |
| alt text, text alternative | alternatif metin | Alternativtext; Textalternative | alternative textuelle | German: "Textalternative" for the WCAG concept, "Alternativtext" for the `alt` attribute's text. French: "alternative textuelle" as in the RGAA; the W3C French WCAG says "équivalent textuel" for the WCAG concept. |
| non-text content | metin dışı içerik | Nicht-Text-Inhalt | contenu non textuel | |
| assistive technology | yardımcı teknoloji | assistierende Technik | technologie d'assistance | |
| screen reader | ekran okuyucu | Screenreader | lecteur d'écran | |
| braille display | braille ekran | Braillezeile | afficheur braille | |
| screen magnifier | ekran büyüteci | Bildschirmlupe | loupe d'écran | |
| voice control | sesle kontrol | Sprachsteuerung | commande vocale | |
| keyboard | klavye | Tastatur | clavier | |
| keyboard focus, focus | klavye odağı, odak | Tastaturfokus, Fokus | focus clavier, focus | |
| focusable | odaklanabilir | fokussierbar | focalisable | French: "focalisable" or "pouvant recevoir le focus". |
| focus order | odak sırası | Fokus-Reihenfolge | ordre de focus | |
| tab order | Tab sırası | Tab-Reihenfolge | ordre de tabulation | The order of the Tab key. Not "sekme sırası": "sekme" is the ARIA `tab`. |
| focus indicator | odak göstergesi | Fokusindikator | indicateur de focus | |
| success criterion | başarı ölçütü | Erfolgskriterium | critère de succès | |
| conformance level, Level A / AA | uyum düzeyi, A / AA düzeyi | Konformitätsstufe, Stufe A / AA | niveau de conformité, niveau A / AA | |
| best practice | iyi uygulama | bewährte Praxis | bonne pratique | Rules that no success criterion requires. |
| rule | kural | Regel | règle | |
| rule engine | kural motoru | Regel-Engine | moteur de règles | |
| check (noun) | denetim | Prüfung | vérification | |
| issue | sorun | Problem | problème | |
| element | öğe | Element | élément | |
| attribute | öznitelik | Attribut | attribut | |
| `id` value | `id` değeri | ID | valeur `id` | Not "kimlik". |
| role | rol | Rolle | rôle | |
| state, property | durum, özellik | Zustand, Eigenschaft | état, propriété | ARIA terms. |
| label | etiket | Beschriftung | étiquette | |
| form field | form alanı | Formularfeld | champ de formulaire | |
| form element | form öğesi | Formularelement | élément de formulaire | Any control in a form, not the `<form>` element itself. |
| button | düğme | Schaltfläche | bouton | |
| link | bağlantı | Link | lien | |
| link purpose | bağlantı amacı | Linkzweck | fonction du lien | |
| heading | başlık | Überschrift | titre | French: "titre" as in the RGAA (the W3C French WCAG says "en-tête"); a page title is "titre de page". |
| landmark | yer işareti bölgesi | Landmark | région (landmark) | French: "région" in text, "landmark" in brackets where the ARIA term helps. |
| list, list item | liste, liste öğesi | Liste, Listenelement | liste, élément de liste | |
| data table | veri tablosu | Datentabelle | tableau de données | |
| header cell | başlık hücresi | Kopfzelle | cellule d'en-tête | |
| table caption | tablo başlığı | Tabellenbeschriftung | titre de tableau | `<caption>`. A header cell is "başlık hücresi", not "tablo başlığı". |
| frame | çerçeve | Frame | cadre | |
| page title | sayfa başlığı | Seitentitel | titre de page | |
| language of page | sayfanın dili | Sprache der Seite | langue de la page | |
| contrast ratio | kontrast oranı | Kontrastverhältnis | rapport de contraste | |
| captions | altyazı | Untertitel | sous-titres | |
| audio description | sesli betimleme | Audiodeskription | audiodescription | |
| transcript | metin dökümü | Transkript | transcription | |
| keyboard trap | klavye tuzağı | Tastaturfalle | piège au clavier | |
| user flow | kullanıcı akışı | Benutzerablauf | scénario utilisateur | A list of declarative steps run in the scan's browser ([user-flows.md](user-flows.md)). |
| sign-in flow | giriş akışı | Anmeldeablauf | scénario de connexion | The user flow that signs in by the site's form before each scan. |
| journey | gezinti akışı | Nutzungsablauf | parcours | A user flow run on request, which scans a page state at each scan step. |
| page state | sayfa durumu | Seitenzustand | état de page | A page as a journey's scan step found it, such as a form with an error shown. |
| secret (of a flow) | gizli değer | geheimer Wert | valeur secrète | A value such as a password, stored encrypted and never shown again. |
| guided test | yönlendirmeli test | geführter Test | test guidé | A step-by-step manual check ([guided-tests.md](guided-tests.md)). |
| accessibility statement | erişilebilirlik beyanı | Erklärung zur Barrierefreiheit | déclaration d'accessibilité | Drafted from a completed audit ([statements.md](statements.md)). |
| fully / partially / not compliant | tam / kısmen uyumlu, uyumlu değil | vollständig / teilweise / nicht vereinbar | totalement / partiellement conforme, non conforme | The compliance status of a statement, as worded in the EU model. |
| disproportionate burden | orantısız yük | unverhältnismäßige Belastung | charge disproportionnée | |
| sign language | işaret dili | Gebärdensprache | langue des signes | |
| bypass blocks, skip link | blokları atlama, içeriğe atlama bağlantısı | Blöcke umgehen, Sprunglink | contourner des blocs, lien d'évitement | |
| timing adjustable | zaman ayarlanabilir | Zeiteinteilung anpassbar | réglage du délai | |
| target size | hedef boyutu | Zielgröße | taille de la cible | |
| zoom | yakınlaştırma | Zoom | zoom | |
| reflow | yeniden akış | Umbruch (Reflow) | redistribution | |
| user agent | kullanıcı aracısı | Benutzeragent | agent utilisateur | |
| browser | tarayıcı | Browser | navigateur | |
| programmatically determined | programla belirlenebilir | durch Software bestimmbar | déterminé par un programme informatique | |
| decorative image | süs amaçlı görsel | dekoratives Bild | image de décoration | |
| image | görsel | Bild | image | |
| viewport | görüntü alanı | Viewport | fenêtre d'affichage | |
| control (user interface) | kontrol, kontrol öğesi | Bedienelement | composant d'interface | Not "check": that is "denetim" / "Prüfung". French: "composant d'interface" as in the W3C French WCAG. |
| widget | bileşen | Widget | composant | ARIA widget roles and interface components. |
| checkbox | onay kutusu | Kontrollkästchen | case à cocher | |
| radio button | seçenek düğmesi | Optionsfeld | bouton radio | |
| drop-down list | açılır liste | Auswahlliste | liste déroulante | |
| dialog | iletişim kutusu | Dialog | boîte de dialogue | |
| modal dialog | modal iletişim kutusu | modaler Dialog | boîte de dialogue modale | |
| tab, tab list | sekme, sekme listesi | Tab, Registerkartengruppe | onglet, liste d'onglets | ARIA `tab` role. |
| tooltip | araç ipucu | Tooltip | infobulle | |
| meter | ölçer | Messanzeige | jauge | ARIA `meter` role. |
| progress bar | ilerleme çubuğu | Fortschrittsanzeige | barre de progression | |
| tree grid | ağaç tablo | Tree Grid | grille arborescente | |
| description list | tanım listesi | Beschreibungsliste | liste de description | `<dl>` |
| image map | görsel harita | Imagemap | image réactive | French: "image réactive" as in the RGAA. |
| accessibility tree | erişilebilirlik ağacı | Barrierefreiheitsbaum | arbre d'accessibilité | |
| switch device | anahtar cihazı | Schaltersteuerung | contacteur | An input device with one or a few buttons. |
| deprecated | kullanımdan kaldırılmış | veraltet | obsolète | |
| script | betik | Skript | script | |

## Words to avoid

The tests (`web/src/rules/glossary.test.ts`) fail when the Turkish, German or French rule texts or help pages use one of these outside code. Each pattern is a regular expression, matched without regard to case.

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
| fr | `critères? de réussite` | critère de succès |
| fr | `technologies? d.aide` | technologie d'assistance |
| fr | `aides? techniques?` | technologie d'assistance |
| fr | `lecteurs? vocal` | lecteur d'écran |
| fr | `synthèse vocale d.écran` | lecteur d'écran |
| fr | `\bhyperlien` | lien |

## The rule engine's German texts

The German rule names and descriptions come from the rule engine's own German translation. Where a text there conflicts with this glossary, Eqlio shows its own wording instead (`web/src/rules/locales/de.json`) and leaves the engine's file unchanged. The differences:

- `<form>-Element` is used for any form control; Eqlio says "Formularelement".
- "Bildschirmlesegerät" and "Hilfstechnologien" are used next to "Screenreader"; Eqlio says "Screenreader" and "assistierende Technik".
- The rule `aria-tab-name` has no German text; Eqlio adds one.

## The rule engine's French texts

The French rule names and descriptions come from the rule engine's own French translation, with Eqlio's wording in `web/src/rules/locales/fr.json` where it conflicts with this glossary or a rule is missing. The differences:

- "intitulé accessible" and "libellé accessible" are used next to "nom accessible"; Eqlio says "nom accessible".
- "déprécié" is used for deprecated elements; Eqlio says "obsolète".
- Some names are statements ("Les champs de formulaire ARIA ont un intitulé accessible") rather than requirements; Eqlio writes them as requirements, like the other rules.
- The rules `aria-braille-equivalent`, `aria-conditional-attr`, `aria-deprecated-role`, `aria-prohibited-attr`, `aria-tab-name` and `summary-name` have no French text; Eqlio adds one.
