/** Helpers for the trend charts, which are drawn as SVG without a chart library. */

export type Marker = 'circle' | 'square' | 'triangle' | 'diamond'

export type Pattern = 'solid' | 'hatch' | 'dots'

/** A round number at or above `value`, for the top of a value axis: 1, 2 or 5 times a power of ten, at least 4. */
export function niceMax(value: number): number {
  if (value <= 4) {
    return 4
  }
  const power = 10 ** Math.floor(Math.log10(value))
  const step = [1, 2, 2.5, 5, 10].find((factor) => factor * power >= value)!
  return step * power
}

/** Up to five evenly spaced whole numbers from 0 to `max`, both included. */
export function ticks(max: number): number[] {
  const parts = max % 4 === 0 ? 4 : max % 5 === 0 ? 5 : max % 2 === 0 ? 2 : 1
  return [...Array(parts + 1).keys()].map((index) => Math.round((max / parts) * index))
}

/** An SVG path of a marker of radius `r` centred on (`x`, `y`). */
export function shapePath(marker: Marker, x: number, y: number, r: number): string {
  switch (marker) {
    case 'square': {
      const s = r * 0.85
      return `M${x - s},${y - s}h${2 * s}v${2 * s}h${-2 * s}Z`
    }
    case 'triangle': {
      const s = r * 1.15
      return `M${x},${y - s}L${x + s},${y + s * 0.8}L${x - s},${y + s * 0.8}Z`
    }
    case 'diamond': {
      const s = r * 1.2
      return `M${x},${y - s}L${x + s},${y}L${x},${y + s}L${x - s},${y}Z`
    }
    default:
      return `M${x - r},${y}a${r},${r} 0 1,0 ${2 * r},0a${r},${r} 0 1,0 ${-2 * r},0`
  }
}

export type TrendRange = '30d' | '90d' | '12m' | 'all'

export const trendRanges: TrendRange[] = ['30d', '90d', '12m', 'all']

/** The start of a range that ends now, as an ISO 8601 time; undefined for all scans. */
export function rangeStart(range: TrendRange, now = new Date()): string | undefined {
  const start = new Date(now)
  switch (range) {
    case '30d':
      start.setDate(start.getDate() - 30)
      break
    case '90d':
      start.setDate(start.getDate() - 90)
      break
    case '12m':
      start.setFullYear(start.getFullYear() - 1)
      break
    default:
      return undefined
  }
  return start.toISOString()
}
