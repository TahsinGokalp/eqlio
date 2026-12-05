import type { Lang } from './settings'

export interface Messages {
  title: string
  close: string
  intro: string
  textSize: string
  letter: string
  word: string
  line: string
  levels: [string, string, string, string]
  colors: string
  colorDefault: string
  contrast: string
  dark: string
  grayscale: string
  font: string
  links: string
  motion: string
  guide: string
  read: string
  readHint: string
  start: string
  pause: string
  resume: string
  stop: string
  speed: string
  /** {lang} is replaced with the language's name. */
  noVoice: string
  readFailed: string
  nothingToRead: string
  lang: string
  reset: string
  resetDone: string
}

export const LANG_NAMES: Record<Lang, string> = { en: 'English', tr: 'Türkçe', de: 'Deutsch', fr: 'Français', es: 'Español' }

export const MESSAGES: Record<Lang, Messages> = {
  en: {
    title: 'Display preferences',
    close: 'Close',
    intro: 'These settings change only how this site looks to you. They are saved in this browser and nowhere else.',
    textSize: 'Text size',
    letter: 'Letter spacing',
    word: 'Word spacing',
    line: 'Line height',
    levels: ['Site default', 'Medium', 'Large', 'Extra large'],
    colors: 'Colours',
    colorDefault: 'Site colours',
    contrast: 'High contrast',
    dark: 'Dark',
    grayscale: 'Greyscale',
    font: 'Readable font',
    links: 'Highlight links',
    motion: 'Stop animations',
    guide: 'Reading guide',
    read: 'Read aloud',
    readHint: 'Reads the selected text, or the main content of the page when nothing is selected. Your browser makes the speech.',
    start: 'Start reading',
    pause: 'Pause',
    resume: 'Resume',
    stop: 'Stop',
    speed: 'Speed',
    noVoice: 'This browser has no voice for {lang}; that text may be read with another voice.',
    readFailed: 'This browser could not read the text aloud.',
    nothingToRead: 'There is no text to read.',
    lang: 'Toolbar language',
    reset: 'Reset all settings',
    resetDone: 'All settings are back to the site defaults.',
  },
  tr: {
    title: 'Görünüm tercihleri',
    close: 'Kapat',
    intro: 'Bu ayarlar yalnızca bu sitenin size nasıl görüneceğini değiştirir. Yalnızca bu tarayıcıda saklanır.',
    textSize: 'Yazı boyutu',
    letter: 'Harf aralığı',
    word: 'Sözcük aralığı',
    line: 'Satır yüksekliği',
    levels: ['Sitenin ayarı', 'Orta', 'Geniş', 'Çok geniş'],
    colors: 'Renkler',
    colorDefault: 'Sitenin renkleri',
    contrast: 'Yüksek kontrast',
    dark: 'Koyu',
    grayscale: 'Gri tonlama',
    font: 'Okunaklı yazı tipi',
    links: 'Bağlantıları vurgula',
    motion: 'Animasyonları durdur',
    guide: 'Okuma kılavuzu',
    read: 'Sesli okuma',
    readHint: 'Seçili metni, seçim yoksa sayfanın ana içeriğini okur. Sesi tarayıcınız üretir.',
    start: 'Okumayı başlat',
    pause: 'Duraklat',
    resume: 'Sürdür',
    stop: 'Durdur',
    speed: 'Hız',
    noVoice: 'Bu tarayıcıda {lang} için ses yok; bu metin başka bir sesle okunabilir.',
    readFailed: 'Bu tarayıcı metni sesli okuyamadı.',
    nothingToRead: 'Okunacak metin yok.',
    lang: 'Araç çubuğunun dili',
    reset: 'Tüm ayarları sıfırla',
    resetDone: 'Bütün ayarlar sitenin varsayılanlarına döndü.',
  },
  de: {
    title: 'Anzeigeeinstellungen',
    close: 'Schließen',
    intro: 'Diese Einstellungen ändern nur, wie diese Website für Sie aussieht. Sie werden nur in diesem Browser gespeichert.',
    textSize: 'Schriftgröße',
    letter: 'Zeichenabstand',
    word: 'Wortabstand',
    line: 'Zeilenhöhe',
    levels: ['Wie die Website', 'Mittel', 'Groß', 'Sehr groß'],
    colors: 'Farben',
    colorDefault: 'Farben der Website',
    contrast: 'Hoher Kontrast',
    dark: 'Dunkel',
    grayscale: 'Graustufen',
    font: 'Gut lesbare Schrift',
    links: 'Links hervorheben',
    motion: 'Animationen stoppen',
    guide: 'Leselineal',
    read: 'Vorlesen',
    readHint: 'Liest den markierten Text vor, ohne Markierung den Hauptinhalt der Seite. Die Sprachausgabe kommt von Ihrem Browser.',
    start: 'Vorlesen starten',
    pause: 'Anhalten',
    resume: 'Fortsetzen',
    stop: 'Beenden',
    speed: 'Geschwindigkeit',
    noVoice: 'Dieser Browser hat keine Stimme für {lang}; dieser Text wird eventuell mit einer anderen Stimme gelesen.',
    readFailed: 'Dieser Browser konnte den Text nicht vorlesen.',
    nothingToRead: 'Es gibt keinen Text zum Vorlesen.',
    lang: 'Sprache der Leiste',
    reset: 'Alle Einstellungen zurücksetzen',
    resetDone: 'Alle Einstellungen sind wieder wie auf der Website vorgesehen.',
  },  fr: {
    title: "Préférences d'affichage",
    close: 'Fermer',
    intro: "Ces réglages modifient seulement l'apparence de ce site pour vous. Ils sont enregistrés dans ce navigateur et nulle part ailleurs.",
    textSize: 'Taille du texte',
    letter: 'Espacement des lettres',
    word: 'Espacement des mots',
    line: 'Hauteur de ligne',
    levels: ['Réglage du site', 'Moyen', 'Grand', 'Très grand'],
    colors: 'Couleurs',
    colorDefault: 'Couleurs du site',
    contrast: 'Contraste élevé',
    dark: 'Sombre',
    grayscale: 'Niveaux de gris',
    font: 'Police lisible',
    links: 'Mettre les liens en évidence',
    motion: 'Arrêter les animations',
    guide: 'Guide de lecture',
    read: 'Lecture à voix haute',
    readHint: "Lit le texte sélectionné ou, sans sélection, le contenu principal de la page. La voix est produite par votre navigateur.",
    start: 'Lancer la lecture',
    pause: 'Pause',
    resume: 'Reprendre',
    stop: 'Arrêter',
    speed: 'Vitesse',
    noVoice: "Ce navigateur n'a pas de voix pour {lang} ; ce texte peut être lu avec une autre voix.",
    readFailed: "Ce navigateur n'a pas pu lire le texte à voix haute.",
    nothingToRead: "Il n'y a aucun texte à lire.",
    lang: 'Langue de la barre',
    reset: 'Réinitialiser tous les réglages',
    resetDone: 'Tous les réglages sont revenus aux valeurs du site.',
  },
  es: {
    title: 'Preferencias de visualización',
    close: 'Cerrar',
    intro: 'Estos ajustes solo cambian cómo ve usted este sitio. Se guardan en este navegador y en ningún otro lugar.',
    textSize: 'Tamaño del texto',
    letter: 'Espaciado entre letras',
    word: 'Espaciado entre palabras',
    line: 'Interlineado',
    levels: ['Valor del sitio', 'Mediano', 'Grande', 'Muy grande'],
    colors: 'Colores',
    colorDefault: 'Colores del sitio',
    contrast: 'Alto contraste',
    dark: 'Oscuro',
    grayscale: 'Escala de grises',
    font: 'Fuente legible',
    links: 'Resaltar enlaces',
    motion: 'Detener animaciones',
    guide: 'Guía de lectura',
    read: 'Leer en voz alta',
    readHint: 'Lee el texto seleccionado o, si no hay ninguna selección, el contenido principal de la página. La voz la genera su navegador.',
    start: 'Iniciar lectura',
    pause: 'Pausar',
    resume: 'Reanudar',
    stop: 'Detener',
    speed: 'Velocidad',
    noVoice: 'Este navegador no tiene voz para {lang}; ese texto puede leerse con otra voz.',
    readFailed: 'Este navegador no pudo leer el texto en voz alta.',
    nothingToRead: 'No hay texto para leer.',
    lang: 'Idioma de la barra',
    reset: 'Restablecer todos los ajustes',
    resetDone: 'Todos los ajustes han vuelto a los valores del sitio.',
  },
}
