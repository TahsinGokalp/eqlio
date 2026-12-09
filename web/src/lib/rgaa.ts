import data from '@/rgaa/criteria.json'

/**
 * France's RGAA in the interface (see docs/rgaa.md): its criteria, topics and tests, in French as the referential
 * publishes them. An audit under the RGAA addresses a criterion as `RGAA-1.1`; issues and the issue filter use the plain
 * number `1.1`.
 */

export interface RgaaTest {
  number: string
  text: string
  conditions?: string[]
}

export interface RgaaCriterion {
  number: string
  title: string
  /** The WCAG success criteria the criterion maps to. */
  wcag: string[]
  tests: RgaaTest[]
}

export interface RgaaTopic {
  number: number
  title: string
  criteria: RgaaCriterion[]
}

export const rgaa = data as {
  version: string
  wcagVersion: string
  source: string
  licence: string
  licenceUrl: string
  attribution: string
  topics: RgaaTopic[]
}

/** How an audit addresses a criterion: `RGAA-1.1`. */
export const rgaaKeyPrefix = 'RGAA-'

/** Every criterion, in the referential's order. */
export const rgaaCriteria: RgaaCriterion[] = rgaa.topics.flatMap((topic) => topic.criteria)

/** Whether a number is an RGAA criterion as an audit addresses it, such as `RGAA-1.1`. */
export function isRgaaKey(number: string): boolean {
  return number.startsWith(rgaaKeyPrefix)
}

/** The criterion of a number, given as `RGAA-1.1` or `1.1`; undefined when there is none. */
export function findRgaa(number: string): RgaaCriterion | undefined {
  const plain = isRgaaKey(number) ? number.slice(rgaaKeyPrefix.length) : number
  return rgaaCriteria.find((criterion) => criterion.number === plain)
}

/** The topic a criterion belongs to. */
export function rgaaTopic(number: string): RgaaTopic | undefined {
  const plain = isRgaaKey(number) ? number.slice(rgaaKeyPrefix.length) : number
  return rgaa.topics.find((topic) => topic.criteria.some((criterion) => criterion.number === plain))
}

/**
 * A text of the referential split into plain text and code: the tests mark element and attribute names with
 * backticks (`<img>`), which the interface shows as code.
 */
export function rgaaTextParts(text: string): { code: boolean; text: string }[] {
  return text
    .split('`')
    .map((part, index) => ({ code: index % 2 === 1, text: part }))
    .filter((part) => part.text !== '')
}

/** The `lang` attribute French text needs in the interface: none when the interface is French itself. */
export function frenchLang(locale: string): 'fr' | undefined {
  return locale === 'fr' ? undefined : 'fr'
}

/** The WCAG success criteria a criterion maps to, as a list: `1.1.1, 4.1.2`. */
export function rgaaWcag(number: string): string {
  return findRgaa(number)?.wcag.join(', ') ?? ''
}
