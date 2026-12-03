import { toolbarFeatures, type ToolbarScriptInfo, type ToolbarSettings } from '@/api'
import { contrastRatio, parseHex } from '@/lib/contrast'

/** White text on the colour, and the colour as text on white, need this ratio (WCAG 1.4.3). */
export const toolbarMinContrast = 4.5

/** The lower-case `#rrggbb` form, or null when the text is not a colour. */
export function normalizeColor(value: string): string | null {
  const colour = parseHex(value)
  if (!colour) {
    return null
  }
  const hex = (channel: number) => Math.round(channel * 255).toString(16).padStart(2, '0')
  return `#${hex(colour.r)}${hex(colour.g)}${hex(colour.b)}`
}

/** The contrast of the colour against white, or null when it is not a colour. */
export function contrastWithWhite(value: string): number | null {
  const colour = parseHex(value)
  return colour ? contrastRatio(colour, { r: 1, g: 1, b: 1, a: 1 }) : null
}

/** The attributes that carry the settings; `data-features` only when some are left out. */
function dataAttributes(settings: ToolbarSettings): string[] {
  const attributes = [
    `data-position="${settings.position}"`,
    `data-color="${normalizeColor(settings.color) ?? settings.color}"`,
    `data-lang="${settings.language}"`,
  ]
  const features = toolbarFeatures.filter((feature) => settings.features.includes(feature))
  if (features.length > 0 && features.length < toolbarFeatures.length) {
    attributes.push(`data-features="${features.join(' ')}"`)
  }
  return attributes
}

/** The script tag that loads the toolbar from this installation, with its integrity value. */
export function hostedEmbed(settings: ToolbarSettings, script: ToolbarScriptInfo, origin: string): string {
  return [
    `<script src="${origin}${script.path}"`,
    `  integrity="${script.integrity}"`,
    `  crossorigin="anonymous" defer`,
    `  ${dataAttributes(settings).join(' ')}></script>`,
  ].join('\n')
}

/** The script tag for a copy of the file the site hosts itself; it asks this installation for nothing. */
export function selfHostedEmbed(settings: ToolbarSettings, script: ToolbarScriptInfo): string {
  return [
    `<script src="/eqlio-toolbar.js"`,
    `  integrity="${script.integrity}" defer`,
    `  ${dataAttributes(settings).join(' ')}></script>`,
  ].join('\n')
}
