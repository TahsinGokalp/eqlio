import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { criterionLabel, isManualClause, itemTitle } from '@/lib/en301549'
import { audit, fakeApi, mountApp, project } from '@/test/app'
import { axeViolations } from '@/test/axe'

const pages = [{ url: 'https://example.com/', title: 'Home', pageType: 'home' as const, reason: 'suggested' as const, note: null }]
const bitvAudit = () =>
  audit({
    standard: 'bitv',
    checklistVersion: '3.2.1',
    wcagVersion: '2.1',
    status: 'inProgress',
    sample: { scanId: null, seed: null, randomCount: null, frozenAt: '2026-12-04T11:00:00Z', frozenBy: 'admin@example.com', pages, changes: [] },
  })
const base = `/projects/${project.id}/audits/${audit().id}`

describe('BITV 2.0 test steps', { timeout: 30_000 }, () => {
  it('names test steps with their WCAG criterion', () => {
    expect(itemTitle({ number: '9.1.1.1a', name: 'Image controls have a text alternative', level: 'A', clause: '9.1.1.1', step: '9.1.1.1a' })).toBe(
      '9.1.1.1a Image controls have a text alternative · WCAG 1.1.1',
    )
    expect(itemTitle({ number: '1.4.3', name: 'Contrast (Minimum)', level: 'AA', clause: '9.1.4.3', step: '9.1.4.3' })).toBe('9.1.4.3 Contrast (Minimum) · WCAG 1.4.3')
    expect(itemTitle({ number: 'BITV-4.1', name: 'German Sign Language', level: '', clause: null, step: 'BITV-4.1' })).toBe('BITV-4.1 German Sign Language')
    expect(isManualClause({ number: 'BITV-4.1', name: 'German Sign Language', level: '', clause: null, step: 'BITV-4.1' })).toBe(true)
    expect(criterionLabel({ number: 'BITV-4.1', name: 'German Sign Language', level: '' })).toBe('BITV-4.1')
  })

  it('is chosen when an audit is started, with a version of EN 301 549 and a note that it is no test mark', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp(`/projects/${project.id}/audits`, api)
    await wrapper.find('#audit-new-name').setValue('BITV audit')
    await wrapper.find('#audit-new-standard-3').setValue(true)
    await flushPromises()
    expect(wrapper.find('#audit-new-version').exists()).toBe(false)
    expect(wrapper.findAll('input[name="audit-new-en-version"]').map((input) => input.attributes('value'))).toEqual(['3.2.1', '4.1.1'])
    expect(wrapper.find('[data-testid="audit-new-bitv-note"]').text()).toContain('no test mark or certificate')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="audit-new-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((call) => call.method === 'POST' && call.path === `/api/projects/${project.id}/audits`)?.body).toMatchObject({
      standard: 'bitv',
      checklistVersion: '3.2.1',
      wcagVersion: '2.1',
      wcagLevel: 'AA',
    })
    expect(wrapper.find('[data-testid="audit-summary"]').text()).toContain('BITV 2.0 test steps (EN 301 549 V3.2.1)')
  })

  it('shows the checklist, a check of BITV 2.0 with its guide and the results table in step order', async () => {
    const { wrapper } = await mountApp(`${base}/checklist`, fakeApi({ audits: { [project.id]: [bitvAudit()] } }))
    const items = wrapper.findAll('[data-testid="checklist-item"]')
    expect(items.map((item) => item.find('h3 a').text())).toEqual([
      '9.1.1.1a Image controls have a text alternative · WCAG 1.1.1',
      '9.1.4.3 Contrast (Minimum) · WCAG 1.4.3',
      '12.1.1 Accessibility and compatibility features',
      'BITV-4.2 Explanations in Easy Language on the home page',
    ])
    expect(items[3]!.text()).toContain('Checked by hand only, no WCAG counterpart')
    expect(await axeViolations()).toEqual([])

    await items[3]!.find('h3 a').trigger('click')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('BITV-4.2 Explanations in Easy Language on the home page')
    expect(wrapper.find('[data-testid="criterion-guide"]').text()).toContain('Easy Language (Leichte Sprache)')
    expect(await axeViolations()).toEqual([])
    wrapper.unmount()

    const results = await mountApp(`${base}/results`, fakeApi({ audits: { [project.id]: [bitvAudit()] } }))
    expect(results.wrapper.find('[data-testid="audit-results-table"] thead th').text()).toBe('Test step')
    expect(results.wrapper.text()).toContain('BITV 2.0 test steps (EN 301 549 V3.2.1) · WCAG 2.1 AA')
    expect(await axeViolations()).toEqual([])
  })

  it('reads in Turkish, German and French', async () => {
    const { wrapper } = await mountApp(`${base}/results`, fakeApi({ audits: { [project.id]: [bitvAudit()] } }))
    for (const [locale, column, standard] of [
      ['tr', 'Test adımı', 'BITV 2.0 test adımları (EN 301 549 V3.2.1)'],
      ['de', 'Prüfschritt', 'Prüfschritte nach BITV 2.0 (EN 301 549 V3.2.1)'],
      ['fr', 'Étape de test', 'Étapes de test BITV 2.0 (EN 301 549 V3.2.1)'],
    ] as const) {
      await setLocale(locale)
      await flushPromises()
      expect(wrapper.find('[data-testid="audit-results-table"] thead th').text()).toBe(column)
      expect(wrapper.text()).toContain(standard)
      expect(await axeViolations()).toEqual([])
    }
    await setLocale('en')
  })
})
