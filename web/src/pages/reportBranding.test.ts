import { flushPromises, type VueWrapper } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { axeViolations } from '@/test/axe'
import { fakeApi, mountApp, project } from '@/test/app'

const png = 'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg=='

async function chooseFile(wrapper: VueWrapper, selector: string, file: File) {
  const input = wrapper.find(selector)
  Object.defineProperty(input.element, 'files', { value: [file], configurable: true })
  await input.trigger('change')
  // FileReader answers on a later task.
  await new Promise((resolve) => setTimeout(resolve, 20))
  await flushPromises()
}

function pngFile() {
  return new File([Uint8Array.from(atob(png), (c) => c.charCodeAt(0))], 'logo.png', { type: 'image/png' })
}

describe('report branding', () => {
  it('saves the organisation name and a logo with its text alternative', async () => {
    const { wrapper, api } = await mountApp('/settings/appearance')

    expect(wrapper.find('#appearance-report-heading').text()).toBe('Reports')
    expect(wrapper.find('[data-testid="report-colour"]').text()).toContain('#3b3fd8')
    await wrapper.find('#report-organisation-name').setValue('Example Agency')
    await wrapper.find('[data-testid="report-name-form"]').trigger('submit')
    await flushPromises()
    expect(api.calls).toContainEqual({ method: 'PUT', path: '/api/report-branding', body: { organisationName: 'Example Agency' } })

    expect(wrapper.text()).toContain('No logo is set.')
    await chooseFile(wrapper, '#report-logo-file', pngFile())
    await wrapper.find('#report-logo-alt').setValue('Example Agency')
    await wrapper.find('[data-testid="report-logo-form"]').trigger('submit')
    await flushPromises()

    expect(api.calls).toContainEqual({
      method: 'PUT',
      path: '/api/report-branding/logo',
      body: { file: `data:image/png;base64,${png}`, altText: 'Example Agency' },
    })
    const preview = wrapper.find('[data-testid="report-logo-preview"]')
    expect(preview.attributes('alt')).toBe('Example Agency')
    expect(preview.attributes('src')).toBe(`data:image/png;base64,${png}`)
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="report-logo-remove"]').trigger('click')
    await flushPromises()
    expect(api.calls).toContainEqual({ method: 'DELETE', path: '/api/report-branding/logo', body: undefined })
    expect(wrapper.find('[data-testid="report-logo-preview"]').exists()).toBe(false)
    expect(document.activeElement?.id).toBe('report-logo-file')
  })

  it('asks for a file and a text alternative, and refuses other file types, before sending anything', async () => {
    const { wrapper, api } = await mountApp('/settings/appearance')

    await wrapper.find('[data-testid="report-logo-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#report-logo-file-error').text()).toBe('Choose a logo file.')
    expect(wrapper.find('#report-logo-alt-error').text()).toBe('Enter a text alternative for the logo.')
    expect(wrapper.find('#report-logo-file').attributes('aria-invalid')).toBe('true')
    expect(document.activeElement?.id).toBe('report-logo-file')

    await chooseFile(wrapper, '#report-logo-file', new File(['GIF89a'], 'logo.gif', { type: 'image/gif' }))
    expect(wrapper.find('#report-logo-file-error').text()).toBe('Choose a PNG or SVG file.')
    await chooseFile(wrapper, '#report-logo-file', new File([new Uint8Array(300 * 1024)], 'big.png', { type: 'image/png' }))
    expect(wrapper.find('#report-logo-file-error').text()).toBe('The file is too large: it may be at most 256 KiB.')

    expect(api.calls.some((call) => call.path.startsWith('/api/report-branding/logo'))).toBe(false)
    expect(await axeViolations()).toEqual([])
  })

  it('lets a project have its own logo', async () => {
    const { wrapper, api } = await mountApp(`/projects/${project.id}/edit`)
    await flushPromises()

    expect(wrapper.find('#project-report-logo-heading').text()).toBe('Report logo')
    await chooseFile(wrapper, '#project-report-logo-file', pngFile())
    await wrapper.find('#project-report-logo-alt').setValue('Portal')
    await wrapper.find('[data-testid="project-report-logo-form"]').trigger('submit')
    await flushPromises()

    expect(api.calls).toContainEqual({
      method: 'PUT',
      path: `/api/projects/${project.id}/report-logo`,
      body: { file: `data:image/png;base64,${png}`, altText: 'Portal' },
    })
    expect(wrapper.find('[data-testid="project-report-logo-preview"]').attributes('alt')).toBe('Portal')
    expect(await axeViolations()).toEqual([])
  })

  it('reads in Turkish and German', async () => {
    for (const [code, heading, alt] of [
      ['tr', 'Raporlar', 'Metin alternatifi'],
      ['de', 'Berichte', 'Textalternative'],
    ] as const) {
      const { wrapper } = await mountApp(
        '/settings/appearance',
        fakeApi({ reportBranding: { organisationName: 'Örnek Kurum', logo: { file: `data:image/png;base64,${png}`, contentType: 'image/png', altText: 'Örnek', updatedAt: '2026-12-05T10:00:00Z' } } }),
      )
      setLocale(code)
      await flushPromises()
      expect(wrapper.find('#appearance-report-heading').text()).toBe(heading)
      expect(wrapper.text()).toContain(alt)
      expect((wrapper.find('#report-organisation-name').element as HTMLInputElement).value).toBe('Örnek Kurum')
      wrapper.unmount()
    }
  })
})
