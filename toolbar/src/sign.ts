// Sign-language videos: the list a site points the toolbar at (data-sign-language) and which of its
// videos belong to the page the toolbar runs on. The list is a plain JSON file, served by an Eqlio
// installation or by the site itself; video addresses in it are relative to the list's own address.

export type BindingKind = 'page' | 'section' | 'document' | 'video'

export interface SignSource {
  src: string
  type: string
  height: number | null
}

export interface SignBinding {
  kind: BindingKind
  url: string
  selector: string | null
  heading: string | null
}

export interface SignVideo {
  id: string
  title: string
  /** The sign language's code, which is also its language tag. */
  lang: string
  interpreter: string | null
  transcript: string
  sources: SignSource[]
  bindings: SignBinding[]
}

/** A video that belongs to this page, and what on the page it belongs to. */
export interface SignMatch {
  video: SignVideo
  kind: BindingKind
  /** The section, the link to the document or the page's video; null for the whole page. */
  target: Element | null
  /** The section's heading or the link's text. */
  name: string
}

const KINDS: readonly BindingKind[] = ['page', 'section', 'document', 'video']

/**
 * The address as Eqlio keeps it in bindings: lower-case scheme and host, no default port, no fragment,
 * no trailing slash except for the root. The query stays. Null for anything but http and https.
 */
export function normalizeUrl(value: string | null | undefined, base?: string): string | null {
  if (!value) return null
  let url: URL
  try {
    url = new URL(value, base)
  } catch {
    return null
  }
  if (url.protocol !== 'http:' && url.protocol !== 'https:') return null
  let path = url.pathname
  if (path.length > 1 && path.endsWith('/')) path = path.replace(/\/+$/, '') || '/'
  return `${url.protocol}//${url.host}${path}${url.search}`
}

const text = (value: unknown, max = 20000): string | null => (typeof value === 'string' && value.trim() ? value.slice(0, max) : null)

/** Reads the list: anything that is not a video with a title, a transcript and a playable source is left out. */
export function parseManifest(data: unknown, manifestUrl: string): SignVideo[] {
  const videos = (data as { videos?: unknown } | null)?.videos
  if (!Array.isArray(videos)) return []
  const out: SignVideo[] = []
  for (const raw of videos as Record<string, unknown>[]) {
    if (!raw || typeof raw !== 'object') continue
    const id = text(raw.id, 100)
    const title = text(raw.title, 200)
    const transcript = text(raw.transcript)
    const sources: SignSource[] = []
    for (const source of Array.isArray(raw.sources) ? (raw.sources as Record<string, unknown>[]) : []) {
      const src = normalizeUrl(text(source?.src, 2048), manifestUrl)
      const type = text(source?.type, 32)
      if (!src || (type !== 'video/mp4' && type !== 'video/webm')) continue
      const height = typeof source.height === 'number' && source.height > 0 ? source.height : null
      sources.push({ src, type, height })
    }
    const bindings: SignBinding[] = []
    for (const binding of Array.isArray(raw.bindings) ? (raw.bindings as Record<string, unknown>[]) : []) {
      const kind = binding?.kind as BindingKind
      const url = normalizeUrl(text(binding?.url, 2048))
      if (!KINDS.includes(kind) || !url) continue
      bindings.push({ kind, url, selector: text(binding.selector, 500), heading: text(binding.heading, 500) })
    }
    if (!id || !title || !transcript || sources.length === 0) continue
    const lang = text(raw.lang, 16) ?? ''
    out.push({ id, title, lang: /^[a-z]{2,3}(-[A-Za-z0-9]+)*$/.test(lang) ? lang : '', interpreter: text(raw.interpreter, 200), transcript, sources, bindings })
  }
  return out
}

/** Fetches the list without cookies or a referrer; an empty list when it cannot be read. */
export async function loadManifest(win: Window, address: string): Promise<SignVideo[]> {
  const url = normalizeUrl(address, win.document.baseURI)
  if (!url || typeof win.fetch !== 'function') return []
  try {
    const response = await win.fetch(url, { credentials: 'omit', referrerPolicy: 'no-referrer', headers: { Accept: 'application/json' } })
    return response.ok ? parseManifest(await response.json(), url) : []
  } catch {
    return []
  }
}

const squash = (value: string | null | undefined) => (value ?? '').replace(/\s+/g, ' ').trim().toLowerCase()

function heading(doc: Document, wanted: string): Element | null {
  const target = squash(wanted)
  for (const el of doc.querySelectorAll('h1,h2,h3,h4,h5,h6,[role="heading"]')) {
    if (squash(el.textContent) === target) return el
  }
  return null
}

function select(doc: Document, selector: string): Element | null {
  try {
    return doc.querySelector(selector)
  } catch {
    return null
  }
}

function mediaUrl(video: HTMLVideoElement, base: string): string | null {
  const src = video.currentSrc || video.getAttribute('src') || video.querySelector('source[src]')?.getAttribute('src')
  return normalizeUrl(src, base)
}

/** The videos that belong to this page: to the whole page, a section of it, a document it links to or a video on it. */
export function findMatches(videos: SignVideo[], doc: Document, href: string, isOwn: (el: Element) => boolean = () => false): SignMatch[] {
  const page = normalizeUrl(href)
  if (!page) return []
  const base = doc.baseURI
  const links = [...doc.querySelectorAll('a[href]')].filter((a) => !isOwn(a))
  const media = [...doc.querySelectorAll('video')].filter((v) => !isOwn(v))
  const matches: SignMatch[] = []
  for (const video of videos) {
    for (const binding of video.bindings) {
      if (binding.kind === 'page' && binding.url === page) {
        matches.push({ video, kind: 'page', target: null, name: '' })
      } else if (binding.kind === 'section' && binding.url === page) {
        const el = binding.selector ? select(doc, binding.selector) : binding.heading ? heading(doc, binding.heading) : null
        if (el && !isOwn(el)) {
          // The heading as the page shows it.
          const name = (binding.heading ? el.textContent : el.querySelector('h1,h2,h3,h4,h5,h6')?.textContent ?? el.getAttribute('aria-label')) ?? ''
          matches.push({ video, kind: 'section', target: el, name: name.replace(/\s+/g, ' ').trim().slice(0, 120) })
        }
      } else if (binding.kind === 'document') {
        const link = links.find((a) => normalizeUrl(a.getAttribute('href'), base) === binding.url)
        if (link) matches.push({ video, kind: 'document', target: link, name: (link.textContent ?? '').replace(/\s+/g, ' ').trim().slice(0, 120) || binding.url })
      } else if (binding.kind === 'video') {
        const el = media.find((m) => mediaUrl(m, base) === binding.url)
        if (el) matches.push({ video, kind: 'video', target: el, name: '' })
      }
    }
  }
  // One entry per video and target: a video bound twice to the same thing is offered once.
  return matches.filter((m, i) => matches.findIndex((o) => o.video === m.video && o.kind === m.kind && o.target === m.target) === i)
}

/** The source to start with: the largest copy up to 720 pixels high, else the uploaded file. */
export function defaultSource(video: SignVideo): number {
  let best = 0
  video.sources.forEach((source, index) => {
    if (source.height !== null && source.height <= 720 && (video.sources[best].height === null || source.height > (video.sources[best].height ?? 0))) best = index
  })
  return best
}
