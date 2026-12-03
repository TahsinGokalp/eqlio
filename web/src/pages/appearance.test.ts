import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { appearance, loadAppearance } from '@/appearance'
import { setLocale } from '@/i18n'
import { deriveTheme, paletteColors } from '@/lib/palette'
import { axeViolations } from '@/test/axe'
import { fakeApi, mountApp } from '@/test/app'

const themeStyle = () => document.getElementById('eqlio-theme-colour')?.textContent ?? ''

describe('appearance', () => {
  it('lists the ready palettes by name and the light or dark choice', async () => {
    const { wrapper } = await mountApp('/settings/appearance')

    expect(wrapper.find('h1').text()).toBe('Appearance')
    const labels = wrapper.findAll('[data-testid="appearance-form"] label').map((label) => label.text())
    expect(labels).toEqual(['Indigo (default)', 'Blue', 'Teal', 'Green', 'Violet', 'Magenta', 'Orange', 'Graphite', 'Your own colour'])
    expect((wrapper.find('#palette-indigo').element as HTMLInputElement).checked).toBe(true)
    expect(wrapper.find('#appearance-mode').exists()).toBe(true)
    expect(wrapper.find('nav a[href="/settings/appearance"]').attributes('aria-current')).toBe('page')
    expect(await axeViolations()).toEqual([])
  })

  it('applies a saved palette at once, without a reload', async () => {
    const { wrapper, api } = await mountApp('/settings/appearance')
    expect(themeStyle()).toBe('')

    await wrapper.find('#palette-teal').setValue(true)
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(api.calls).toContainEqual({ method: 'PUT', path: '/api/appearance', body: { palette: 'teal', customColor: null } })
    const teal = deriveTheme(paletteColors.teal)
    expect(themeStyle()).toContain(`--primary: ${teal.light.primary};`)
    expect(themeStyle()).toContain(`--primary: ${teal.dark.primary};`)
    expect(document.body.textContent).toContain('The theme colour has been saved.')
  })

  it('picks up a colour another session saved when the tab comes back into view', async () => {
    const { api } = await mountApp('/')
    expect(appearance.value.palette).toBe('indigo')

    api.appearance = { palette: 'custom', customColor: '#7a1fa2' }
    document.dispatchEvent(new Event('visibilitychange'))
    await flushPromises()

    expect(appearance.value).toEqual({ palette: 'custom', customColor: '#7a1fa2' })
    expect(themeStyle()).toContain('--primary: #7a1fa2;')
  })

  it('refuses a custom colour without enough contrast and offers the nearest usable tone', async () => {
    const { wrapper, api } = await mountApp('/settings/appearance')

    await wrapper.find('#palette-custom').setValue(true)
    await wrapper.find('#appearance-custom').setValue('#ffcc00')
    expect(wrapper.find('#appearance-custom').attributes('aria-invalid')).toBe('true')
    expect(wrapper.find('#appearance-custom-error').text()).toContain('This colour is too light: its contrast is 1.')
    const suggestion = wrapper.find('[data-testid="use-suggestion"]')
    expect(suggestion.text()).toMatch(/^Use #[0-9a-f]{6}$/)

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(api.calls.some((call) => call.method === 'PUT')).toBe(false)
    expect(document.activeElement?.id).toBe('appearance-custom')
    expect(await axeViolations()).toEqual([])

    await suggestion.trigger('click')
    await flushPromises()
    const suggested = (wrapper.find('#appearance-custom').element as HTMLInputElement).value
    expect(wrapper.find('#appearance-custom-error').exists()).toBe(false)
    expect(wrapper.find('[data-testid="appearance-contrast"]').text()).toContain('Enough.')

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(api.calls).toContainEqual({ method: 'PUT', path: '/api/appearance', body: { palette: 'custom', customColor: suggested } })
    expect(themeStyle()).toContain(`--primary: ${suggested};`)
  })

  it('switches between light and dark in this browser only', async () => {
    const { wrapper, api } = await mountApp('/settings/appearance')

    await wrapper.find('#appearance-mode-1').setValue(true)
    await flushPromises()
    expect(localStorage.getItem('eqlio.theme')).toBe('dark')
    expect(document.documentElement.classList.contains('dark')).toBe(true)
    expect(api.calls.some((call) => call.method === 'PUT')).toBe(false)

    await wrapper.find('#appearance-mode').setValue(true)
    await flushPromises()
    expect(document.documentElement.classList.contains('dark')).toBe(false)
  })

  it('reads in Turkish and German', async () => {
    for (const [code, title, custom] of [
      ['tr', 'Görünüm', 'Kendi renginiz'],
      ['de', 'Darstellung', 'Eigene Farbe'],
    ] as const) {
      const { wrapper } = await mountApp('/settings/appearance')
      setLocale(code)
      await flushPromises()
      expect(wrapper.find('h1').text()).toBe(title)
      expect(wrapper.text()).toContain(custom)
      wrapper.unmount()
    }
  })

  it('falls back to the default palette when the stored colour is unusable', async () => {
    await mountApp('/', fakeApi({ appearance: { palette: 'custom', customColor: '#ffffff' } }))
    await loadAppearance()
    expect(themeStyle()).toBe('')
  })
})
