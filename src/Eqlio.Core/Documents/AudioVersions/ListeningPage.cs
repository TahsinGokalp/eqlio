using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Eqlio.Core.Localization;

namespace Eqlio.Core.Documents.AudioVersions;

/// <summary>Where the listening page gets its audio: the browser's own voices, files on the installation, or files in the page.</summary>
public abstract record ListeningAudio
{
    /// <summary>Read by the browser's speech synthesis; nothing is made on the server.</summary>
    public sealed record Browser : ListeningAudio;

    /// <summary>One file per reading unit at <c>BasePath + index + Suffix</c>.</summary>
    public sealed record Files(string BasePath, string? Suffix, string? Voice) : ListeningAudio;

    /// <summary>One <c>data:</c> address per reading unit, for a page that works on its own.</summary>
    public sealed record Embedded(IReadOnlyList<string> DataUrls, string? Voice) : ListeningAudio;
}

/// <summary>
/// The listening page of an audio version: one self-contained HTML file with inline styles and one inline script, the
/// whole text with its sections, and a player that reads it a sentence at a time (play and pause, speed, previous and
/// next sentence or section) and highlights the sentence being read. The same file is shown in the interface, opened
/// by a shared link and exported. Without a script or without speech synthesis the text is all there.
/// </summary>
public static class ListeningPage
{
    /// <summary>The page's policy: its own script (by hash), inline styles and the audio files; nothing else loads.</summary>
    public static string ContentSecurityPolicy { get; } =
        $"default-src 'none'; script-src '{ScriptHash()}'; style-src 'unsafe-inline'; media-src 'self' data:; img-src data:; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

    private static string ScriptHash() => "sha256-" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Script)));

    /// <summary>The language of the page's own texts: the version's language when the interface has it, English otherwise.</summary>
    public static string InterfaceLanguage(string language) => InterfaceLanguages.OrDefault(Languages.Primary(language));

    public static string Render(AudioVersion version, ListeningAudio audio)
    {
        var ui = InterfaceLanguage(version.Language);
        var texts = Texts[ui];
        var units = Sentences.Of(version.Sections);
        var sections = version.Sections;
        var html = new StringBuilder();
        string E(string text) => WebUtility.HtmlEncode(text);

        html.Append($"<!doctype html><html lang=\"{E(ui)}\"><head><meta charset=\"utf-8\">");
        html.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        html.Append($"<meta http-equiv=\"Content-Security-Policy\" content=\"{E(ContentSecurityPolicy.Replace("; frame-ancestors 'none'", string.Empty, StringComparison.Ordinal))}\">");
        html.Append("<meta name=\"robots\" content=\"noindex\">");
        html.Append($"<title>{E(version.Title)} – {E(texts["kind"])}</title><style>{Style}</style></head><body>");
        html.Append($"<a class=\"skip\" href=\"#text\">{E(texts["skip"])}</a>");

        html.Append("<header>");
        html.Append($"<p class=\"kind\">{E(texts["kind"])}</p><h1>{E(version.Title)}</h1>");
        html.Append($"<p class=\"note\">{E(texts["notice"])}</p>");
        if (!version.Confirmed)
        {
            html.Append($"<p class=\"warning\" data-testid=\"unconfirmed\">{E(texts["unconfirmed"])}</p>");
        }

        html.Append("</header>");

        html.Append("<section class=\"player\" id=\"player\" aria-labelledby=\"player-heading\">");
        html.Append($"<h2 id=\"player-heading\">{E(texts["player"])}</h2>");
        html.Append($"<div class=\"controls\" role=\"group\" aria-label=\"{E(texts["controls"])}\">");
        html.Append($"<button type=\"button\" id=\"previous-section\" disabled>{E(texts["previousSection"])}</button>");
        html.Append($"<button type=\"button\" id=\"previous\" disabled>{E(texts["previous"])}</button>");
        html.Append($"<button type=\"button\" id=\"play\" class=\"primary\" disabled>{E(texts["play"])}</button>");
        html.Append($"<button type=\"button\" id=\"next\" disabled>{E(texts["next"])}</button>");
        html.Append($"<button type=\"button\" id=\"next-section\" disabled>{E(texts["nextSection"])}</button>");
        html.Append("</div><div class=\"settings\">");
        html.Append($"<p><label for=\"rate\">{E(texts["speed"])}</label> <select id=\"rate\">");
        foreach (var rate in new[] { 0.5, 0.75, 1, 1.25, 1.5, 1.75, 2 })
        {
            var value = rate.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var label = rate.ToString("0.##", InterfaceLanguages.Culture(ui)) + "×";
            html.Append($"<option value=\"{value}\"{(rate == 1 ? " selected" : string.Empty)}>{E(label)}</option>");
        }

        html.Append("</select></p>");
        if (audio is ListeningAudio.Browser)
        {
            html.Append($"<p id=\"voice-field\" hidden><label for=\"voice\">{E(texts["voice"])}</label> <select id=\"voice\"><option value=\"\">{E(texts["defaultVoice"])}</option></select></p>");
        }

        html.Append("</div>");
        html.Append("<p id=\"status\" role=\"status\" class=\"status\"></p>");
        var source = audio switch
        {
            ListeningAudio.Files { Voice: { } voice } => string.Format(InterfaceLanguages.Culture(ui), texts["recorded"], voice),
            ListeningAudio.Embedded { Voice: { } voice } => string.Format(InterfaceLanguages.Culture(ui), texts["recorded"], voice),
            ListeningAudio.Browser => texts["browserVoice"],
            _ => texts["recordedUnnamed"],
        };
        html.Append($"<p class=\"source\" id=\"source\">{E(source)}</p>");
        html.Append($"<p id=\"no-voice\" class=\"warning\" hidden>{E(texts["noVoice"])}</p>");
        html.Append($"<p id=\"unsupported\" class=\"warning\" hidden>{E(texts["unsupported"])}</p>");
        html.Append($"<noscript><p class=\"warning\">{E(texts["noscript"])}</p></noscript>");
        html.Append("</section>");

        html.Append($"<nav aria-labelledby=\"toc-heading\"><h2 id=\"toc-heading\">{E(texts["sections"])}</h2><ol>");
        for (var s = 0; s < sections.Count; s++)
        {
            html.Append($"<li><a href=\"#section-{s + 1}\" data-section=\"{s}\">{E(sections[s].Heading ?? texts["beginning"])}</a></li>");
        }

        html.Append("</ol></nav>");

        html.Append($"<main id=\"text\" tabindex=\"-1\" lang=\"{E(version.Language)}\" aria-label=\"{E(texts["text"])}\">");
        var bySection = units.GroupBy(u => u.Section).ToDictionary(g => g.Key, g => g.ToList());
        for (var s = 0; s < sections.Count; s++)
        {
            var section = sections[s];
            var sectionUnits = bySection.GetValueOrDefault(s) ?? [];
            if (section.Heading is not null)
            {
                html.Append($"<section id=\"section-{s + 1}\" tabindex=\"-1\" aria-labelledby=\"heading-{s + 1}\">");
                var level = Math.Min(6, section.Level + 1);
                var heading = sectionUnits.FirstOrDefault(u => u.IsHeading);
                html.Append($"<h{level} id=\"heading-{s + 1}\">");
                html.Append(heading is null ? E(section.Heading) : Unit(heading));
                html.Append($"</h{level}>");
            }
            else
            {
                html.Append($"<section id=\"section-{s + 1}\" tabindex=\"-1\" aria-label=\"{E(texts["beginning"])}\">");
            }

            foreach (var paragraph in sectionUnits.Where(u => !u.IsHeading).GroupBy(u => u.Paragraph))
            {
                html.Append("<p>").AppendJoin(' ', paragraph.Select(Unit)).Append("</p>");
            }

            html.Append("</section>");
        }

        html.Append("</main>");

        var data = new Dictionary<string, object?>
        {
            ["language"] = version.Language,
            ["audio"] = audio switch
            {
                ListeningAudio.Files files => new Dictionary<string, object> { ["base"] = files.BasePath, ["suffix"] = files.Suffix ?? string.Empty },
                ListeningAudio.Embedded embedded => new Dictionary<string, object> { ["files"] = embedded.DataUrls },
                _ => null,
            },
            ["sections"] = sections.Count,
            ["texts"] = new Dictionary<string, string>
            {
                ["play"] = texts["play"],
                ["pause"] = texts["pause"],
                ["paused"] = texts["paused"],
                ["reading"] = texts["reading"],
                ["ended"] = texts["ended"],
                ["audioFailed"] = texts["audioFailed"],
                ["beginning"] = texts["beginning"],
            },
            ["headings"] = sections.Select(s => s.Heading).ToList(),
        };

        // The JSON escapes <, > and &, so no text of the document can close the element.
        html.Append($"<script type=\"application/json\" id=\"listening-data\">{JsonSerializer.Serialize(data)}</script>");
        html.Append($"<script>{Script}</script></body></html>");
        return html.ToString();

        string Unit(ReadingUnit unit) => $"<span class=\"unit\" data-unit=\"{unit.Index}\" data-section=\"{unit.Section}\">{E(unit.Text)}</span>";
    }

    private const string Style = """
        :root{color-scheme:light dark;--text:#1a1a1a;--muted:#4a4a4a;--background:#ffffff;--panel:#f3f4f6;--border:#6b7280;--link:#0b57d0;--button:#1a4d8f;--button-text:#ffffff;--focus:#b3261e;--mark:#fff1a8;--mark-text:#1a1a1a;--mark-line:#7a5d00;--warning:#7a2e00;--warning-background:#fff4e5}
        @media (prefers-color-scheme:dark){:root{--text:#ececec;--muted:#c4c4c4;--background:#121212;--panel:#1f2328;--border:#9ca3af;--link:#9ec2ff;--button:#9ec2ff;--button-text:#0b1220;--focus:#ffb4a9;--mark:#5c4b00;--mark-text:#ffffff;--mark-line:#ffd84d;--warning:#ffc58a;--warning-background:#2b1a0c}}
        *{box-sizing:border-box}
        html{scroll-padding-top:var(--player-height,0px)}
        body{margin:0 auto;max-width:48rem;padding:1rem;font:1.125rem/1.6 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif;color:var(--text);background:var(--background);overflow-wrap:anywhere}
        h1{font-size:1.75rem;line-height:1.25;margin:.25rem 0 .75rem}
        h2{font-size:1.375rem;line-height:1.3;margin:2rem 0 .5rem}
        h3,h4,h5,h6{font-size:1.2rem;line-height:1.3;margin:1.5rem 0 .5rem}
        a{color:var(--link)}
        :focus-visible{outline:3px solid var(--focus);outline-offset:2px}
        button:focus,select:focus,a:focus{outline:3px solid var(--focus);outline-offset:2px}
        section:focus,main:focus{outline:none}
        section:focus-visible{outline:3px solid var(--focus)}
        .skip{position:absolute;left:-10000px;top:0}
        .skip:focus{position:static;display:inline-block;margin-bottom:.5rem}
        .kind{margin:0;color:var(--muted);font-size:1rem}
        .note{margin:.25rem 0}
        .warning{color:var(--warning);background:var(--warning-background);border-left:4px solid var(--warning);padding:.5rem .75rem}
        .player{background:var(--panel);border:1px solid var(--border);border-radius:.5rem;padding:.75rem 1rem;margin:1rem 0}
        .player h2{margin:0 0 .5rem;font-size:1.125rem}
        @media (min-width:48rem) and (min-height:36rem){.player{position:sticky;top:0;z-index:1}}
        .controls,.settings{display:flex;flex-wrap:wrap;gap:.5rem;align-items:center}
        .settings p{margin:.5rem 0 0}
        button,select{font:inherit;font-size:1rem;min-height:2.75rem;border-radius:.375rem;border:1px solid var(--border);background:var(--background);color:var(--text);padding:.25rem .75rem}
        button{cursor:pointer}
        button.primary{background:var(--button);color:var(--button-text);border-color:var(--button);min-width:7rem;font-weight:600}
        button:disabled{cursor:not-allowed;opacity:.6}
        .status{margin:.5rem 0 0;min-height:1.6em}
        .source{margin:.25rem 0 0;color:var(--muted);font-size:1rem}
        nav ol{padding-left:1.5rem}
        nav li{margin:.25rem 0}
        .unit.current{background:var(--mark);color:var(--mark-text);outline:2px solid var(--mark-line);border-radius:.125rem;box-decoration-break:clone;-webkit-box-decoration-break:clone}
        @media (forced-colors:active){.unit.current{background:Highlight;color:HighlightText;outline:2px solid HighlightText}}
        @media print{.player,.skip{display:none}}
        """;

    /// <summary>The player. One sentence at a time, so speech synthesis never meets the length limits some browsers have.</summary>
    private const string Script = """
        (() => {
          const data = JSON.parse(document.getElementById('listening-data').textContent);
          const t = data.texts;
          const units = Array.from(document.querySelectorAll('[data-unit]'));
          const $ = (id) => document.getElementById(id);
          const play = $('play'), status = $('status'), rate = $('rate'), voiceSelect = $('voice');
          const synth = 'speechSynthesis' in window && 'SpeechSynthesisUtterance' in window ? window.speechSynthesis : null;
          const audioFiles = data.audio;
          let useAudio = !!audioFiles;
          let index = 0, playing = false, run = 0, current = null, voices = [];
          const audio = useAudio ? new Audio() : null;
          const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
          const sectionOf = (i) => units.length ? Number(units[Math.min(i, units.length - 1)].dataset.section) : 0;
          const firstOf = (s) => { const i = units.findIndex((u) => Number(u.dataset.section) >= s); return i < 0 ? units.length - 1 : i; };
          const format = (text, values) => text.replace(/\{(\d)\}/g, (_, n) => values[Number(n)]);
          const say = (text) => { status.textContent = text; };
          const sectionName = (s) => data.headings[s] || t.beginning;

          if (!units.length || (!useAudio && !synth)) {
            if (!useAudio && !synth) $('unsupported').hidden = false;
            return;
          }
          for (const id of ['play', 'previous', 'next', 'previous-section', 'next-section']) $(id).disabled = false;

          const player = $('player');
          const measure = () => document.documentElement.style.setProperty('--player-height', getComputedStyle(player).position === 'sticky' ? player.offsetHeight + 16 + 'px' : '0px');
          if ('ResizeObserver' in window) new ResizeObserver(measure).observe(player);
          measure();

          function highlight(i) {
            if (current) current.classList.remove('current');
            current = units[i];
            if (!current) return;
            current.classList.add('current');
            const box = current.getBoundingClientRect();
            const top = player.getBoundingClientRect().bottom;
            if (box.top < Math.max(0, top) || box.bottom > window.innerHeight) current.scrollIntoView({ block: 'center', behavior: reduced ? 'auto' : 'smooth' });
          }

          function setPlaying(value) {
            playing = value;
            play.textContent = value ? t.pause : t.play;
          }

          function stop() {
            run++;
            if (synth) synth.cancel();
            if (audio) audio.pause();
          }

          function speak(i) {
            stop();
            const mine = run;
            index = i;
            highlight(i);
            const next = () => { if (playing && mine === run) advance(); };
            if (useAudio) {
              audio.src = audioFiles.files ? audioFiles.files[i] : audioFiles.base + i + audioFiles.suffix;
              audio.playbackRate = Number(rate.value);
              audio.onended = next;
              audio.onerror = () => {
                if (mine !== run) return;
                useAudio = false;
                if (!synth) { setPlaying(false); say(t.audioFailed); return; }
                say(t.audioFailed);
                speak(i);
              };
              audio.play().catch(() => { if (mine === run && audio.error) audio.onerror(); });
              return;
            }
            const utterance = new SpeechSynthesisUtterance(units[i].textContent);
            utterance.lang = data.language;
            utterance.rate = Number(rate.value);
            const chosen = voices.find((v) => v.voiceURI === (voiceSelect && voiceSelect.value));
            if (chosen) utterance.voice = chosen;
            utterance.onend = next;
            utterance.onerror = (event) => { if (event.error !== 'interrupted' && event.error !== 'canceled') next(); };
            synth.speak(utterance);
          }

          function advance() {
            if (index + 1 >= units.length) {
              setPlaying(false);
              stop();
              index = 0;
              say(t.ended);
              return;
            }
            const before = sectionOf(index);
            speak(index + 1);
            if (sectionOf(index) !== before) announce();
          }

          function announce() {
            const s = sectionOf(index);
            say(format(t.reading, [s + 1, data.sections, sectionName(s)]));
          }

          function go(i) {
            index = Math.max(0, Math.min(units.length - 1, i));
            if (playing) speak(index); else highlight(index);
          }

          play.addEventListener('click', () => {
            if (playing) {
              setPlaying(false);
              stop();
              say(t.paused);
            } else {
              setPlaying(true);
              announce();
              speak(index);
            }
          });
          $('previous').addEventListener('click', () => go(index - 1));
          $('next').addEventListener('click', () => go(index + 1));
          $('previous-section').addEventListener('click', () => {
            const s = sectionOf(index);
            go(firstOf(index > firstOf(s) ? s : Math.max(0, s - 1)));
            announce();
          });
          $('next-section').addEventListener('click', () => {
            const s = sectionOf(index);
            if (s + 1 < data.sections) { go(firstOf(s + 1)); announce(); }
          });
          rate.addEventListener('change', () => { if (audio) audio.playbackRate = Number(rate.value); if (playing && !useAudio) speak(index); });
          if (voiceSelect) voiceSelect.addEventListener('change', () => { if (playing && !useAudio) speak(index); });

          // A link of the list of sections goes on reading from there.
          for (const link of document.querySelectorAll('nav a[data-section]')) {
            link.addEventListener('click', (event) => {
              const s = Number(link.dataset.section);
              const target = document.getElementById('section-' + (s + 1));
              if (target) { event.preventDefault(); target.focus({ preventScroll: true }); target.scrollIntoView({ block: 'start', behavior: reduced ? 'auto' : 'smooth' }); history.replaceState(null, '', '#section-' + (s + 1)); }
              go(firstOf(s));
              announce();
            });
          }

          function loadVoices() {
            if (!synth || !voiceSelect) return;
            const primary = data.language.split('-')[0].toLowerCase();
            voices = synth.getVoices().filter((v) => v.lang && v.lang.replace('_', '-').split('-')[0].toLowerCase() === primary);
            while (voiceSelect.options.length > 1) voiceSelect.remove(1);
            for (const v of voices) voiceSelect.add(new Option(v.name + ' (' + v.lang + ')', v.voiceURI));
            $('voice-field').hidden = voices.length === 0;
            $('no-voice').hidden = voices.length > 0 || synth.getVoices().length === 0;
          }
          if (synth && !useAudio) { loadVoices(); synth.addEventListener('voiceschanged', loadVoices); }
          window.addEventListener('pagehide', stop);
        })();
        """;

    private static readonly Dictionary<string, Dictionary<string, string>> Texts = new()
    {
        ["en"] = new()
        {
            ["kind"] = "Audio version",
            ["skip"] = "Skip to the text",
            ["notice"] = "This audio version accompanies the document so that it can be listened to. It does not make the document itself accessible and does not replace an accessible document.",
            ["unconfirmed"] = "The text was taken from the document automatically and has not been checked yet: its order or sections may be wrong.",
            ["player"] = "Listen",
            ["controls"] = "Player controls",
            ["previousSection"] = "Previous section",
            ["previous"] = "Previous sentence",
            ["play"] = "Play",
            ["pause"] = "Pause",
            ["next"] = "Next sentence",
            ["nextSection"] = "Next section",
            ["speed"] = "Speed",
            ["voice"] = "Voice",
            ["defaultVoice"] = "Browser default",
            ["recorded"] = "Read with the voice {0}, made by this installation.",
            ["recordedUnnamed"] = "Read with a voice made by this installation.",
            ["browserVoice"] = "Read aloud by your browser; the voice depends on your device.",
            ["noVoice"] = "Your browser has no voice for this language; another voice may read the text.",
            ["unsupported"] = "Your browser cannot read aloud. The whole text is on this page.",
            ["noscript"] = "Reading aloud needs JavaScript. The whole text is on this page.",
            ["sections"] = "Sections",
            ["beginning"] = "Beginning",
            ["text"] = "Text",
            ["paused"] = "Paused.",
            ["reading"] = "Section {0} of {1}: {2}",
            ["ended"] = "End of the document.",
            ["audioFailed"] = "The audio could not be played; your browser reads instead.",
        },
        ["tr"] = new()
        {
            ["kind"] = "Sesli sürüm",
            ["skip"] = "Metne geç",
            ["notice"] = "Bu sesli sürüm belgenin dinlenebilmesi için ona eşlik eder. Belgenin kendisini erişilebilir yapmaz ve erişilebilir bir belgenin yerini tutmaz.",
            ["unconfirmed"] = "Metin belgeden otomatik olarak alındı ve henüz denetlenmedi: sırası ya da bölümleri yanlış olabilir.",
            ["player"] = "Dinle",
            ["controls"] = "Oynatıcı düğmeleri",
            ["previousSection"] = "Önceki bölüm",
            ["previous"] = "Önceki cümle",
            ["play"] = "Oynat",
            ["pause"] = "Duraklat",
            ["next"] = "Sonraki cümle",
            ["nextSection"] = "Sonraki bölüm",
            ["speed"] = "Hız",
            ["voice"] = "Ses",
            ["defaultVoice"] = "Tarayıcının varsayılanı",
            ["recorded"] = "Bu kurulumun ürettiği {0} sesiyle okunur.",
            ["recordedUnnamed"] = "Bu kurulumun ürettiği bir sesle okunur.",
            ["browserVoice"] = "Tarayıcınız sesli okur; ses cihazınıza bağlıdır.",
            ["noVoice"] = "Tarayıcınızda bu dil için ses yok; metni başka bir ses okuyabilir.",
            ["unsupported"] = "Tarayıcınız sesli okuyamıyor. Metnin tamamı bu sayfada.",
            ["noscript"] = "Sesli okuma JavaScript gerektirir. Metnin tamamı bu sayfada.",
            ["sections"] = "Bölümler",
            ["beginning"] = "Başlangıç",
            ["text"] = "Metin",
            ["paused"] = "Duraklatıldı.",
            ["reading"] = "Bölüm {0} / {1}: {2}",
            ["ended"] = "Belgenin sonu.",
            ["audioFailed"] = "Ses çalınamadı; bunun yerine tarayıcınız okuyor.",
        },
        ["de"] = new()
        {
            ["kind"] = "Hörfassung",
            ["skip"] = "Zum Text springen",
            ["notice"] = "Diese Hörfassung begleitet das Dokument, damit es angehört werden kann. Sie macht das Dokument selbst nicht barrierefrei und ersetzt kein barrierefreies Dokument.",
            ["unconfirmed"] = "Der Text wurde automatisch aus dem Dokument übernommen und noch nicht geprüft: Reihenfolge oder Abschnitte können falsch sein.",
            ["player"] = "Anhören",
            ["controls"] = "Bedienelemente des Players",
            ["previousSection"] = "Vorheriger Abschnitt",
            ["previous"] = "Vorheriger Satz",
            ["play"] = "Abspielen",
            ["pause"] = "Pause",
            ["next"] = "Nächster Satz",
            ["nextSection"] = "Nächster Abschnitt",
            ["speed"] = "Geschwindigkeit",
            ["voice"] = "Stimme",
            ["defaultVoice"] = "Standard des Browsers",
            ["recorded"] = "Gelesen mit der Stimme {0}, erzeugt von dieser Installation.",
            ["recordedUnnamed"] = "Gelesen mit einer Stimme, die diese Installation erzeugt hat.",
            ["browserVoice"] = "Ihr Browser liest vor; die Stimme hängt von Ihrem Gerät ab.",
            ["noVoice"] = "Ihr Browser hat keine Stimme für diese Sprache; eine andere Stimme liest den Text möglicherweise.",
            ["unsupported"] = "Ihr Browser kann nicht vorlesen. Der ganze Text steht auf dieser Seite.",
            ["noscript"] = "Das Vorlesen braucht JavaScript. Der ganze Text steht auf dieser Seite.",
            ["sections"] = "Abschnitte",
            ["beginning"] = "Anfang",
            ["text"] = "Text",
            ["paused"] = "Angehalten.",
            ["reading"] = "Abschnitt {0} von {1}: {2}",
            ["ended"] = "Ende des Dokuments.",
            ["audioFailed"] = "Die Tonspur ließ sich nicht abspielen; stattdessen liest Ihr Browser vor.",
        },
        ["fr"] = new()
        {
            ["kind"] = "Version audio",
            ["skip"] = "Aller au texte",
            ["notice"] = "Cette version audio accompagne le document pour qu'il puisse être écouté. Elle ne rend pas le document lui-même accessible et ne remplace pas un document accessible.",
            ["unconfirmed"] = "Le texte a été extrait automatiquement du document et n'a pas encore été vérifié : son ordre ou ses sections peuvent être erronés.",
            ["player"] = "Écouter",
            ["controls"] = "Commandes du lecteur",
            ["previousSection"] = "Section précédente",
            ["previous"] = "Phrase précédente",
            ["play"] = "Lire",
            ["pause"] = "Pause",
            ["next"] = "Phrase suivante",
            ["nextSection"] = "Section suivante",
            ["speed"] = "Vitesse",
            ["voice"] = "Voix",
            ["defaultVoice"] = "Voix par défaut du navigateur",
            ["recorded"] = "Lu avec la voix {0}, produite par cette installation.",
            ["recordedUnnamed"] = "Lu avec une voix produite par cette installation.",
            ["browserVoice"] = "Lu à voix haute par votre navigateur ; la voix dépend de votre appareil.",
            ["noVoice"] = "Votre navigateur n'a pas de voix pour cette langue ; une autre voix peut lire le texte.",
            ["unsupported"] = "Votre navigateur ne peut pas lire à voix haute. Tout le texte se trouve sur cette page.",
            ["noscript"] = "La lecture à voix haute nécessite JavaScript. Tout le texte se trouve sur cette page.",
            ["sections"] = "Sections",
            ["beginning"] = "Début",
            ["text"] = "Texte",
            ["paused"] = "En pause.",
            ["reading"] = "Section {0} sur {1} : {2}",
            ["ended"] = "Fin du document.",
            ["audioFailed"] = "L'audio n'a pas pu être lu ; votre navigateur lit à la place.",
        },
        ["es"] = new()
        {
            ["kind"] = "Versión en audio",
            ["skip"] = "Ir al texto",
            ["notice"] = "Esta versión en audio acompaña al documento para que pueda escucharse. No hace accesible el documento en sí ni sustituye a un documento accesible.",
            ["unconfirmed"] = "El texto se extrajo del documento automáticamente y aún no se ha revisado: el orden o las secciones pueden ser incorrectos.",
            ["player"] = "Escuchar",
            ["controls"] = "Controles del reproductor",
            ["previousSection"] = "Sección anterior",
            ["previous"] = "Frase anterior",
            ["play"] = "Reproducir",
            ["pause"] = "Pausa",
            ["next"] = "Frase siguiente",
            ["nextSection"] = "Sección siguiente",
            ["speed"] = "Velocidad",
            ["voice"] = "Voz",
            ["defaultVoice"] = "Predeterminada del navegador",
            ["recorded"] = "Leído con la voz {0}, generada por esta instalación.",
            ["recordedUnnamed"] = "Leído con una voz generada por esta instalación.",
            ["browserVoice"] = "Lo lee en voz alta su navegador; la voz depende de su dispositivo.",
            ["noVoice"] = "Su navegador no tiene voz para este idioma; puede leer el texto otra voz.",
            ["unsupported"] = "Su navegador no puede leer en voz alta. Todo el texto está en esta página.",
            ["noscript"] = "La lectura en voz alta necesita JavaScript. Todo el texto está en esta página.",
            ["sections"] = "Secciones",
            ["beginning"] = "Inicio",
            ["text"] = "Texto",
            ["paused"] = "En pausa.",
            ["reading"] = "Sección {0} de {1}: {2}",
            ["ended"] = "Fin del documento.",
            ["audioFailed"] = "No se pudo reproducir el audio; en su lugar lee su navegador.",
        },
        ["it"] = new()
        {
            ["kind"] = "Versione audio",
            ["skip"] = "Vai al testo",
            ["notice"] = "Questa versione audio accompagna il documento perché possa essere ascoltato. Non rende accessibile il documento stesso e non sostituisce un documento accessibile.",
            ["unconfirmed"] = "Il testo è stato estratto automaticamente dal documento e non è ancora stato controllato: l'ordine o le sezioni potrebbero essere errati.",
            ["player"] = "Ascolta",
            ["controls"] = "Comandi del lettore",
            ["previousSection"] = "Sezione precedente",
            ["previous"] = "Frase precedente",
            ["play"] = "Riproduci",
            ["pause"] = "Pausa",
            ["next"] = "Frase successiva",
            ["nextSection"] = "Sezione successiva",
            ["speed"] = "Velocità",
            ["voice"] = "Voce",
            ["defaultVoice"] = "Predefinita del browser",
            ["recorded"] = "Letto con la voce {0}, prodotta da questa installazione.",
            ["recordedUnnamed"] = "Letto con una voce prodotta da questa installazione.",
            ["browserVoice"] = "Letto ad alta voce dal browser; la voce dipende dal dispositivo.",
            ["noVoice"] = "Il browser non ha una voce per questa lingua; un'altra voce potrebbe leggere il testo.",
            ["unsupported"] = "Il browser non può leggere ad alta voce. Tutto il testo è in questa pagina.",
            ["noscript"] = "La lettura ad alta voce richiede JavaScript. Tutto il testo è in questa pagina.",
            ["sections"] = "Sezioni",
            ["beginning"] = "Inizio",
            ["text"] = "Testo",
            ["paused"] = "In pausa.",
            ["reading"] = "Sezione {0} di {1}: {2}",
            ["ended"] = "Fine del documento.",
            ["audioFailed"] = "Non è stato possibile riprodurre l'audio; legge invece il browser.",
        },
        ["nl"] = new()
        {
            ["kind"] = "Audioversie",
            ["skip"] = "Naar de tekst",
            ["notice"] = "Deze audioversie hoort bij het document, zodat het beluisterd kan worden. Ze maakt het document zelf niet toegankelijk en vervangt geen toegankelijk document.",
            ["unconfirmed"] = "De tekst is automatisch uit het document gehaald en nog niet gecontroleerd: de volgorde of de secties kunnen onjuist zijn.",
            ["player"] = "Luisteren",
            ["controls"] = "Knoppen van de speler",
            ["previousSection"] = "Vorige sectie",
            ["previous"] = "Vorige zin",
            ["play"] = "Afspelen",
            ["pause"] = "Pauze",
            ["next"] = "Volgende zin",
            ["nextSection"] = "Volgende sectie",
            ["speed"] = "Snelheid",
            ["voice"] = "Stem",
            ["defaultVoice"] = "Standaard van de browser",
            ["recorded"] = "Voorgelezen met de stem {0}, gemaakt door deze installatie.",
            ["recordedUnnamed"] = "Voorgelezen met een stem die deze installatie heeft gemaakt.",
            ["browserVoice"] = "Uw browser leest voor; de stem hangt af van uw apparaat.",
            ["noVoice"] = "Uw browser heeft geen stem voor deze taal; een andere stem leest de tekst mogelijk voor.",
            ["unsupported"] = "Uw browser kan niet voorlezen. De hele tekst staat op deze pagina.",
            ["noscript"] = "Voorlezen vraagt JavaScript. De hele tekst staat op deze pagina.",
            ["sections"] = "Secties",
            ["beginning"] = "Begin",
            ["text"] = "Tekst",
            ["paused"] = "Gepauzeerd.",
            ["reading"] = "Sectie {0} van {1}: {2}",
            ["ended"] = "Einde van het document.",
            ["audioFailed"] = "De audio kon niet worden afgespeeld; uw browser leest in plaats daarvan voor.",
        },
        ["pt"] = new()
        {
            ["kind"] = "Versão áudio",
            ["skip"] = "Ir para o texto",
            ["notice"] = "Esta versão áudio acompanha o documento para que possa ser ouvido. Não torna o próprio documento acessível nem substitui um documento acessível.",
            ["unconfirmed"] = "O texto foi extraído automaticamente do documento e ainda não foi verificado: a ordem ou as secções podem estar erradas.",
            ["player"] = "Ouvir",
            ["controls"] = "Controlos do leitor",
            ["previousSection"] = "Secção anterior",
            ["previous"] = "Frase anterior",
            ["play"] = "Reproduzir",
            ["pause"] = "Pausa",
            ["next"] = "Frase seguinte",
            ["nextSection"] = "Secção seguinte",
            ["speed"] = "Velocidade",
            ["voice"] = "Voz",
            ["defaultVoice"] = "Predefinida do navegador",
            ["recorded"] = "Lido com a voz {0}, produzida por esta instalação.",
            ["recordedUnnamed"] = "Lido com uma voz produzida por esta instalação.",
            ["browserVoice"] = "Lido em voz alta pelo seu navegador; a voz depende do seu dispositivo.",
            ["noVoice"] = "O seu navegador não tem voz para esta língua; outra voz pode ler o texto.",
            ["unsupported"] = "O seu navegador não consegue ler em voz alta. Todo o texto está nesta página.",
            ["noscript"] = "A leitura em voz alta precisa de JavaScript. Todo o texto está nesta página.",
            ["sections"] = "Secções",
            ["beginning"] = "Início",
            ["text"] = "Texto",
            ["paused"] = "Em pausa.",
            ["reading"] = "Secção {0} de {1}: {2}",
            ["ended"] = "Fim do documento.",
            ["audioFailed"] = "Não foi possível reproduzir o áudio; em vez disso, lê o seu navegador.",
        },
        ["pl"] = new()
        {
            ["kind"] = "Wersja audio",
            ["skip"] = "Przejdź do tekstu",
            ["notice"] = "Ta wersja audio towarzyszy dokumentowi, aby można go było odsłuchać. Nie czyni samego dokumentu dostępnym i nie zastępuje dostępnego dokumentu.",
            ["unconfirmed"] = "Tekst został pobrany z dokumentu automatycznie i nie został jeszcze sprawdzony: kolejność lub sekcje mogą być błędne.",
            ["player"] = "Słuchaj",
            ["controls"] = "Przyciski odtwarzacza",
            ["previousSection"] = "Poprzednia sekcja",
            ["previous"] = "Poprzednie zdanie",
            ["play"] = "Odtwórz",
            ["pause"] = "Wstrzymaj",
            ["next"] = "Następne zdanie",
            ["nextSection"] = "Następna sekcja",
            ["speed"] = "Szybkość",
            ["voice"] = "Głos",
            ["defaultVoice"] = "Domyślny przeglądarki",
            ["recorded"] = "Czytane głosem {0}, wygenerowanym przez tę instalację.",
            ["recordedUnnamed"] = "Czytane głosem wygenerowanym przez tę instalację.",
            ["browserVoice"] = "Czyta przeglądarka; głos zależy od urządzenia.",
            ["noVoice"] = "Przeglądarka nie ma głosu dla tego języka; tekst może przeczytać inny głos.",
            ["unsupported"] = "Przeglądarka nie potrafi czytać na głos. Cały tekst jest na tej stronie.",
            ["noscript"] = "Czytanie na głos wymaga JavaScriptu. Cały tekst jest na tej stronie.",
            ["sections"] = "Sekcje",
            ["beginning"] = "Początek",
            ["text"] = "Tekst",
            ["paused"] = "Wstrzymano.",
            ["reading"] = "Sekcja {0} z {1}: {2}",
            ["ended"] = "Koniec dokumentu.",
            ["audioFailed"] = "Nie udało się odtworzyć dźwięku; zamiast tego czyta przeglądarka.",
        },
    };
}
