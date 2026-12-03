import { describe, expect, it } from 'vitest'
import type { ToolbarScriptInfo, ToolbarSettings } from '@/api'
import { contrastWithWhite, hostedEmbed, normalizeColor, selfHostedEmbed } from '@/lib/toolbar'

const script: ToolbarScriptInfo = {
  available: true,
  version: '0.1.0',
  path: '/toolbar/0.1.0-abc/eqlio-toolbar.js',
  latestPath: '/toolbar/eqlio-toolbar.js',
  integrity: 'sha384-xyz',
  bytes: 100,
}

const settings: ToolbarSettings = {
  position: 'left',
  color: '#0F766E',
  language: 'tr',
  features: ['read', 'text'],
}

describe('toolbar embed code', () => {
  it('loads the versioned script from this installation with its integrity value', () => {
    expect(hostedEmbed(settings, script, 'https://eqlio.example.org')).toBe(
      '<script src="https://eqlio.example.org/toolbar/0.1.0-abc/eqlio-toolbar.js"\n' +
        '  integrity="sha384-xyz"\n' +
        '  crossorigin="anonymous" defer\n' +
        '  data-position="left" data-color="#0f766e" data-lang="tr" data-features="text read"></script>',
    )
  })

  it('leaves data-features out when every setting is offered, and points the self-hosted copy at the site', () => {
    const all: ToolbarSettings = { ...settings, features: ['text', 'spacing', 'font', 'colors', 'links', 'motion', 'guide', 'read'] }
    const code = selfHostedEmbed(all, script)
    expect(code).toContain('src="/eqlio-toolbar.js"')
    expect(code).toContain('integrity="sha384-xyz" defer')
    expect(code).not.toContain('crossorigin')
    expect(code).not.toContain('data-features')
    expect(code).not.toContain('eqlio.example')
  })

  it('measures the colour against white', () => {
    expect(normalizeColor('#ABC')).toBe('#aabbcc')
    expect(normalizeColor('blue')).toBeNull()
    expect(contrastWithWhite('#000000')).toBeCloseTo(21)
    expect(contrastWithWhite('#767676')!).toBeGreaterThanOrEqual(4.5)
    expect(contrastWithWhite('#facc15')!).toBeLessThan(4.5)
    expect(contrastWithWhite('nope')).toBeNull()
  })
})
