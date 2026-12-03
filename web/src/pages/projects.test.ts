import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { axeViolations } from '@/test/axe'
import { fakeApi, mountApp, project } from '@/test/app'

describe('projects page', () => {
  it('lists projects with their last scan', async () => {
    const { wrapper } = await mountApp('/')

    const rows = wrapper.findAll('tbody tr')
    expect(rows).toHaveLength(1)
    expect(rows[0]!.find(`a[href="/projects/${project.id}"]`).text()).toBe('Example site')
    expect(rows[0]!.find('[data-status]').text()).toBe('Done')
    expect(rows[0]!.text()).toContain('https://example.com/')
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
          wcagVersion: '2.1',
          wcagLevel: 'A',
          includePatterns: ['/guide/*', '/api/*'],
          excludePatterns: [],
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
    expect(wrapper.findAll('tbody tr')).toHaveLength(3)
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
    expect(score.find('[data-testid="score-scan"]').attributes('href')).toBe(`/scans/${project.score!.scanId}`)

    // The scan table shows scores too, with the same note.
    expect(wrapper.findAll('[data-testid="score-note"]')).toHaveLength(2)
    expect(wrapper.findAll('[data-testid="scan-score"]').map((cell) => cell.text())).toContain('62')
    expect(await axeViolations()).toEqual([])
  })

  it('shows no project score before a page has been checked', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`, fakeApi({ projects: [{ ...project, score: null }], scans: [] }))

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
