import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import type { AuditLogEntry, UserRole } from '@/api'
import { setLocale } from '@/i18n'
import { auditLogText, changedFields } from '@/lib/auditLog'
import { axeViolations } from '@/test/axe'
import { fakeApi, mountApp, user } from '@/test/app'

function entry(overrides: Partial<AuditLogEntry>): AuditLogEntry {
  return {
    id: 1,
    at: '2026-12-05T10:00:00Z',
    kind: 'signedIn',
    actorEmail: 'admin@example.com',
    actorTokenName: null,
    ipAddress: '203.0.113.7',
    targetEmail: 'admin@example.com',
    projectId: null,
    projectName: null,
    recordType: 'user',
    recordId: user.id,
    detail: 'password',
    before: null,
    after: null,
    ...overrides,
  }
}

const entries: AuditLogEntry[] = [
  entry({
    id: 4,
    kind: 'projectChanged',
    actorTokenName: 'Deploy pipeline',
    targetEmail: null,
    projectId: 'p1',
    projectName: 'Web shop',
    recordType: 'project',
    recordId: 'p1',
    detail: 'Web shop: schedule',
    before: '{"schedule.frequency":"off"}',
    after: '{"schedule.frequency":"daily"}',
  }),
  entry({ id: 3, kind: 'signInFailed', actorEmail: null, targetEmail: null, recordType: null, recordId: null, detail: 'unknown account' }),
  entry({ id: 2, kind: 'roleChanged', actorEmail: 'owner@example.com', targetEmail: 'member@example.org', detail: 'member → admin', ipAddress: null }),
  entry({ id: 1, kind: 'scanDeleted', targetEmail: null, projectId: 'gone', recordType: 'scan', recordId: 's1', detail: null, before: '{"pages":12}' }),
]

function asRole(role: UserRole) {
  return fakeApi({ user: { ...user, role }, auditLog: entries })
}

describe('the audit log', () => {
  it('is in the side menu for administrators and owners only', async () => {
    for (const role of ['admin', 'owner'] as const) {
      const { wrapper } = await mountApp('/', asRole(role))
      const link = wrapper.findAll('nav[aria-label="Main"] a').find((a) => a.text() === 'Audit log')
      expect(link?.attributes('href')).toBe('/settings/audit-log')
    }
    for (const role of ['member', 'viewer'] as const) {
      const { wrapper } = await mountApp('/', asRole(role))
      expect(wrapper.findAll('nav[aria-label="Main"] a').map((a) => a.text())).not.toContain('Audit log')
    }
  })

  it('tells members and viewers the page is not for them and loads nothing', async () => {
    for (const role of ['member', 'viewer'] as const) {
      const api = asRole(role)
      const { wrapper } = await mountApp('/settings/audit-log', api)
      expect(wrapper.find('[data-testid="audit-log-list"]').exists()).toBe(false)
      expect(api.calls.some((call) => call.path.startsWith('/api/audit-log'))).toBe(false)
      expect(wrapper.find('h1').text()).not.toBe('Audit log')
    }
  })

  it('lists who did what and when, with the token, address, record and changed fields', async () => {
    const { wrapper } = await mountApp('/settings/audit-log', asRole('admin'))
    expect(wrapper.find('h1').text()).toBe('Audit log')
    expect(wrapper.find('[data-testid="audit-log-count"]').text()).toBe('4 entries')

    const items = wrapper.findAll('[data-testid="audit-log-entry"]')
    expect(items).toHaveLength(2)
    expect(items[0]!.find('h3').text()).toBe('Changed the scan schedule of the project Web shop')
    expect(items[0]!.text()).toContain('admin@example.com, with the API token Deploy pipeline')
    expect(items[0]!.text()).toContain('203.0.113.7')
    expect(items[0]!.text()).toContain('Project p1')
    const changes = items[0]!.find('[data-testid="audit-log-changes"]')
    expect(changes.find('summary').text()).toBe('Show the changed field (1)')
    expect(changes.text()).toContain('schedule.frequency')
    expect(changes.text()).toContain('Before: off')
    expect(changes.text()).toContain('After: daily')
    expect(items[1]!.find('h3').text()).toBe('Failed sign-in (unknown account)')
    expect(items[1]!.text()).toContain('Nobody signed in')

    expect(await axeViolations()).toEqual([])
  })

  it('pages through the entries and moves focus to the list', async () => {
    const { wrapper } = await mountApp('/settings/audit-log', asRole('owner'))
    expect(wrapper.find('nav[aria-label="Pages of the audit log"]').text()).toContain('Page 1 of 2')
    await wrapper.find('[data-testid="audit-log-next"]').trigger('click')
    await flushPromises()
    const items = wrapper.findAll('[data-testid="audit-log-entry"]')
    expect(items[0]!.find('h3').text()).toBe('Changed the role of member@example.org: Member → Administrator')
    expect(items[0]!.text()).toContain('Not recorded')
    expect(items[1]!.find('h3').text()).toBe('Deleted a scan')
    expect(items[1]!.text()).toContain('Deleted project')
    expect(document.activeElement?.id).toBe('audit-log-entries-heading')
  })

  it('filters by who and event, and the download follows the filters', async () => {
    const api = asRole('admin')
    const { wrapper } = await mountApp('/settings/audit-log', api)
    const actors = wrapper.find('[data-testid="audit-log-actor"]').findAll('option').map((o) => o.text())
    expect(actors).toEqual(['Anyone', 'admin@example.com', 'owner@example.com'])

    await wrapper.find('[data-testid="audit-log-actor"]').setValue('owner@example.com')
    await flushPromises()
    expect(wrapper.find('[data-testid="audit-log-count"]').text()).toBe('1 entry')
    expect(wrapper.find('[data-testid="audit-log-csv"]').attributes('href')).toBe('/api/audit-log/csv?actor=owner%40example.com')

    await wrapper.find('[data-testid="audit-log-actor"]').setValue('')
    await wrapper.find('[data-testid="audit-log-kind"]').setValue('signedIn,signInFailed,passwordChanged')
    await flushPromises()
    expect(wrapper.find('[data-testid="audit-log-count"]').text()).toBe('1 entry')
    expect(api.calls.at(-1)?.path).toBe('/api/audit-log?kind=signedIn%2CsignInFailed%2CpasswordChanged&page=1')

    await wrapper.find('[data-testid="audit-log-from"]').setValue('2026-12-01')
    await wrapper.find('[data-testid="audit-log-to"]').setValue('2026-12-05')
    await flushPromises()
    const query = new URLSearchParams(api.calls.at(-1)!.path.split('?')[1])
    expect(new Date(query.get('from')!).getDate()).toBe(1)
    // The end date counts as a whole day: the filter ends at the start of the next one.
    expect(new Date(query.get('to')!).getDate()).toBe(6)
  })

  it('saves the retention period and the address setting, and checks the number first', async () => {
    const api = asRole('admin')
    const { wrapper } = await mountApp('/settings/audit-log', api)
    const days = wrapper.find('#audit-log-keep-days')
    expect((days.element as HTMLInputElement).value).toBe('365')
    expect((wrapper.find('#audit-log-store-ip').element as HTMLInputElement).checked).toBe(true)

    await days.setValue('10')
    await wrapper.find('[data-testid="audit-log-settings"]').trigger('submit')
    await flushPromises()
    expect(wrapper.text()).toContain('Enter a whole number from 30 to 3,650.')
    expect(days.attributes('aria-invalid')).toBe('true')
    expect(document.activeElement).toBe(days.element)
    expect(api.calls.some((call) => call.method === 'PUT')).toBe(false)

    await days.setValue('90')
    await wrapper.find('#audit-log-store-ip').setValue(false)
    await wrapper.find('[data-testid="audit-log-settings"]').trigger('submit')
    await flushPromises()
    expect(api.auditLogSettings).toEqual({ keepDays: 90, storeIpAddresses: false })
  })

  it('reads in every interface language without accessibility violations', async () => {
    const titles = { en: 'Audit log', tr: 'İşlem kaydı', de: 'Änderungsprotokoll', fr: "Journal d'activité", es: 'Registro de actividad' }
    const { wrapper } = await mountApp('/settings/audit-log', asRole('admin'))
    for (const [language, title] of Object.entries(titles)) {
      await setLocale(language as keyof typeof titles)
      await flushPromises()
      expect(wrapper.find('h1').text()).toBe(title)
      expect(wrapper.find('[data-testid="audit-log-entry"] h3').text()).not.toContain('Web shop: schedule')
      expect(await axeViolations()).toEqual([])
    }
    await setLocale('en')
  }, 30000)
})

describe('audit log texts', () => {
  const t = (key: string, values?: Record<string, unknown>) => `${key}${values ? JSON.stringify(values) : ''}`

  it('translates the ways of signing in and the reasons a sign-in failed, and leaves unknown ones as they are', () => {
    expect(auditLogText(entry({ kind: 'signInFailed', detail: 'wrong password' }), t)).toContain('auditLog.signIn.wrongPassword')
    expect(auditLogText(entry({ kind: 'signInFailed', targetEmail: null, detail: 'single sign-on: domain' }), t)).toBe(
      'auditLog.signInFailedNoAddress{"detail":"auditLog.signIn.singleSignOnRefused{\\"code\\":\\"domain\\"}"}',
    )
    expect(auditLogText(entry({ kind: 'projectChanged', detail: 'A: B: other' }), t)).toContain('"detail":"A: B: other"')
  })

  it('lists the fields of both summaries, with values as text', () => {
    expect(changedFields({ before: '{"a":1,"b":null}', after: '{"a":2,"c":{"d":true}}' })).toEqual([
      { field: 'a', before: '1', after: '2' },
      { field: 'b', before: null, after: null },
      { field: 'c', before: null, after: '{"d":true}' },
    ])
    expect(changedFields({ before: 'not json', after: null })).toEqual([])
  })
})
