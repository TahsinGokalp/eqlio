import { describe, expect, it } from 'vitest'
import { fakeApi, mountApp } from '@/test/app'
import { safeRedirect } from './redirect'

describe('route guard', () => {
  it('sends every page to first-run setup while no account exists', async () => {
    const { router } = await mountApp('/', fakeApi({ user: null, setupRequired: true }))
    expect(router.currentRoute.value.name).toBe('setup')

    await router.push('/login')
    expect(router.currentRoute.value.name).toBe('setup')
  })

  it('sends signed-out visitors to sign-in and remembers where they were going', async () => {
    const { router } = await mountApp('/scans/abc', fakeApi({ user: null }))
    expect(router.currentRoute.value.name).toBe('login')
    expect(router.currentRoute.value.query.redirect).toBe('/scans/abc')
  })

  it('keeps signed-in users away from sign-in and setup', async () => {
    const { router } = await mountApp('/login')
    expect(router.currentRoute.value.name).toBe('projects')

    await router.push('/setup')
    expect(router.currentRoute.value.name).toBe('projects')
  })
})

describe('safeRedirect', () => {
  it.each(['/scans/1', '/'])('follows the app path %s', (path) => {
    expect(safeRedirect(path)).toBe(path)
  })

  it.each(['https://evil.example', '//evil.example', '/\\evil.example', undefined, ['/a']])(
    'ignores %s',
    (value) => {
      expect(safeRedirect(value)).toEqual({ name: 'projects' })
    },
  )
})
