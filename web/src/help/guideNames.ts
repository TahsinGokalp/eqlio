import type { GuideId } from './guides'

/** The message key part of a guide: `guides.name.<key>`, `guides.hint.<key>`. */
export function guideKey(guideId: GuideId): 'developer' | 'designer' | 'contentEditor' {
  return guideId === 'content-editor' ? 'contentEditor' : guideId
}
