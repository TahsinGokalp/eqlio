import { ref } from 'vue'
import { api, type Appearance } from '@/api'
import { defaultPalette, deriveTheme, isUsableColor, normalizeHex, paletteColors, paletteIds, themeCss } from '@/lib/palette'

/**
 * The installation's theme colour. It is loaded from the API when the app starts and again whenever the tab comes
 * back into view, so a change made in another session shows without a reload. The last known value is kept in the
 * browser, so a reload starts in the right colour before the API answers.
 */

const storageKey = 'eqlio.appearance'
const styleId = 'eqlio-theme-colour'

export const defaultAppearance: Appearance = { palette: defaultPalette, customColor: null }

export const appearance = ref<Appearance>(saved())

function isAppearance(value: unknown): value is Appearance {
  const candidate = value as Appearance | null
  return (
    !!candidate &&
    (paletteIds.includes(candidate.palette as never) ||
      (candidate.palette === 'custom' && typeof candidate.customColor === 'string'))
  )
}

function saved(): Appearance {
  try {
    const value = JSON.parse(localStorage.getItem(storageKey) ?? 'null')
    return isAppearance(value) ? value : defaultAppearance
  } catch {
    return defaultAppearance
  }
}

/** The light-theme colour of a setting; anything unusable falls back to the default palette. */
export function colorOf(setting: Appearance): string {
  if (setting.palette === 'custom') {
    const hex = normalizeHex(setting.customColor ?? '')
    return hex && isUsableColor(hex) ? hex : paletteColors[defaultPalette]
  }
  return paletteColors[setting.palette] ?? paletteColors[defaultPalette]
}

/** Puts the colour on the page at once; the default palette is already in style.css. */
export function applyAppearance(setting: Appearance) {
  appearance.value = setting
  localStorage.setItem(storageKey, JSON.stringify(setting))

  const colour = colorOf(setting)
  let style = document.getElementById(styleId)
  if (colour === paletteColors[defaultPalette]) {
    style?.remove()
    return
  }
  if (!style) {
    style = document.createElement('style')
    style.id = styleId
    document.head.appendChild(style)
  }
  style.textContent = themeCss(deriveTheme(colour))
}

export async function loadAppearance() {
  try {
    applyAppearance(await api.getAppearance())
  } catch {
    // Keep the colour in use; the panel works the same in any palette.
  }
}

let following = false

/** Loads the colour now and again whenever the tab becomes visible. */
export function followAppearance() {
  void loadAppearance()
  if (following) {
    return
  }
  following = true
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible') {
      void loadAppearance()
    }
  })
}

applyAppearance(appearance.value)
