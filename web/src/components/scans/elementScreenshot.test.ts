import { mount } from '@vue/test-utils'
import { afterEach, describe, expect, it } from 'vitest'
import type { ScreenshotSkip } from '@/api'
import ElementScreenshot from '@/components/scans/ElementScreenshot.vue'
import { i18n, setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'

const element = { id: 7, selector: 'div.card', hasScreenshot: true, hasBeforeScreenshot: true, screenshotSkip: null as ScreenshotSkip | null }

function render(ruleId: string, props: Partial<typeof element> = {}) {
  return mount(ElementScreenshot, {
    props: { scanId: 's1', ruleId, rule: 'Text must stay readable', element: { ...element, ...props } },
    global: { plugins: [i18n] },
    attachTo: document.body,
  })
}

describe('element screenshot', () => {
  afterEach(() => {
    document.body.innerHTML = ''
    setLocale('en')
  })

  it('shows a layout finding before and after the change, each captioned', async () => {
    const wrapper = render('layout-text-spacing')

    const figures = wrapper.findAll('figure')
    expect(figures.map((f) => f.find('figcaption').text())).toEqual(['Before', 'With wider text spacing'])
    expect(wrapper.get('[data-testid="element-screenshot-before"]').attributes('src')).toBe('/api/scans/s1/issues/7/screenshot/before')
    expect(wrapper.get('[data-testid="element-screenshot"]').attributes('src')).toBe('/api/scans/s1/issues/7/screenshot')
    expect(wrapper.get('[data-testid="element-screenshot-before"]').attributes('alt')).toContain('div.card')
    // Mounted alone, without the page's title and landmarks.
    const ownViolations = (await axeViolations()).filter((v) => !/^(document-title|region):/.test(v))
    expect(ownViolations).toEqual([])
  })

  it('names the change of each layout rule in every language', () => {
    for (const code of ['en', 'tr', 'de'] as const) {
      setLocale(code)
      for (const rule of ['layout-reflow', 'layout-resize-text', 'layout-text-spacing']) {
        const caption = render(rule).findAll('figcaption')[1]!.text()
        expect(caption).not.toBe(i18n.global.t('results.screenshot.afterOther'))
        document.body.innerHTML = ''
      }
    }
  })

  it('shows one screenshot without a before, and why there is none', () => {
    expect(render('target-size', { hasBeforeScreenshot: false }).findAll('img')).toHaveLength(1)
    document.body.innerHTML = ''
    expect(render('target-size', { hasScreenshot: false, hasBeforeScreenshot: false, screenshotSkip: 'hidden' }).text()).toBe(
      'No screenshot: the element is not visible on the page.',
    )
  })
})
