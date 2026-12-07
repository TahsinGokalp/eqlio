import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { axeViolations } from '@/test/axe'
import { completedDetail, completedScan, fakeApi, mountApp, project } from '@/test/app'
import { setLocale } from '@/i18n'

describe('projects page', () => {
  it('lists projects with their last scan', async () => {
    const { wrapper } = await mountApp('/')

    const rows = wrapper.findAll('tbody tr')
    expect(rows).toHaveLength(1)
    expect(rows[0]!.find(`a[href="/projects/${project.id}"]`).text()).toBe('Example site')
    expect(rows[0]!.find('[data-status]').text()).toBe('Done')
    expect(rows[0]!.text()).toContain('https://example.com/')
  })

  it("shows each project's score, described by the note on what it means", async () => {
    const { wrapper } = await mountApp('/', fakeApi({ projects: [project, { ...project, id: 'p2', name: 'Docs', score: null }] }))

    const header = wrapper.findAll('thead th').find((th) => th.text() === 'Score')!
    expect(document.getElementById(header.attributes('aria-describedby')!)?.textContent).toContain('not a statement of conformance')
    const scores = wrapper.findAll('[data-testid="project-score"]').map((cell) => cell.text())
    expect(scores).toEqual(['62', '–'])
    expect(await axeViolations()).toEqual([])
  })

  it('shows how to start when there are no projects', async () => {
    const { wrapper } = await mountApp('/', fakeApi({ projects: [], scans: [] }))
    expect(wrapper.text()).toContain('No projects yet.')
    expect(wrapper.find('a[href="/projects/new"]').text()).toBe('New project')
  })
})

describe('project form', () => {
  it('reports every invalid field and moves focus to the first one', async () => {
    const { wrapper, api } = await mountApp('/projects/new')

    await wrapper.find('#project-baseUrl').setValue('example.com')
    await wrapper.find('#project-maxPages').setValue('0')
    await wrapper.find('#project-maxDepth').setValue('101')
    await wrapper.find('#project-concurrency').setValue('2.5')
    await wrapper.find('#project-requestDelayMs').setValue('-5')
    // Both sizes are chosen for a new project; clear them.
    await wrapper.find('#project-viewports').setValue(false)
    await wrapper.find('#project-viewports-1').setValue(false)
    await wrapper.find('#project-includePatterns').setValue('blog/*')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.find('#project-name-error').text()).toBe('Enter a project name.')
    expect(wrapper.find('#project-baseUrl-error').text()).toContain('Enter a full http or https address')
    expect(wrapper.find('#project-maxPages-error').text()).toBe('Enter a whole number from 1 to 10000.')
    expect(wrapper.find('#project-maxDepth-error').text()).toBe('Enter a whole number from 1 to 100.')
    expect(wrapper.find('#project-concurrency-error').text()).toBe('Enter a whole number from 1 to 10.')
    expect(wrapper.find('#project-requestDelayMs-error').text()).toBe('Enter a whole number from 0 to 60000.')
    expect(wrapper.find('#project-viewports-error').text()).toBe('Choose at least one screen size.')
    expect(wrapper.find('#project-includePatterns-error').text()).toContain('Start each line with /')
    expect(wrapper.find('#project-name').attributes('aria-invalid')).toBe('true')
    expect(wrapper.find('#project-name').attributes('aria-describedby')).toContain('project-name-error')
    expect(wrapper.find('fieldset[aria-describedby*="project-viewports-error"]').exists()).toBe(true)
    expect(document.activeElement?.id).toBe('project-name')
    expect(api.calls.some((call) => call.method === 'POST')).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('shows field errors the server reports', async () => {
    const { wrapper } = await mountApp('/projects/new')

    // Passes the checks in the browser, refused by the server.
    await wrapper.find('#project-name').setValue('Example')
    await wrapper.find('#project-baseUrl').setValue('https://user@example.com')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.find('#project-baseUrl-error').exists()).toBe(true)
    expect(document.activeElement?.id).toBe('project-baseUrl')
  })

  it('says when another project already has the name', async () => {
    const { wrapper, router } = await mountApp('/projects/new')

    await wrapper.find('#project-name').setValue('EXAMPLE site')
    await wrapper.find('#project-baseUrl').setValue('https://example.org')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(router.currentRoute.value.name).toBe('project-new')
    expect(wrapper.find('#project-name-error').text()).toBe('Another project already has this name. Choose a different one.')
    expect(wrapper.find('#project-name').attributes('aria-invalid')).toBe('true')
    expect(document.activeElement?.id).toBe('project-name')
    expect(await axeViolations()).toEqual([])

    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('#project-name-error').text()).toBe('Bu ad başka bir projede kullanılıyor. Farklı bir ad seçin.')
    await setLocale('en')
  })

  it('creates a project with its settings and opens it', async () => {
    const { wrapper, router, api } = await mountApp('/projects/new')

    await wrapper.find('#project-name').setValue('Docs')
    await wrapper.find('#project-baseUrl').setValue(' https://docs.example.com ')
    await wrapper.find('#project-defaultLanguage-1').setValue(true)
    await wrapper.find('#project-maxPages').setValue('250')
    await wrapper.find('#project-discovery').setValue(false)
    await wrapper.find('#project-maxDepth').setValue('3')
    await wrapper.find('#project-requestDelayMs').setValue('1000')
    await wrapper.find('#project-robots').setValue(false)
    await wrapper.find('#project-viewports-1').setValue(false)
    await wrapper.find('#project-screenshots').setValue(true)
    await wrapper.find('#project-modes-2').setValue(true)
    await wrapper.find('#project-modes').setValue(true)
    await wrapper.find('#project-wcagVersion-1').setValue(true)
    await wrapper.find('#project-wcagLevel').setValue(true)
    await wrapper.find('#project-includePatterns').setValue('/guide/*\n\n /api/* ')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(api.calls).toContainEqual({
      method: 'POST',
      path: '/api/projects',
      body: {
        name: 'Docs',
        baseUrl: 'https://docs.example.com',
        defaultLanguage: 'tr',
        settings: {
          maxPages: 250,
          useSitemap: false,
          followLinks: true,
          maxDepth: 3,
          respectRobotsTxt: false,
          requestDelayMs: 1000,
          concurrency: 2,
          viewports: ['desktop'],
          fullPageScreenshots: true,
          keyboardChecks: true,
          layoutChecks: true,
          checkLinks: true,
          checkExternalLinks: true,
          // In check order, whatever order they were ticked in.
          modes: ['dark', 'forced-colors'],
          wcagVersion: '2.1',
          wcagLevel: 'A',
          includePatterns: ['/guide/*', '/api/*'],
          excludePatterns: [],
          importantPatterns: [],
        },
      },
    })
    expect(router.currentRoute.value.name).toBe('project')
    expect(wrapper.find('h1').text()).toContain('Docs')
    expect(document.activeElement?.tagName).toBe('H1')
  })

  it('edits a project with its current values filled in', async () => {
    const { wrapper, router, api } = await mountApp(`/projects/${project.id}/edit`)

    expect((wrapper.find('#project-name').element as HTMLInputElement).value).toBe('Example site')
    expect((wrapper.find('#project-excludePatterns').element as HTMLTextAreaElement).value).toBe('/admin/*')
    expect((wrapper.find('#project-wcagLevel-1').element as HTMLInputElement).checked).toBe(true)

    await wrapper.find('#project-name').setValue('Renamed')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(api.calls.find((call) => call.method === 'PUT')?.path).toBe(`/api/projects/${project.id}`)
    expect(router.currentRoute.value.name).toBe('project')
    expect(wrapper.find('h1').text()).toContain('Renamed')
  })
})

describe('project page', () => {
  it('shows the settings and recent scans', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`)

    expect(wrapper.find('h1').text()).toBe('Project: Example site')
    expect(wrapper.text()).toContain('WCAG 2.2 AA')
    expect(wrapper.text()).toContain('/admin/*')
    expect(wrapper.text()).toContain('From the sitemap, By following links')
    expect(wrapper.text()).toContain('500 ms')
    expect(wrapper.findAll('tbody tr').filter((row) => !row.element.closest('[data-testid="trends"]'))).toHaveLength(3)
  })

  it('shows the project score with its counts and the note on what it means', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`)

    const score = wrapper.find('[data-testid="score"]')
    expect(score.find('h2').text()).toBe('Project score')
    const value = score.find('[data-testid="score-value"]')
    expect(value.text()).toBe('62 out of 100')
    const note = wrapper.find(`#${value.attributes('aria-describedby')}`)
    expect(note.text()).toContain('It is not a statement of conformance')
    const counts = score.find('[data-testid="score-counts"]')
    expect(counts.findAll('dt').map((term, i) => `${term.text()} ${counts.findAll('dd')[i]!.text()}`)).toEqual([
      'Critical 0',
      'Serious 1',
      'Moderate 1',
      'Minor 0',
    ])
    expect(score.text()).toContain('Formula version 1.')
    expect(score.find('[data-testid="score-aaa"]').exists()).toBe(false)
    expect(score.find('[data-testid="score-scan"]').attributes('href')).toBe(`/scans/${project.score!.scanId}`)

    // The trend and the scan table show scores too, with the same note.
    expect(wrapper.findAll('[data-testid="score-note"]')).toHaveLength(3)
    expect(wrapper.findAll('[data-testid="scan-score"]').map((cell) => cell.text())).toContain('62')
    expect(await axeViolations()).toEqual([])
  })

  it('shows failures of level AAA rules apart from the score', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi({ projects: [{ ...project, score: { ...project.score!, aaaIssues: 3 } }] }))

    const score = wrapper.find('[data-testid="score"]')
    expect(score.find('[data-testid="score-aaa"]').text()).toBe('Failures of level AAA rules, not in the score: 3')
    expect(score.find('[data-testid="score-value"]').text()).toBe('62 out of 100')
  })

  it('shows no project score before a page has been checked', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi({ projects: [{ ...project, score: null }], scans: [], trends: {} }))

    expect(wrapper.find('[data-testid="score"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="score-note"]').exists()).toBe(false)
  })

  it('scans the whole site from the home address', async () => {
    const { wrapper, router, api } = await mountApp(`/projects/${project.id}`)

    await wrapper.find('[data-testid="scan-site"]').trigger('click')
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'POST', path: `/api/projects/${project.id}/scans`, body: {} })
    expect(router.currentRoute.value.name).toBe('scan')
    expect(wrapper.find(`a[href="/projects/${project.id}"]`).text()).toBe('Back to Example site')
  })

  it('scans one page and asks for its address first', async () => {
    const { wrapper, router, api } = await mountApp(`/projects/${project.id}`)

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#scan-url-error').text()).toBe('Enter the address of the page to scan.')
    expect(document.activeElement?.id).toBe('scan-url')
    expect(api.calls.some((call) => call.method === 'POST')).toBe(false)

    await wrapper.find('#scan-url').setValue('https://example.com/contact')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(api.calls).toContainEqual({
      method: 'POST',
      path: `/api/projects/${project.id}/scans`,
      body: { url: 'https://example.com/contact' },
    })
    expect(router.currentRoute.value.name).toBe('scan')
    expect(wrapper.text()).toContain('One page')
  })

  it('refuses a page on another host on the field', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`)

    await wrapper.find('#scan-url').setValue('https://example.org/')
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(wrapper.find('#scan-url-error').text()).toBe('Enter a full address on example.com.')
    expect(document.activeElement?.id).toBe('scan-url')
  })

  it('asks before deleting, and deletes the project with its scans', async () => {
    const { wrapper, router, api } = await mountApp(`/projects/${project.id}`)

    await wrapper.find('[data-testid="delete-project"]').trigger('click')
    await flushPromises()
    const dialog = document.querySelector('[role="alertdialog"]')
    expect(dialog?.textContent).toContain('Delete Example site?')
    expect(dialog?.textContent).toContain('its 3 scans')

    ;(document.querySelector('[data-testid="delete-cancel"]') as HTMLElement).click()
    await flushPromises()
    expect(api.calls.some((call) => call.method === 'DELETE')).toBe(false)

    await wrapper.find('[data-testid="delete-project"]').trigger('click')
    await flushPromises()
    ;(document.querySelector('[data-testid="delete-confirm"]') as HTMLElement).click()
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'DELETE', path: `/api/projects/${project.id}`, body: undefined })
    expect(router.currentRoute.value.name).toBe('projects')
    expect(api.projects).toHaveLength(0)
    expect(api.scans).toHaveLength(0)
  })
})

describe('project visitor toolbar', () => {
  it('shows the embed code for both uses with the integrity value and the note', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`)
    await flushPromises()

    const section = wrapper.find('[data-testid="toolbar-section"]')
    expect(section.find('[data-testid="toolbar-note"]').text()).toContain('does not make the site conform')
    const hosted = section.find('[data-testid="toolbar-hosted"]').text()
    expect(hosted).toContain(`src="${window.location.origin}/toolbar/0.1.0-3f2a9c41d0/eqlio-toolbar.js"`)
    expect(hosted).toContain('integrity="sha384-AAAA')
    expect(hosted).toContain('crossorigin="anonymous"')
    expect(hosted).toContain('data-position="right" data-color="#1d4ed8" data-lang="en"')
    const self = section.find('[data-testid="toolbar-self"]').text()
    expect(self).toContain('src="/eqlio-toolbar.js"')
    expect(self).not.toContain(window.location.origin)
    expect(section.find('[data-testid="toolbar-download"]').attributes('href')).toBe('/toolbar/0.1.0-3f2a9c41d0/eqlio-toolbar.js')
    expect(await axeViolations()).toEqual([])
  })

  it('uses the installation\'s public address in the embed code when it is set', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi({ publicUrl: 'https://eqlio.example.org' }))
    await flushPromises()

    const hosted = wrapper.find('[data-testid="toolbar-hosted"]').text()
    expect(hosted).toContain('src="https://eqlio.example.org/toolbar/0.1.0-3f2a9c41d0/eqlio-toolbar.js"')
    expect(hosted).not.toContain(window.location.origin)
  })

  it('puts position, colour, language and the chosen settings into the code and saves them', async () => {
    const { wrapper, api } = await mountApp(`/projects/${project.id}`)
    await flushPromises()

    await wrapper.find('#toolbar-position-1').setValue(true)
    await wrapper.find('#toolbar-color').setValue('#0F766E')
    await wrapper.find('#toolbar-language').setValue('de')
    await wrapper.find('#toolbar-features-2').setValue(false)
    await wrapper.find('#toolbar-features-7').setValue(false)

    for (const id of ['toolbar-hosted', 'toolbar-self']) {
      expect(wrapper.find(`[data-testid="${id}"]`).text()).toContain(
        'data-position="left" data-color="#0f766e" data-lang="de" data-features="text spacing colors links motion guide"',
      )
    }

    await wrapper.find('form[aria-labelledby="toolbar-settings-heading"]').trigger('submit')
    await flushPromises()
    const put = api.calls.find((call) => call.method === 'PUT' && call.path.endsWith('/toolbar'))
    expect(put?.body).toEqual({
      position: 'left',
      color: '#0f766e',
      language: 'de',
      features: ['text', 'spacing', 'colors', 'links', 'motion', 'guide'],
    })
  })

  it('warns about a colour without enough contrast and does not save it', async () => {
    const { wrapper, api } = await mountApp(`/projects/${project.id}`)
    await flushPromises()

    await wrapper.find('#toolbar-color').setValue('#facc15')
    expect(wrapper.find('#toolbar-color-error').text()).toContain('below 4.5:1')
    expect(wrapper.find('#toolbar-color').attributes('aria-invalid')).toBe('true')
    await wrapper.find('form[aria-labelledby="toolbar-settings-heading"]').trigger('submit')
    await flushPromises()
    expect(api.calls.some((call) => call.method === 'PUT' && call.path.endsWith('/toolbar'))).toBe(false)
    expect(document.activeElement?.id).toBe('toolbar-color')
    expect(await axeViolations()).toEqual([])
  })
})

describe('project scan schedule', () => {
  it('is off for a new project and saves a weekly schedule', async () => {
    const { wrapper, api } = await mountApp(`/projects/${project.id}`)
    await flushPromises()

    const section = wrapper.find('[data-testid="schedule-section"]')
    expect(section.find('[data-testid="schedule-summary"]').text()).toContain('only when someone starts a scan')
    expect(section.find('[data-testid="schedule-last"]').text()).toBe('Not yet')
    expect(section.find('#schedule-time').exists()).toBe(false)

    await wrapper.find('#schedule-frequency-2').setValue(true)
    await wrapper.find('#schedule-days-4').setValue(true)
    await wrapper.find('#schedule-time').setValue('09:30')
    await wrapper.find('#schedule-time-zone').setValue('UTC')
    await wrapper.find('form[aria-labelledby="schedule-form-heading"]').trigger('submit')
    await flushPromises()

    const put = api.calls.find((call) => call.method === 'PUT' && call.path.endsWith('/schedule'))
    expect(put?.body).toEqual({ frequency: 'weekly', days: ['monday', 'friday'], dayOfMonth: 1, time: '09:30', timeZone: 'UTC' })
    expect(section.find('[data-testid="schedule-summary"]').text()).toBe('Every Monday, Friday at 09:30 (UTC)')
    expect(section.find('[data-testid="schedule-next"]').text()).toContain('(UTC)')
    expect(section.find('[data-testid="schedule-next"]').text()).toContain('6:30')
    expect(await axeViolations()).toEqual([])
  })

  it('asks for a day and does not save a weekly schedule without one', async () => {
    const { wrapper, api } = await mountApp(`/projects/${project.id}`)
    await flushPromises()

    await wrapper.find('#schedule-frequency-2').setValue(true)
    await wrapper.find('#schedule-days').setValue(false)
    await wrapper.find('form[aria-labelledby="schedule-form-heading"]').trigger('submit')
    await flushPromises()

    expect(wrapper.find('#schedule-days-error').text()).toBe('Choose at least one day.')
    expect(document.activeElement?.id).toBe('schedule-days')
    expect(api.calls.some((call) => call.path.endsWith('/schedule'))).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('offers the last day of the month and shows a time zone the server refuses', async () => {
    const { wrapper, api } = await mountApp(`/projects/${project.id}`)
    await flushPromises()

    await wrapper.find('#schedule-frequency-3').setValue(true)
    await wrapper.find('#schedule-day-of-month').setValue('0')
    await wrapper.find('#schedule-time-zone').setValue('UTC')
    const select = wrapper.find('#schedule-time-zone').element as HTMLSelectElement
    const option = document.createElement('option')
    option.value = 'Mars/Olympus'
    select.append(option)
    await wrapper.find('#schedule-time-zone').setValue('Mars/Olympus')
    await wrapper.find('form[aria-labelledby="schedule-form-heading"]').trigger('submit')
    await flushPromises()

    expect(wrapper.find('#schedule-time-zone-error').text()).toContain('not known to the server')
    expect(document.activeElement?.id).toBe('schedule-time-zone')

    await wrapper.find('#schedule-time-zone').setValue('UTC')
    await wrapper.find('form[aria-labelledby="schedule-form-heading"]').trigger('submit')
    await flushPromises()
    const puts = api.calls.filter((call) => call.method === 'PUT' && call.path.endsWith('/schedule'))
    expect(puts.at(-1)?.body).toMatchObject({ frequency: 'monthly', dayOfMonth: 0, timeZone: 'UTC' })
    expect(wrapper.find('[data-testid="schedule-summary"]').text()).toBe('On the last day of every month at 03:00 (UTC)')
  })

  it('shows a skipped run with the scan it waited for, and turns the schedule off', async () => {
    const scheduled = {
      ...project,
      schedule: {
        schedule: { frequency: 'daily' as const, days: [], dayOfMonth: 1, time: '03:00', timeZone: 'Europe/Istanbul' },
        nextRunAt: '2026-12-05T00:00:00Z',
        lastRunAt: '2026-12-04T00:00:00Z',
        lastOutcome: 'skipped' as const,
        lastScanId: 'scan-running',
      },
    }
    const { wrapper, api } = await mountApp(`/projects/${project.id}`, fakeApi({ projects: [scheduled] }))
    await flushPromises()

    expect(wrapper.find('[data-testid="schedule-summary"]').text()).toBe('Every day at 03:00 (Europe/Istanbul)')
    expect(wrapper.find('[data-testid="schedule-next"]').text()).toContain('3:00')
    const last = wrapper.find('[data-testid="schedule-last"]')
    expect(last.text()).toContain('skipped, because a scan of this project was still waiting or running')
    expect(last.find('a').attributes('href')).toBe('/scans/scan-running')

    await wrapper.find('#schedule-frequency').setValue(true)
    await wrapper.find('form[aria-labelledby="schedule-form-heading"]').trigger('submit')
    await flushPromises()
    expect(api.calls.find((call) => call.path.endsWith('/schedule'))?.body).toMatchObject({ frequency: 'off' })
    expect(wrapper.find('[data-testid="schedule-summary"]').text()).toContain('only when someone starts a scan')
    expect(wrapper.find('[data-testid="schedule-next"]').exists()).toBe(false)
  })

  it('marks scans the schedule started, in the list and on the scan page', async () => {
    const scheduledScan = { ...completedScan, trigger: 'scheduled' as const }
    const api = fakeApi({ scans: [scheduledScan] })
    api.details[completedScan.id] = { ...completedDetail, summary: scheduledScan }
    const { wrapper, router } = await mountApp(`/projects/${project.id}`, api)
    await flushPromises()
    expect(wrapper.find('[data-testid="scan-scheduled"]').text()).toBe('Scheduled')

    await router.push({ name: 'scan', params: { id: completedScan.id } })
    await flushPromises()
    expect(wrapper.find('[data-testid="scan-trigger"]').text()).toBe('Scheduled')
  })

  it('marks other scans as started by hand on the scan page', async () => {
    const { wrapper } = await mountApp(`/scans/${completedScan.id}`)
    await flushPromises()
    expect(wrapper.find('[data-testid="scan-trigger"]').text()).toBe('Started by hand')
    expect(wrapper.find('[data-testid="scan-scheduled"]').exists()).toBe(false)
  })
})
