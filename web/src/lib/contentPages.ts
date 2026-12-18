import type { ContentPage, ContentPageInput } from '@/api'
import type { ContentPageFields } from '@/components/contentPages/ContentPageForm.vue'
import { audioLanguages, isLanguageTag } from '@/lib/audioVersions'

/** Print widths offered for the PNG, in millimetres; 20 mm is the smallest that phones read reliably. */
export const printWidths = [20, 25, 30, 40, 50, 75, 100] as const

/** The PNG's width in pixels for a print width at 300 dots per inch. */
export function pngPixels(millimetres: number): number {
  return Math.round((millimetres / 25.4) * 300)
}

export function emptyFields(language: string): ContentPageFields {
  return {
    title: '',
    language: audioLanguages.includes(language) ? language : 'en',
    otherLanguage: '',
    audioVersionId: '',
    signLanguageVideoId: '',
    easyReadText: '',
    fullText: '',
    largePrint: false,
    indexable: false,
    unguessable: false,
  }
}

export function fieldsOf(page: ContentPage): ContentPageFields {
  return {
    title: page.title,
    language: page.language,
    otherLanguage: '',
    audioVersionId: page.audioVersionId ?? '',
    signLanguageVideoId: page.signLanguageVideoId ?? '',
    easyReadText: page.easyReadText ?? '',
    fullText: page.fullText ?? '',
    largePrint: page.largePrint,
    indexable: page.indexable,
    unguessable: false,
  }
}

export function inputOf(fields: ContentPageFields, creating: boolean): ContentPageInput {
  return {
    title: fields.title.trim(),
    language: fields.language === 'other' ? fields.otherLanguage.trim() : fields.language,
    audioVersionId: fields.audioVersionId || null,
    signLanguageVideoId: fields.signLanguageVideoId || null,
    easyReadText: fields.easyReadText,
    fullText: fields.fullText,
    largePrint: fields.largePrint,
    indexable: fields.indexable,
    ...(creating ? { unguessable: fields.unguessable } : {}),
  }
}

/** The field names of the form's errors, in the order of the form. */
export const errorOrder = ['title', 'language', 'other', 'alternatives', 'audio', 'sign', 'easyRead', 'fullText', 'largePrint'] as const

/** The control each error moves the focus to. */
export function errorControl(prefix: string, field: string): string {
  const names: Record<string, string> = { easyRead: 'easy-read', fullText: 'full-text', largePrint: 'large-print' }
  return `${prefix}-${names[field] ?? field}`
}

/** The errors the form finds before sending, by field. */
export function checkFields(fields: ContentPageFields, t: (key: string) => string): Record<string, string> {
  const found: Record<string, string> = {}
  if (!fields.title.trim()) found.title = t('contentPages.errors.title')
  if (fields.language === 'other' && !isLanguageTag(fields.otherLanguage)) found.other = t('contentPages.errors.language')
  const hasText = Boolean(fields.easyReadText.trim() || fields.fullText.trim())
  if (fields.largePrint && !hasText) found.largePrint = t('contentPages.errors.largePrint')
  if (!fields.audioVersionId && !fields.signLanguageVideoId && !hasText) found.alternatives = t('contentPages.errors.alternatives')
  return found
}

/** The server's validation errors as the form's. */
export function serverErrors(fields: Record<string, string[]>, language: string, t: (key: string) => string): Record<string, string> {
  const found: Record<string, string> = {}
  if (fields.title) found.title = t('contentPages.errors.title')
  if (fields.language) found[language === 'other' ? 'other' : 'language'] = t('contentPages.errors.language')
  if (fields.alternatives) found.alternatives = t('contentPages.errors.alternatives')
  if (fields.largePrint) found.largePrint = t('contentPages.errors.largePrint')
  if (fields.audioVersionId) found.audio = t('contentPages.errors.audio')
  if (fields.signLanguageVideoId) found.sign = t('contentPages.errors.sign')
  if (fields.easyReadText) found.easyRead = t('contentPages.errors.easyRead')
  if (fields.fullText) found.fullText = t('contentPages.errors.fullText')
  return found
}

/**
 * The SVG drawn about `pixels` wide as a PNG, with its text in the device's sans-serif font. The server's PNG has the
 * code and frame only, so the page makes the PNG from the SVG it previews.
 */
export async function svgToPng(svg: Blob, pixels: number): Promise<Blob> {
  const url = URL.createObjectURL(svg)
  try {
    const image = new Image()
    image.src = url
    await image.decode()
    // Whole pixels per module keep the squares' edges sharp, which readers need; the width is the nearest such one.
    const modules = Number(/viewBox="0 0 ([\d.]+) /.exec(await svg.text())?.[1]) || 0
    const ratio = image.naturalHeight / image.naturalWidth || 1
    const width = modules > 0 ? Math.max(2, Math.round(pixels / modules)) * modules : pixels
    const canvas = document.createElement('canvas')
    canvas.width = width
    canvas.height = Math.round(width * ratio)
    const context = canvas.getContext('2d')
    if (!context) throw new Error('No canvas')
    context.imageSmoothingEnabled = false
    context.fillStyle = '#ffffff'
    context.fillRect(0, 0, canvas.width, canvas.height)
    context.drawImage(image, 0, 0, canvas.width, canvas.height)
    return await new Promise<Blob>((resolve, reject) =>
      canvas.toBlob((blob) => (blob ? resolve(blob) : reject(new Error('No PNG'))), 'image/png'),
    )
  } finally {
    URL.revokeObjectURL(url)
  }
}

/** Saves a file the page made. */
export function saveFile(blob: Blob, name: string): void {
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = name
  document.body.append(link)
  link.click()
  link.remove()
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}
