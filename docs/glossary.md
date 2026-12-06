# Glossary

The accessibility terms Eqlio uses in English, Turkish, German, French and Spanish. The interface, the rule texts and the rule help pages follow this table; a new translation should add a column here first.

- **Turkish.** No authorised W3C Turkish translation of WCAG exists yet; terms follow common Turkish usage and will be revised when one is published. Where Turkish sources disagree, the term used in Turkish public-sector accessibility guidance wins.
- **German.** Terms follow the authorised German translation of WCAG 2.0 where it has one. Terms it does not cover (screen reader, accessible name, landmark) follow common German usage.
- **French.** Terms follow the W3C authorised French translation of WCAG 2.1 and the wording of the RGAA (the French accessibility audit method), which French accessibility auditors know. Where the two differ, the RGAA wins for words used in daily audit work ("alternative textuelle", "titre", "image réactive"); this is noted in the table.
- **Spanish.** Terms follow the W3C candidate authorised Spanish translation of WCAG 2.0, the only Spanish translation of WCAG the W3C lists; the names of later success criteria are Eqlio's own. The language is neutral Spanish that reads the same in Spain and Latin America: buttons use the infinitive ("Guardar"), sentences address the reader as "usted", and regional words are avoided ("equipo", not "ordenador" or "computadora"; "archivo", not "fichero"; "video").
- Only the English text of WCAG is normative.

## Terms

| English | Türkçe | Deutsch | Français | Español | Note |
|---|---|---|---|---|---|
| accessibility | erişilebilirlik | Barrierefreiheit | accessibilité | accesibilidad | |
| accessible | erişilebilir | barrierefrei | accessible | accesible | "zugänglich" in "zugänglicher Name" |
| accessible name | erişilebilir ad | zugänglicher Name | nom accessible | nombre accesible | The name assistive technology announces. |
| alt text, text alternative | alternatif metin | Alternativtext; Textalternative | alternative textuelle | alternativa textual; texto alternativo | German: "Textalternative" for the WCAG concept, "Alternativtext" for the `alt` attribute's text. French: "alternative textuelle" as in the RGAA; the W3C French WCAG says "équivalent textuel" for the WCAG concept. Spanish: "alternativa textual" for the WCAG concept, "texto alternativo" for the `alt` attribute's text. |
| non-text content | metin dışı içerik | Nicht-Text-Inhalt | contenu non textuel | contenido no textual | |
| assistive technology | yardımcı teknoloji | assistierende Technik | technologie d'assistance | tecnología de apoyo | Spanish: as in the W3C Spanish WCAG 2.0. |
| screen reader | ekran okuyucu | Screenreader | lecteur d'écran | lector de pantalla | |
| braille display | braille ekran | Braillezeile | afficheur braille | línea braille | |
| screen magnifier | ekran büyüteci | Bildschirmlupe | loupe d'écran | magnificador de pantalla | |
| voice control | sesle kontrol | Sprachsteuerung | commande vocale | control por voz | |
| keyboard | klavye | Tastatur | clavier | teclado | |
| keyboard focus, focus | klavye odağı, odak | Tastaturfokus, Fokus | focus clavier, focus | foco del teclado, foco | |
| focusable | odaklanabilir | fokussierbar | focalisable | enfocable | French: "focalisable" or "pouvant recevoir le focus". Spanish: "enfocable" or "que puede recibir el foco". |
| focus order | odak sırası | Fokus-Reihenfolge | ordre de focus | orden del foco | |
| tab order | Tab sırası | Tab-Reihenfolge | ordre de tabulation | orden de tabulación | The order of the Tab key. Not "sekme sırası": "sekme" is the ARIA `tab`. |
| focus indicator | odak göstergesi | Fokusindikator | indicateur de focus | indicador de foco | |
| success criterion | başarı ölçütü | Erfolgskriterium | critère de succès | criterio de conformidad | Spanish: as in the W3C Spanish WCAG 2.0; not "criterio de éxito". |
| conformance level, Level A / AA | uyum düzeyi, A / AA düzeyi | Konformitätsstufe, Stufe A / AA | niveau de conformité, niveau A / AA | nivel de conformidad, nivel A / AA | |
| best practice | iyi uygulama | bewährte Praxis | bonne pratique | buena práctica | Rules that no success criterion requires. |
| rule | kural | Regel | règle | regla | |
| rule engine | kural motoru | Regel-Engine | moteur de règles | motor de reglas | |
| check (noun) | denetim | Prüfung | vérification | comprobación | |
| issue | sorun | Problem | problème | problema | |
| element | öğe | Element | élément | elemento | |
| attribute | öznitelik | Attribut | attribut | atributo | |
| `id` value | `id` değeri | ID | valeur `id` | valor `id` | Not "kimlik". |
| role | rol | Rolle | rôle | rol | Spanish: "rol" for ARIA roles; the W3C Spanish WCAG says "función" in "Nombre, función, valor". |
| state, property | durum, özellik | Zustand, Eigenschaft | état, propriété | estado, propiedad | ARIA terms. |
| label | etiket | Beschriftung | étiquette | etiqueta | |
| form field | form alanı | Formularfeld | champ de formulaire | campo de formulario | |
| form element | form öğesi | Formularelement | élément de formulaire | elemento de formulario | Any control in a form, not the `<form>` element itself. |
| button | düğme | Schaltfläche | bouton | botón | |
| link | bağlantı | Link | lien | enlace | |
| link purpose | bağlantı amacı | Linkzweck | fonction du lien | propósito del enlace | |
| heading | başlık | Überschrift | titre | encabezado | French: "titre" as in the RGAA (the W3C French WCAG says "en-tête"); a page title is "titre de page". Spanish: "encabezado" as in the W3C Spanish WCAG; a page title is "título de la página". |
| landmark | yer işareti bölgesi | Landmark | région (landmark) | región (landmark) | French: "région" in text, "landmark" in brackets where the ARIA term helps. Spanish: "región" in text, "landmark" in brackets where the ARIA term helps. |
| list, list item | liste, liste öğesi | Liste, Listenelement | liste, élément de liste | lista, elemento de lista | |
| data table | veri tablosu | Datentabelle | tableau de données | tabla de datos | |
| header cell | başlık hücresi | Kopfzelle | cellule d'en-tête | celda de encabezado | |
| table caption | tablo başlığı | Tabellenbeschriftung | titre de tableau | título de la tabla | `<caption>`. A header cell is "başlık hücresi", not "tablo başlığı". |
| frame | çerçeve | Frame | cadre | marco | |
| page title | sayfa başlığı | Seitentitel | titre de page | título de la página | |
| language of page | sayfanın dili | Sprache der Seite | langue de la page | idioma de la página | |
| contrast ratio | kontrast oranı | Kontrastverhältnis | rapport de contraste | relación de contraste | |
| captions | altyazı | Untertitel | sous-titres | subtítulos | |
| audio description | sesli betimleme | Audiodeskription | audiodescription | audiodescripción | |
| transcript | metin dökümü | Transkript | transcription | transcripción | |
| keyboard trap | klavye tuzağı | Tastaturfalle | piège au clavier | trampa de teclado | |
| user flow | kullanıcı akışı | Benutzerablauf | scénario utilisateur | flujo de usuario | A list of declarative steps run in the scan's browser ([user-flows.md](user-flows.md)). |
| sign-in flow | giriş akışı | Anmeldeablauf | scénario de connexion | flujo de inicio de sesión | The user flow that signs in by the site's form before each scan. |
| journey | gezinti akışı | Nutzungsablauf | parcours | recorrido | A user flow run on request, which scans a page state at each scan step. |
| page state | sayfa durumu | Seitenzustand | état de page | estado de página | A page as a journey's scan step found it, such as a form with an error shown. |
| secret (of a flow) | gizli değer | geheimer Wert | valeur secrète | valor secreto | A value such as a password, stored encrypted and never shown again. |
| guided test | yönlendirmeli test | geführter Test | test guidé | prueba guiada | A step-by-step manual check ([guided-tests.md](guided-tests.md)). |
| accessibility statement | erişilebilirlik beyanı | Erklärung zur Barrierefreiheit | déclaration d'accessibilité | declaración de accesibilidad | Drafted from a completed audit ([statements.md](statements.md)). |
| fully / partially / not compliant | tam / kısmen uyumlu, uyumlu değil | vollständig / teilweise / nicht vereinbar | totalement / partiellement conforme, non conforme | plenamente / parcialmente conforme, no conforme | The compliance status of a statement, as worded in the EU model. |
| disproportionate burden | orantısız yük | unverhältnismäßige Belastung | charge disproportionnée | carga desproporcionada | |
| sign language | işaret dili | Gebärdensprache | langue des signes | lengua de señas | Spanish: "lengua de señas" is understood everywhere; Spain also says "lengua de signos". |
| bypass blocks, skip link | blokları atlama, içeriğe atlama bağlantısı | Blöcke umgehen, Sprunglink | contourner des blocs, lien d'évitement | evitar bloques, enlace para saltar al contenido | |
| timing adjustable | zaman ayarlanabilir | Zeiteinteilung anpassbar | réglage du délai | tiempo ajustable | |
| target size | hedef boyutu | Zielgröße | taille de la cible | tamaño del objetivo | |
| zoom | yakınlaştırma | Zoom | zoom | zoom | |
| reflow | yeniden akış | Umbruch (Reflow) | redistribution | reajuste del contenido (reflow) | |
| user agent | kullanıcı aracısı | Benutzeragent | agent utilisateur | agente de usuario | |
| browser | tarayıcı | Browser | navigateur | navegador | |
| programmatically determined | programla belirlenebilir | durch Software bestimmbar | déterminé par un programme informatique | determinado por software | |
| decorative image | süs amaçlı görsel | dekoratives Bild | image de décoration | imagen decorativa | |
| image | görsel | Bild | image | imagen | |
| viewport | görüntü alanı | Viewport | fenêtre d'affichage | ventana gráfica | |
| control (user interface) | kontrol, kontrol öğesi | Bedienelement | composant d'interface | control, componente de interfaz de usuario | Not "check": that is "denetim" / "Prüfung". French: "composant d'interface" as in the W3C French WCAG. |
| widget | bileşen | Widget | composant | componente | ARIA widget roles and interface components. |
| checkbox | onay kutusu | Kontrollkästchen | case à cocher | casilla de verificación | |
| radio button | seçenek düğmesi | Optionsfeld | bouton radio | botón de opción | |
| drop-down list | açılır liste | Auswahlliste | liste déroulante | lista desplegable | |
| dialog | iletişim kutusu | Dialog | boîte de dialogue | cuadro de diálogo | |
| modal dialog | modal iletişim kutusu | modaler Dialog | boîte de dialogue modale | cuadro de diálogo modal | |
| tab, tab list | sekme, sekme listesi | Tab, Registerkartengruppe | onglet, liste d'onglets | pestaña, lista de pestañas | ARIA `tab` role. |
| tooltip | araç ipucu | Tooltip | infobulle | información sobre herramientas | |
| meter | ölçer | Messanzeige | jauge | medidor | ARIA `meter` role. |
| progress bar | ilerleme çubuğu | Fortschrittsanzeige | barre de progression | barra de progreso | |
| tree grid | ağaç tablo | Tree Grid | grille arborescente | cuadrícula de árbol | |
| description list | tanım listesi | Beschreibungsliste | liste de description | lista de descripciones | `<dl>` |
| image map | görsel harita | Imagemap | image réactive | mapa de imagen | French: "image réactive" as in the RGAA. |
| accessibility tree | erişilebilirlik ağacı | Barrierefreiheitsbaum | arbre d'accessibilité | árbol de accesibilidad | |
| switch device | anahtar cihazı | Schaltersteuerung | contacteur | pulsador | An input device with one or a few buttons. |
| deprecated | kullanımdan kaldırılmış | veraltet | obsolète | obsoleto | |
| script | betik | Skript | script | script | |

## Words to avoid

The tests (`web/src/rules/glossary.test.ts`) fail when the Turkish, German, French or Spanish rule texts or help pages use one of these outside code. Each pattern is a regular expression, matched without regard to case.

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
| es | `criterios? de éxito` | criterio de conformidad |
| es | `tecnologías? de asistencia` | tecnología de apoyo |
| es | `tecnologías? asistivas?` | tecnología de apoyo |
| es | `\bhipervínculo` | enlace |
| es | `\bordenador` | equipo, dispositivo |
| es | `\bcomputadora` | equipo, dispositivo |
| es | `\bfichero` | archivo |
| es | `\bvosotros` | usted |
| es | `\bdeprecad` | obsoleto |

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

## The rule engine's Spanish texts

The Spanish rule names and descriptions come from the rule engine's own Spanish translation, with Eqlio's wording in `web/src/rules/locales/es.json` where it conflicts with this glossary, reads badly or a rule is missing. The engine's Spanish file is older than its English texts, so Eqlio replaces most of it. The differences:

- Every description starts with "Garantiza que" ("guarantees that"), which reads as a promise; Eqlio says "Comprueba que" ("checks that").
- "punto de referencia" is used for landmarks; Eqlio says "región (landmark)", or "región" where the role name follows.
- English terms are left in quotes ('ARIA roles', 'ARIA input fields', 'Input buttons', 'image buttons', 'IDs', 'labels', 'inline', 'scroll', 'skip', 'CSS Media queries'); Eqlio writes them in Spanish ("roles ARIA", "campos de entrada ARIA", "botones de entrada", "botones de imagen", "valores id", "etiquetas", "consultas de medios CSS", "enlace para saltar al contenido").
- "texto discernible" is used for buttons, links and headings; Eqlio says "texto perceptible".
- "zum" is used; Eqlio says "zoom". "admitir el foco" is used; Eqlio says "enfocable". "ratio" is used for the contrast ratio; Eqlio says "relación de contraste".
- Some names are statements ("Los 'ARIA input fields' tienen un nombre accesible") rather than requirements, or say "must" where the English says "should"; Eqlio writes them as requirements with the English text's strength.
- Some texts no longer match the English: `frame-title` asks for a `title` attribute instead of an accessible name, `hidden-content` says hidden content cannot be analyzed, the name and description of `landmark-unique` are swapped, and `definition-list` leaves out `<div>`; Eqlio follows the English.
- The rules `aria-braille-equivalent`, `aria-command-name`, `aria-conditional-attr`, `aria-deprecated-role`, `aria-dialog-name`, `aria-meter-name`, `aria-progressbar-name`, `aria-prohibited-attr`, `aria-roledescription`, `aria-tab-name`, `aria-text`, `aria-tooltip-name`, `aria-treeitem-name`, `empty-table-header`, `frame-focusable-content`, `identical-links-same-purpose`, `landmark-no-duplicate-main`, `meta-refresh-no-exceptions`, `nested-interactive`, `no-autoplay-audio`, `presentation-role-conflict`, `select-name`, `summary-name`, `svg-img-alt` and `target-size` have no Spanish text; Eqlio adds one.
