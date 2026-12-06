import { flushPromises } from '@vue/test-utils'
import { describe, expect, it, vi } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { fakeApi, mountApp, project } from '@/test/app'

const path = '/tools/colors?c=--text:777777&c=--background:ffffff&c=--error:d32f2f&c=--success:388e3c'

describe('the colour contrast tool', () => {
  it('is in the side menu for every role', async () => {
    const { wrapper } = await mountApp('/', fakeApi())
    const link = wrapper.findAll('nav a').find((a) => a.text() === 'Colour contrast')
    expect(link?.attributes('href')).toBe('/tools/colors')
  })

  it('shows every pair as a table with the ratio and the result in words, and suggests a tone that passes', async () => {
    const { wrapper } = await mountApp(path, fakeApi())
    expect(wrapper.find('h1').text()).toBe('Colour contrast')
    expect((wrapper.find('[data-testid="colors-input"]').element as HTMLTextAreaElement).value).toBe(
      '--text: #777777;\n--background: #ffffff;\n--error: #d32f2f;\n--success: #388e3c;',
    )

    const table = wrapper.find('[data-testid="colors-matrix"] table')
    expect(table.find('caption').text()).toContain('each text colour (rows) on each background colour (columns)')
    const columns = table.findAll('thead th[scope="col"]')
    expect(columns.map((th) => th.text())).toEqual(['Text colour on background', '--text (#777777)', '--background (#ffffff)', '--error (#d32f2f)', '--success (#388e3c)'])
    const rows = table.findAll('tbody tr')
    expect(rows).toHaveLength(4)
    expect(rows[0]!.find('th[scope="row"]').text()).toBe('--text (#777777)')

    const cells = rows[0]!.findAll('[data-testid="colors-cell"]')
    expect(cells[0]!.text()).toBe('Same colour')
    expect(cells[1]!.find('[data-testid="colors-ratio"]').text()).toBe('4.47:1')
    expect(cells[1]!.findAll('[data-testid="colors-verdict"]').map((li) => li.text())).toEqual([
      'Normal text: fails',
      'Large text: passes',
      'Interface: passes',
    ])
    expect(cells[1]!.find('[data-testid="colors-suggestion"]').text()).toMatch(/Nearest tone that passes: #[0-9a-f]{6} \(4\.\d\d:1\)/)
    expect(wrapper.find('[data-testid="colors-summary"]').text()).toBe('2 of 12 pairs pass for normal text.')

    // Taking the suggestion changes the colour everywhere.
    const use = cells[1]!.find('[data-testid="colors-use-suggestion"]')
    expect(use.attributes('aria-label')).toMatch(/^Use this tone: #[0-9a-f]{6} instead of --text \(#777777\)$/)
    await use.trigger('click')
    await flushPromises()
    const ratio = wrapper.findAll('tbody tr')[0]!.findAll('[data-testid="colors-cell"]')[1]!
    expect(ratio.findAll('[data-testid="colors-verdict"]')[0]!.text()).toBe('Normal text: passes')
  })

  it('shows the palette with four colour-vision deficiencies and names the pairs that are hard to tell apart', async () => {
    const { wrapper } = await mountApp(path, fakeApi())
    for (const view of ['normal', 'protanopia', 'deuteranopia', 'tritanopia', 'achromatopsia']) {
      const section = wrapper.find(`[data-testid="colors-vision-${view}"]`)
      expect(section.find('h3').exists()).toBe(true)
      expect(section.findAll('svg[role="img"]')).toHaveLength(2)
      expect(section.find('svg[role="img"]').attributes('aria-label')).toContain('The palette as seen with')
    }
    expect(wrapper.find('[data-testid="colors-vision-normal"] [data-testid="colors-confusable"]').text()).toBe('No pair of colours is hard to tell apart.')
    const deuteranopia = wrapper.find('[data-testid="colors-vision-deuteranopia"]')
    expect(deuteranopia.find('h3').text()).toBe('Deuteranopia')
    expect(deuteranopia.findAll('[data-testid="colors-confusable-pair"]').map((li) => li.text())).toContain('--error (#d32f2f) and --success (#388e3c)')
  })

  it('reads what is typed, says what it could not read and keeps the palette in the address', async () => {
    const { wrapper, router } = await mountApp('/tools/colors', fakeApi())
    // An example palette fills the box at first.
    expect(wrapper.findAll('tbody tr').length).toBeGreaterThan(1)

    await wrapper.find('[data-testid="colors-input"]').setValue('--brand: #1d4ed8;\nwhite-ish\n#fff\nrgba(0, 0, 0, 0.5)')
    await flushPromises()
    expect(wrapper.find('[data-testid="colors-status"]').text()).toContain('3 colours read')
    expect(wrapper.find('[data-testid="colors-invalid"]').text()).toBe('Not read as a colour: white-ish')
    expect(wrapper.find('[data-testid="colors-alpha"]').exists()).toBe(true)
    expect(router.currentRoute.value.query.c).toEqual(['--brand:1d4ed8', 'ffffff', '000000'])

    const json = wrapper.find('[data-testid="colors-export-json"]')
    expect(json.attributes('download')).toBe('palette.json')
    const exported = JSON.parse(decodeURIComponent(json.attributes('href')!.replace(/^data:application\/json;charset=utf-8,/, '')))
    expect(exported.colors).toEqual([{ name: '--brand', value: '#1d4ed8' }, { name: null, value: '#ffffff' }, { name: null, value: '#000000' }])
    const css = wrapper.find('[data-testid="colors-export-css"]').attributes('href')!
    expect(decodeURIComponent(css)).toContain('--brand: #1d4ed8;')
  })

  it('works without asking the server for anything', async () => {
    const api = fakeApi()
    const writeText = vi.fn().mockResolvedValue(undefined)
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true })
    const { wrapper } = await mountApp(path, api)
    const before = api.calls.length
    expect(api.calls.some((call) => call.path.includes('contrast') || call.path.includes('777777'))).toBe(false)

    await wrapper.find('[data-testid="colors-input"]').setValue('#123456\n#abcdef\n#ff0000')
    await flushPromises()
    await wrapper.find('[data-testid="colors-use-suggestion"]').trigger('click')
    await wrapper.find('[data-testid="colors-copy"]').trigger('click')
    await flushPromises()

    expect(writeText).toHaveBeenCalledWith(expect.stringContaining('/tools/colors?c='))
    expect(wrapper.find('[data-testid="colors-copy-message"]').text()).toBe('The link is copied.')
    expect(api.calls.slice(before)).toEqual([])
  })

  it('takes in the colours of the contrast failures in a project’s latest scan', async () => {
    const api = fakeApi({
      contrastColors: {
        [project.id]: {
          scanId: 'a1',
          scanCreatedAt: '2026-12-01T09:00:00Z',
          pairs: [
            { foreground: '#999999', background: '#ffffff', occurrences: 4 },
            { foreground: '#ffffff', background: '#f59e0b', occurrences: 1 },
          ],
        },
      },
    })
    const { wrapper } = await mountApp('/tools/colors?c=000000', api)
    await wrapper.find('[data-testid="colors-import-show"]').trigger('click')
    await flushPromises()
    expect(wrapper.find('[data-testid="colors-project"]').text()).toContain(project.name)
    await wrapper.find('[data-testid="colors-import-run"]').trigger('click')
    await flushPromises()

    expect(api.calls.some((call) => call.path === `/api/projects/${project.id}/contrast-colors`)).toBe(true)
    expect(wrapper.find('[data-testid="colors-import-message"]').text()).toBe(
      'Added 3 colours from the 2 failing colour pairs of the scan of Dec 1, 2026.',
    )
    expect((wrapper.find('[data-testid="colors-input"]').element as HTMLTextAreaElement).value).toBe('#000000\n#999999\n#ffffff\n#f59e0b')
  })

  it('takes them in with one click from the project page', async () => {
    const api = fakeApi({
      contrastColors: { [project.id]: { scanId: 'a1', scanCreatedAt: '2026-12-01T09:00:00Z', pairs: [{ foreground: '#999999', background: '#ffffff', occurrences: 4 }] } },
    })
    const { wrapper, router } = await mountApp(`/projects/${project.id}`, api)
    const link = wrapper.find('[data-testid="project-colors-link"]')
    expect(link.attributes('href')).toBe(`/tools/colors?project=${project.id}`)
    await link.trigger('click')
    await flushPromises()

    expect(router.currentRoute.value.name).toBe('color-tool')
    expect(router.currentRoute.value.query.project).toBeUndefined()
    expect(wrapper.find('[data-testid="colors-import-message"]').text()).toContain('Added')
    expect((wrapper.find('[data-testid="colors-input"]').element as HTMLTextAreaElement).value).toContain('#999999')
  })

  it('says when the project has no finished scan', async () => {
    const { wrapper } = await mountApp(`/tools/colors?project=${project.id}`, fakeApi())
    expect(wrapper.find('[data-testid="colors-import-message"]').text()).toBe('This project has no finished scan yet.')
  })

  it('can be used with the keyboard: every control is a native, focusable element', async () => {
    const { wrapper } = await mountApp(path, fakeApi())
    const main = wrapper.find('main')
    for (const control of main.findAll('button, a, textarea, select')) {
      expect(control.attributes('tabindex')).not.toBe('-1')
      expect(control.attributes('disabled')).toBeUndefined()
    }
    // The wide table scrolls in a region that takes focus.
    expect(wrapper.find('[data-testid="colors-matrix"]').attributes('tabindex')).toBe('0')
  })

  it('passes axe in every interface language', async () => {
    const { wrapper } = await mountApp(path, fakeApi())
    expect(await axeViolations()).toEqual([])
    const titles = { tr: 'Renk kontrastı', de: 'Farbkontrast', fr: 'Contraste des couleurs', es: 'Contraste de color' } as const
    for (const [language, title] of Object.entries(titles)) {
      await setLocale(language as keyof typeof titles)
      await flushPromises()
      expect(wrapper.find('h1').text()).toBe(title)
      expect(await axeViolations()).toEqual([])
    }
    await setLocale('en')
  }, 30000)
})
