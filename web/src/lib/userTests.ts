import type { AssistiveTechnologyKind } from '@/api'

/**
 * Common combinations of assistive technology, browser and operating system, offered to fill in a new test session.
 * Product names stay as their makers write them; only "keyboard only" is translated.
 */
export interface TestCombination {
  key: string
  assistiveTechnology: AssistiveTechnologyKind
  name: string
  browser: string
  operatingSystem: string
  device: 'computer' | 'phone'
}

export const testCombinations: TestCombination[] = [
  { key: 'nvdaFirefox', assistiveTechnology: 'screenReader', name: 'NVDA', browser: 'Firefox', operatingSystem: 'Windows', device: 'computer' },
  { key: 'nvdaChrome', assistiveTechnology: 'screenReader', name: 'NVDA', browser: 'Chrome', operatingSystem: 'Windows', device: 'computer' },
  { key: 'jawsChrome', assistiveTechnology: 'screenReader', name: 'JAWS', browser: 'Chrome', operatingSystem: 'Windows', device: 'computer' },
  { key: 'narratorEdge', assistiveTechnology: 'screenReader', name: 'Narrator', browser: 'Edge', operatingSystem: 'Windows', device: 'computer' },
  { key: 'voiceOverMac', assistiveTechnology: 'screenReader', name: 'VoiceOver', browser: 'Safari', operatingSystem: 'macOS', device: 'computer' },
  { key: 'voiceOverIos', assistiveTechnology: 'screenReader', name: 'VoiceOver', browser: 'Safari', operatingSystem: 'iOS', device: 'phone' },
  { key: 'talkBack', assistiveTechnology: 'screenReader', name: 'TalkBack', browser: 'Chrome', operatingSystem: 'Android', device: 'phone' },
  { key: 'zoomText', assistiveTechnology: 'magnifier', name: 'ZoomText', browser: 'Chrome', operatingSystem: 'Windows', device: 'computer' },
  { key: 'windowsMagnifier', assistiveTechnology: 'magnifier', name: 'Windows Magnifier', browser: 'Edge', operatingSystem: 'Windows', device: 'computer' },
  { key: 'macZoom', assistiveTechnology: 'magnifier', name: 'Zoom', browser: 'Safari', operatingSystem: 'macOS', device: 'computer' },
  { key: 'dragon', assistiveTechnology: 'voiceControl', name: 'Dragon', browser: 'Chrome', operatingSystem: 'Windows', device: 'computer' },
  { key: 'voiceControlIos', assistiveTechnology: 'voiceControl', name: 'Voice Control', browser: 'Safari', operatingSystem: 'iOS', device: 'phone' },
  { key: 'switchAccess', assistiveTechnology: 'switchAccess', name: 'Switch Access', browser: 'Chrome', operatingSystem: 'Android', device: 'phone' },
  { key: 'keyboardOnly', assistiveTechnology: 'none', name: '', browser: 'Chrome', operatingSystem: 'Windows', device: 'computer' },
]

/** Ready-made tasks that suit every combination; their titles are in `userTests.templates.<key>`. */
export const taskTemplates = ['signIn', 'search', 'form', 'navigation'] as const
export type TaskTemplate = (typeof taskTemplates)[number]
