import type { GuideId } from './guides'

/**
 * Whose job an issue usually is, by rule: the guides an issue page points to. The first guide is the role that
 * usually fixes it; others can help. Every rule a guide links to lists that guide (a test checks this), so the
 * hint always leads to a guide that covers the issue.
 */
const developer: GuideId[] = ['developer']

const roles: Record<string, GuideId[]> = {
  // decided in the design: colours, sizes, focus state, motion, layout
  'color-contrast': ['designer', 'developer'],
  'color-contrast-enhanced': ['designer', 'developer'],
  'link-in-text-block': ['designer', 'developer'],
  'target-size': ['designer', 'developer'],
  'layout-target-size': ['designer', 'developer'],
  'layout-target-size-enhanced': ['designer', 'developer'],
  'keyboard-focus-visible': ['designer', 'developer'],
  'keyboard-focus-obscured': ['developer', 'designer'],
  'layout-reflow': ['designer', 'developer'],
  'layout-resize-text': ['designer', 'developer'],
  'layout-text-spacing': ['designer', 'developer'],
  'meta-viewport': ['developer', 'designer'],
  blink: ['designer', 'developer'],
  marquee: ['designer', 'developer'],
  // written by editors: titles, headings, text alternatives, links, tables, language, media
  'document-title': ['content-editor', 'developer'],
  'page-has-heading-one': ['content-editor', 'developer'],
  'heading-order': ['content-editor', 'developer'],
  'empty-heading': ['content-editor', 'developer'],
  'image-alt': ['content-editor', 'developer'],
  'image-redundant-alt': ['content-editor', 'developer'],
  'role-img-alt': ['content-editor', 'developer'],
  'svg-img-alt': ['content-editor', 'developer'],
  'link-name': ['content-editor', 'developer'],
  'identical-links-same-purpose': ['content-editor', 'developer'],
  'th-has-data-cells': ['content-editor', 'developer'],
  'td-headers-attr': ['content-editor', 'developer'],
  'empty-table-header': ['content-editor', 'developer'],
  'valid-lang': ['content-editor', 'developer'],
  'html-has-lang': ['developer', 'content-editor'],
  'video-caption': ['content-editor', 'developer'],
  'no-autoplay-audio': ['content-editor', 'designer', 'developer'],
}

/** The guides for a rule, the role that usually fixes it first. Code and markup issues are the developer's. */
export function guidesForRule(ruleId: string): GuideId[] {
  return roles[ruleId] ?? developer
}

/** The rules given a role here; every other rule is the developer's. */
export const rulesWithRoles = Object.keys(roles)
