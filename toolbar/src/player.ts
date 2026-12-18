// The sign-language player: a video with its own controls (play and pause, speed, quality, full
// screen) and the written text. It never starts by itself. It is used inside a floating window
// the visitor can move and resize (SignWindow), and on its own in a page (mountPlayers).

import { darken } from './config'
import type { Messages } from './i18n'
import { RATES } from './settings'
import { defaultSource, type SignVideo } from './sign'

type Attrs = Record<string, string | boolean | number | undefined>

export function el<K extends keyof HTMLElementTagNameMap>(doc: Document, tag: K, attrs: Attrs = {}, ...children: (Node | string)[]): HTMLElementTagNameMap[K] {
  const node = doc.createElement(tag)
  for (const [key, value] of Object.entries(attrs)) {
    if (value === false || value === undefined) continue
    node.setAttribute(key, value === true ? '' : String(value))
  }
  node.append(...children)
  return node
}

/** Marks hosts of players, so the page's dark mode can turn them back (see pageCss). */
export const SIGN_HOST_ATTR = 'data-eqlio-sign'

export const PLAYER_CSS = `
:host{all:initial!important;display:block!important;filter:var(--eqlio-sign-filter,none)!important}
:host([data-window]){position:fixed!important;left:0!important;top:0!important;width:0!important;height:0!important;z-index:2147483646!important}
*{box-sizing:border-box}
.root{--c:#1d4ed8;--ch:#173eb1;font:16px/1.5 system-ui,-apple-system,"Segoe UI",Roboto,Arial,sans-serif;color:#1a1a1a;letter-spacing:normal;word-spacing:normal;text-align:start}
.player{background:#fff;color:#1a1a1a}
.screen{position:relative;background:#000;aspect-ratio:16/9;width:100%}
.screen:fullscreen{aspect-ratio:auto}
video{display:block;width:100%;height:100%;object-fit:contain;background:#000}
.bar{display:flex;flex-wrap:wrap;align-items:center;gap:8px;padding:8px 0}
.btn{min-height:40px;min-width:40px;font:inherit;font-size:15px;font-weight:600;padding:4px 12px;border:2px solid var(--c);border-radius:8px;background:var(--c);color:#fff;cursor:pointer}
.btn.alt{background:#fff;color:var(--c)}
.btn:hover{background:var(--ch);color:#fff}
.field{display:flex;align-items:center;gap:6px}
label{font-size:15px}
select{font:inherit;font-size:15px;min-height:36px;padding:2px 6px;border:2px solid #6b6b6b;border-radius:6px;background:#fff;color:#1a1a1a}
details{margin:4px 0 0;font-size:15px}
summary{cursor:pointer;min-height:24px;font-weight:600}
.text{white-space:pre-line;margin:4px 0 0;max-height:12em;overflow:auto}
.note{font-size:14px;color:#3d3d3d;margin:4px 0 0}
.error{font-size:14px;color:#b00020;margin:4px 0 0;font-weight:600}
.win{position:fixed;z-index:2147483646;background:#fff;border:2px solid #1a1a1a;border-radius:12px;padding:8px 12px 12px;box-shadow:0 8px 24px rgba(0,0,0,.35);max-height:calc(100vh - 16px);overflow:auto}
.head{display:flex;align-items:center;gap:8px;margin:0 0 8px}
h2{flex:1;font-size:17px;line-height:1.3;margin:0;font-weight:700;overflow-wrap:anywhere}
.icon{width:40px;height:40px;flex:none;display:grid;place-items:center;padding:0;border:2px solid #6b6b6b;border-radius:8px;background:#fff;color:#1a1a1a;cursor:pointer;touch-action:none}
.icon:hover{background:#f0f0f0}
.icon svg{width:20px;height:20px}
.move{cursor:move}
.size{cursor:nwse-resize}
.foot{display:flex;justify-content:flex-end;margin-top:4px}
.sr{position:absolute;width:1px;height:1px;overflow:hidden;clip:rect(0 0 0 0);clip-path:inset(50%);white-space:nowrap}
:focus{outline:none}
:focus-visible{outline:3px solid var(--c);outline-offset:2px;box-shadow:0 0 0 2px #fff}
@media (forced-colors:active){.btn,.icon,select,.win{border-color:ButtonText}.btn{background:ButtonFace;color:ButtonText}:focus-visible{outline-color:Highlight}}
@media (prefers-reduced-motion:reduce){*{transition:none!important;animation:none!important;scroll-behavior:auto!important}}
`

const SVG_NS = 'http://www.w3.org/2000/svg'
export function icon(doc: Document, paths: string): SVGSVGElement {
  const svg = doc.createElementNS(SVG_NS, 'svg')
  for (const [k, v] of Object.entries({ viewBox: '0 0 24 24', 'aria-hidden': 'true', focusable: 'false', fill: 'none', stroke: 'currentColor', 'stroke-width': '2', 'stroke-linecap': 'round' })) {
    svg.setAttribute(k, v)
  }
  for (const d of paths.split('|')) {
    const path = doc.createElementNS(SVG_NS, 'path')
    path.setAttribute('d', d)
    svg.append(path)
  }
  return svg
}

const CROSS = 'M6 6l12 12|M18 6L6 18'
const MOVE = 'M12 3v18|M3 12h18|M9 6l3-3l3 3|M9 18l3 3l3-3|M6 9l-3 3l3 3|M18 9l3 3l-3 3'
const SIZE = 'M21 15l-6 6|M21 9l-12 12|M21 3L3 21'

/** A shadow root with the player's styles and accent colour; returns the element to build in. */
export function shadowRoot(host: HTMLElement, color: string): HTMLElement {
  host.setAttribute(SIGN_HOST_ATTR, '')
  const root = host.shadowRoot ?? host.attachShadow({ mode: 'open' })
  try {
    const sheet = new CSSStyleSheet()
    sheet.replaceSync(PLAYER_CSS)
    root.adoptedStyleSheets = [sheet]
  } catch {
    root.append(el(host.ownerDocument, 'style', {}, PLAYER_CSS))
  }
  const inner = el(host.ownerDocument, 'div', { class: 'root' })
  inner.style.setProperty('--c', color)
  inner.style.setProperty('--ch', darken(color))
  root.replaceChildren(inner)
  return inner
}

let players = 0

/** One video with its controls and written text. */
export class SignPlayer {
  readonly element: HTMLElement
  readonly video: HTMLVideoElement
  private readonly play: HTMLButtonElement
  private readonly full: HTMLButtonElement | null
  private readonly error: HTMLElement
  private readonly screen: HTMLElement

  constructor(private readonly doc: Document, readonly sign: SignVideo, private readonly t: Messages, note?: string) {
    const id = `p${++players}`
    this.video = el(doc, 'video', { preload: 'metadata', playsinline: true, 'aria-label': sign.title, lang: sign.lang || undefined })
    // Never by itself: no autoplay, no loop, and the muted state is the visitor's.
    this.video.autoplay = false
    this.video.loop = false
    let source = defaultSource(sign)
    this.video.src = sign.sources[source].src

    this.screen = el(doc, 'div', { class: 'screen' }, this.video)
    this.play = el(doc, 'button', { type: 'button', class: 'btn', id: `${id}-play` }, t.play)
    this.play.addEventListener('click', () => this.toggle())
    this.video.addEventListener('play', () => this.sync())
    this.video.addEventListener('pause', () => this.sync())
    this.video.addEventListener('ended', () => this.sync())
    this.video.addEventListener('click', () => this.toggle())
    this.error = el(doc, 'p', { class: 'error', role: 'status' })
    this.video.addEventListener('error', () => {
      this.error.textContent = t.videoFailed
    })

    const rate = el(doc, 'select', { id: `${id}-rate` })
    RATES.forEach((value) => rate.append(el(doc, 'option', { value, selected: value === 1 }, `${value} ×`)))
    rate.addEventListener('change', () => {
      this.video.playbackRate = Number(rate.value)
    })
    const controls: Node[] = [this.play, el(doc, 'span', { class: 'field' }, el(doc, 'label', { for: `${id}-rate` }, t.speed), rate)]

    if (sign.sources.length > 1) {
      const quality = el(doc, 'select', { id: `${id}-quality` })
      sign.sources.forEach((s, index) => quality.append(el(doc, 'option', { value: index, selected: index === source }, s.height ? `${s.height}p` : t.original)))
      quality.addEventListener('change', () => {
        const time = this.video.currentTime
        const playing = !this.video.paused
        source = Number(quality.value)
        this.video.src = sign.sources[source].src
        this.video.currentTime = time
        if (playing) void this.video.play().catch(() => undefined)
      })
      controls.push(el(doc, 'span', { class: 'field' }, el(doc, 'label', { for: `${id}-quality` }, t.quality), quality))
    }

    this.full = typeof this.screen.requestFullscreen === 'function' ? el(doc, 'button', { type: 'button', class: 'btn alt' }, t.fullscreen) : null
    if (this.full) {
      this.full.addEventListener('click', () => this.toggleFullscreen())
      doc.addEventListener('fullscreenchange', () => {
        if (this.full) this.full.textContent = this.isFullscreen() ? t.exitFullscreen : t.fullscreen
      })
      controls.push(this.full)
    }

    const parts: Node[] = [this.screen, el(doc, 'div', { class: 'bar' }, ...controls), this.error]
    if (note) parts.push(el(doc, 'p', { class: 'note' }, note))
    if (sign.interpreter) parts.push(el(doc, 'p', { class: 'note' }, t.interpreter.replace('{name}', sign.interpreter)))
    parts.push(el(doc, 'details', {}, el(doc, 'summary', {}, t.transcript), el(doc, 'p', { class: 'text' }, sign.transcript)))
    this.element = el(doc, 'div', { class: 'player' }, ...parts)
    this.sync()
  }

  toggle(): void {
    if (this.video.paused || this.video.ended) void this.start()
    else this.video.pause()
  }

  /** Plays; a browser that refuses says nothing, and the button keeps saying Play. */
  async start(): Promise<void> {
    try {
      await this.video.play()
    } catch {
      // Refused or not loaded; the error event reports a broken file.
    }
    this.sync()
  }

  private isFullscreen(): boolean {
    const root = this.screen.getRootNode() as ShadowRoot | Document
    return (root as ShadowRoot).fullscreenElement === this.screen || this.doc.fullscreenElement === this.screen
  }

  private toggleFullscreen(): void {
    if (this.isFullscreen()) void this.doc.exitFullscreen?.()
    else void this.screen.requestFullscreen?.().catch(() => undefined)
  }

  private sync(): void {
    this.play.textContent = this.video.paused || this.video.ended ? this.t.play : this.t.pause
  }

  destroy(): void {
    this.video.pause()
    this.video.removeAttribute('src')
    this.video.load?.()
  }
}

/** Keeps the sign-language video in step with a video of the page: play, pause, seeking and speed. */
export function follow(player: SignPlayer, main: HTMLVideoElement): () => void {
  const sign = player.video
  const align = () => {
    if (Math.abs(sign.currentTime - main.currentTime) > 0.3) sign.currentTime = main.currentTime
  }
  const handlers: [string, () => void][] = [
    ['play', () => { align(); void player.start() }],
    ['pause', () => sign.pause()],
    ['seeked', align],
    ['ratechange', () => { sign.playbackRate = main.playbackRate }],
    ['timeupdate', () => { if (!main.paused) align() }],
  ]
  for (const [type, handler] of handlers) main.addEventListener(type, handler)
  align()
  return () => handlers.forEach(([type, handler]) => main.removeEventListener(type, handler))
}

const WIDTHS = [320, 480, 640]
const STEP = 16

/**
 * A non-modal window with a player. It opens in the corner away from the toolbar button, can be
 * dragged by its move button and resized by its size button, or moved and resized with the arrow
 * keys on those buttons; a press on either steps to the next corner or size, for one pointer
 * without dragging. Escape closes it and focus goes back to where it was opened.
 */
export class SignWindow {
  readonly host: HTMLElement
  readonly player: SignPlayer
  private readonly win: HTMLElement
  private x = 0
  private y = 0
  private width: number
  private corner = 0
  private unfollow: (() => void) | null = null

  constructor(
    private readonly doc: Document,
    sign: SignVideo,
    t: Messages,
    options: { color: string; lang: string; position: 'left' | 'right'; opener?: HTMLElement | null; follow?: HTMLVideoElement | null; onClose?: () => void },
  ) {
    this.host = el(doc, 'div', { id: 'eqlio-sign-window', lang: options.lang, dir: 'ltr', 'data-window': true })
    const inner = shadowRoot(this.host, options.color)
    this.player = new SignPlayer(doc, sign, t, options.follow ? t.signWithVideo : undefined)
    const title = el(doc, 'h2', { id: 'w-title' }, `${t.sign}: ${sign.title}`)
    const move = el(doc, 'button', { type: 'button', class: 'icon move', 'aria-label': t.move, 'aria-describedby': 'w-hint' }, icon(doc, MOVE))
    const size = el(doc, 'button', { type: 'button', class: 'icon size', 'aria-label': t.resize, 'aria-describedby': 'w-hint' }, icon(doc, SIZE))
    const close = el(doc, 'button', { type: 'button', class: 'icon', id: 'w-close', 'aria-label': t.closeVideo }, icon(doc, CROSS))
    this.win = el(
      doc,
      'div',
      { class: 'win', role: 'dialog', 'aria-labelledby': 'w-title' },
      el(doc, 'div', { class: 'head' }, move, title, close),
      this.player.element,
      el(doc, 'p', { id: 'w-hint', class: 'sr' }, t.windowHint),
      el(doc, 'div', { class: 'foot' }, size),
    )
    inner.append(this.win)

    const view = doc.defaultView
    this.width = Math.min(WIDTHS[1], (view?.innerWidth ?? 800) - 16)
    // The toolbar button sits in one bottom corner; the window starts in the other.
    this.corner = options.position === 'left' ? 3 : 2

    close.addEventListener('click', () => this.close(options.opener, options.onClose))
    this.win.addEventListener('keydown', (e) => {
      if (e.key === 'Escape' && !this.doc.fullscreenElement) {
        e.preventDefault()
        e.stopPropagation()
        this.close(options.opener, options.onClose)
      }
    })
    this.drag(move, (dx, dy) => this.moveBy(dx, dy), () => this.nextCorner())
    this.drag(size, (dx) => this.resizeBy(dx), () => this.nextSize())
    view?.addEventListener('resize', () => this.apply())

    if (options.follow) this.unfollow = follow(this.player, options.follow)
    doc.body.append(this.host)
    // Placed once it has a size; opening the written text may make it taller, so it is kept in view.
    this.place()
    this.win.querySelector('details')?.addEventListener('toggle', () => this.apply())
    move.focus()
  }

  /** Pointer drags call `by` with the movement; arrow keys move by a step; a press without movement calls `step`. */
  private drag(button: HTMLButtonElement, by: (dx: number, dy: number) => void, step: () => void): void {
    let last: { x: number; y: number } | null = null
    let moved = false
    button.addEventListener('pointerdown', (e) => {
      last = { x: e.clientX, y: e.clientY }
      moved = false
      button.setPointerCapture?.(e.pointerId)
    })
    button.addEventListener('pointermove', (e) => {
      if (!last) return
      const dx = e.clientX - last.x
      const dy = e.clientY - last.y
      if (!moved && Math.abs(dx) + Math.abs(dy) < 4) return
      moved = true
      last = { x: e.clientX, y: e.clientY }
      by(dx, dy)
    })
    const end = () => {
      last = null
    }
    button.addEventListener('pointerup', end)
    button.addEventListener('pointercancel', end)
    button.addEventListener('click', () => {
      if (!moved) step()
      moved = false
    })
    button.addEventListener('keydown', (e) => {
      const amount = e.shiftKey ? STEP * 4 : STEP
      const keys: Record<string, [number, number]> = { ArrowLeft: [-amount, 0], ArrowRight: [amount, 0], ArrowUp: [0, -amount], ArrowDown: [0, amount] }
      const delta = keys[e.key]
      if (!delta) return
      e.preventDefault()
      by(delta[0], delta[1])
    })
  }

  private bounds(): { w: number; h: number } {
    const view = this.doc.defaultView
    return { w: view?.innerWidth ?? 1024, h: view?.innerHeight ?? 768 }
  }

  private place(): void {
    // The width first: the height follows from it.
    this.apply()
    const { w, h } = this.bounds()
    const height = this.win.offsetHeight || this.width * 0.75
    this.x = this.corner === 0 || this.corner === 3 ? 8 : w - this.width - 8
    this.y = this.corner < 2 ? 8 : h - height - 8
    this.apply()
  }

  private nextCorner(): void {
    this.corner = (this.corner + 1) % 4
    this.place()
  }

  private nextSize(): void {
    const index = WIDTHS.findIndex((width) => width > this.width + 1)
    this.resizeBy((index < 0 ? WIDTHS[0] : WIDTHS[index]) - this.width)
  }

  private moveBy(dx: number, dy: number): void {
    this.x += dx
    this.y += dy
    this.apply()
  }

  private resizeBy(dx: number): void {
    this.width += dx
    this.apply()
  }

  /** Keeps the window inside the viewport and at least 240 pixels wide. */
  private apply(): void {
    const { w, h } = this.bounds()
    this.width = Math.round(Math.max(Math.min(240, w - 16), Math.min(this.width, w - 16, 960)))
    const height = this.win.offsetHeight || this.width * 0.75
    this.x = Math.round(Math.max(8, Math.min(this.x, w - this.width - 8)))
    this.y = Math.round(Math.max(8, Math.min(this.y, h - Math.min(height, h - 16) - 8)))
    this.win.style.left = `${this.x}px`
    this.win.style.top = `${this.y}px`
    this.win.style.width = `${this.width}px`
  }

  close(opener?: HTMLElement | null, onClose?: () => void): void {
    this.unfollow?.()
    this.player.destroy()
    this.host.remove()
    onClose?.()
    opener?.focus()
  }
}

/**
 * Fills every element with data-eqlio-sign-video="<video id>" with a player of that video from the
 * list at its data-manifest (or the script's data-sign-language). Used by the embeddable player page
 * and by sites that place a player in their own page.
 */
export async function mountPlayers(
  doc: Document,
  defaultManifest: string | null,
  t: Messages,
  color: string,
  load: (address: string) => Promise<SignVideo[]>,
): Promise<number> {
  const slots = [...doc.querySelectorAll<HTMLElement>('[data-eqlio-sign-video]')]
  const lists = new Map<string, Promise<SignVideo[]>>()
  let mounted = 0
  for (const slot of slots) {
    const address = slot.dataset.manifest || defaultManifest
    if (!address || slot.dataset.eqlioMounted) continue
    slot.dataset.eqlioMounted = 'true'
    if (!lists.has(address)) lists.set(address, load(address))
    const sign = (await lists.get(address)!).find((v) => v.id === slot.dataset.eqlioSignVideo)
    const host = el(doc, 'div')
    slot.append(host)
    const inner = shadowRoot(host, color)
    if (!sign) {
      inner.append(el(doc, 'p', { class: 'error', role: 'status' }, t.videoFailed))
      continue
    }
    const player = new SignPlayer(doc, sign, t)
    inner.append(el(doc, 'section', { 'aria-labelledby': `t-${sign.id}` }, el(doc, 'h2', { id: `t-${sign.id}` }, `${t.sign}: ${sign.title}`), player.element))
    mounted++
  }
  return mounted
}
