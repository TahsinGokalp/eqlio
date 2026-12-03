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
  lang: string
  reset: string
  resetDone: string
}

export const LANG_NAMES: Record<Lang, string> = { en: 'English', tr: 'Türkçe', de: 'Deutsch' }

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
    lang: 'Sprache der Leiste',
    reset: 'Alle Einstellungen zurücksetzen',
    resetDone: 'Alle Einstellungen sind wieder wie auf der Website vorgesehen.',
  },
}
