import { describe, expect, it } from 'vitest'
import { defaultSettings, toForm, toInput } from '@/lib/projects'

describe('project form', () => {
  it('turns the link check and the check of other sites on and off', () => {
    const form = toForm({ name: 'Site', baseUrl: 'https://example.com/', defaultLanguage: 'en', settings: defaultSettings() })
    expect(form.links).toEqual(['check', 'external'])

    form.links = ['check']
    expect(toInput(form).settings).toMatchObject({ checkLinks: true, checkExternalLinks: false })
    form.links = []
    expect(toInput(form).settings).toMatchObject({ checkLinks: false, checkExternalLinks: false })
  })

  it('treats settings stored before the link check as on', () => {
    const settings = defaultSettings()
    delete settings.checkLinks
    delete settings.checkExternalLinks
    expect(toForm({ name: 'Site', baseUrl: 'https://example.com/', defaultLanguage: 'en', settings }).links).toEqual(['check', 'external'])
  })
})
