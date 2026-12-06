import { formatLocale } from './localeFormats'

/** Helpers shared by the audit pages. */

export const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2'

/** Today in the browser's time zone, as yyyy-mm-dd. */
export function today(): string {
  const now = new Date()
  const pad = (value: number) => String(value).padStart(2, '0')
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`
}

/** A yyyy-mm-dd date in the interface language, without moving it to another day in any time zone. */
export function formatAuditDate(date: string, locale: string): string {
  const [year, month, day] = date.split('-').map(Number)
  return new Intl.DateTimeFormat(formatLocale(locale), { dateStyle: 'medium', timeZone: 'UTC' }).format(
    new Date(Date.UTC(year ?? 1970, (month ?? 1) - 1, day ?? 1)),
  )
}
