import { flushPromises } from '@vue/test-utils'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { AssistantMessage } from '@/api'
import { resetAiStatus } from '@/composables/useAiStatus'
import { setLocale } from '@/i18n'
import { parseAnswer } from '@/lib/assistantText'
import { axeViolations } from '@/test/axe'
import { aiSettingsWithAssistant, fakeApi, mountApp, project } from '@/test/app'

const path = `/projects/${project.id}`
const conversation = { id: '0193a000-0000-7000-8000-00000000c001', title: 'Why does 1.4.3 fail?', createdAt: '2026-12-09T09:00:00Z', updatedAt: '2026-12-09T09:00:00Z' }
const scanId = '0193a000-0000-7000-8000-0000000000aa'

function answer(overrides: Partial<AssistantMessage> = {}): AssistantMessage {
  return {
    id: 2,
    role: 'assistant',
    text: 'Issue [Low contrast text](/issues/42) fails 1.4.3 on [the home page](/scans/' + scanId + '/issues?url=https%3A%2F%2Fexample.com%2F).\n\n- It is on 3 pages.\n- See [the rule](https://evil.example/).',
    model: 'qwen3:8b',
    tools: ['search_issues'],
    links: ['/issues/42', `/scans/${scanId}/issues?url=https%3A%2F%2Fexample.com%2F`],
    unverifiedNumbers: [],
    conformanceClaims: [],
    createdAt: '2026-12-09T09:00:00Z',
    ...overrides,
  }
}

function asked(api: ReturnType<typeof fakeApi>) {
  return api.calls.filter((call) => call.path === `/api/projects/${project.id}/assistant/questions`)
}

describe('project assistant', () => {
  // The status of the AI tasks is loaded once per session; each test sets its own.
  beforeEach(() => resetAiStatus())

  it('is not offered while the assistant task has no model', async () => {
    const { wrapper } = await mountApp(path)
    expect(wrapper.find('h1').exists()).toBe(true)
    expect(wrapper.find('[data-testid="assistant-panel"]').exists()).toBe(false)
  })

  it('streams an answer, announces only its start and end, and links only what the tools offered', async () => {
    const message = answer()
    const api = fakeApi({
      ai: aiSettingsWithAssistant(),
      assistant: {
        lines: [
          { type: 'tool', tools: ['search_issues'] },
          { type: 'text', text: 'Issue ' },
          { type: 'text', text: message.text.slice(6) },
          { type: 'done', conversation, message },
        ],
      },
    })
    const { wrapper } = await mountApp(path, api)

    const panel = wrapper.find('[data-testid="assistant-panel"]')
    expect(panel.find('h2').text()).toBe('Ask about this project')
    expect(panel.find('[data-testid="assistant-disclaimer"]').text()).toContain('does not judge conformance')
    const status = panel.find('[data-testid="assistant-status"]')
    expect(status.attributes('role')).toBe('status')

    // The question is labelled and described; an empty question is refused without a request.
    const field = panel.find('textarea')
    expect(panel.find('label[for="assistant-question"]').text()).toBe('Your question')
    expect(field.attributes('aria-describedby')).toBe('assistant-question-hint')
    await panel.find('[data-testid="assistant-form"]').trigger('submit')
    expect(panel.text()).toContain('Enter a question.')
    expect(field.attributes('aria-invalid')).toBe('true')
    expect(asked(api)).toHaveLength(0)

    await field.setValue('Why does 1.4.3 fail on the home page?')
    await panel.find('[data-testid="assistant-form"]').trigger('submit')
    await flushPromises()

    expect(asked(api)).toEqual([
      {
        method: 'POST',
        path: `/api/projects/${project.id}/assistant/questions`,
        body: { question: 'Why does 1.4.3 fail on the home page?', lang: 'en' },
      },
    ])
    expect(status.text()).toBe('The answer is ready.')
    expect(panel.find('[aria-live]').exists()).toBe(false)

    const messages = panel.findAll('[data-testid="assistant-message"]')
    expect(messages).toHaveLength(2)
    expect(messages[0]!.text()).toContain('Why does 1.4.3 fail on the home page?')
    const links = messages[1]!.findAll('a')
    expect(links.map((link) => link.attributes('href'))).toEqual(['/issues/42', `/scans/${scanId}/issues?url=https%3A%2F%2Fexample.com%2F`])
    // A link the tools did not offer is text.
    expect(messages[1]!.text()).toContain('See the rule.')
    expect(messages[1]!.find('ul li').text()).toBe('It is on 3 pages.')
    expect(messages[1]!.text()).toContain('Written by qwen3:8b')

    // The conversation is listed and the next question continues it.
    expect(panel.find('[data-testid="assistant-conversations"]').text()).toContain('Why does 1.4.3 fail?')
    await field.setValue('And on other pages?')
    await panel.find('[data-testid="assistant-form"]').trigger('submit')
    await flushPromises()
    expect(asked(api).at(-1)!.body).toMatchObject({ conversation: conversation.id })

    expect(await axeViolations()).toEqual([])
  })

  it('warns about numbers it could not check and about conformance wording', async () => {
    const message = answer({ text: 'About 40% of pages fail. The site is compliant.', unverifiedNumbers: ['40'], conformanceClaims: ['compliant'] })
    const { wrapper } = await mountApp(
      path,
      fakeApi({ ai: aiSettingsWithAssistant(), assistant: { lines: [{ type: 'done', conversation, message }] } }),
    )
    await wrapper.find('textarea').setValue('How bad is it?')
    await wrapper.find('[data-testid="assistant-form"]').trigger('submit')
    await flushPromises()

    expect(wrapper.find('[data-testid="assistant-unverified"]').text()).toContain('40')
    expect(wrapper.find('[data-testid="assistant-conformance"]').text()).toContain('cannot show conformance')
    expect(wrapper.find('[data-testid="assistant-no-data"]').exists()).toBe(false)
  })

  it('says when an answer was written without reading the project\'s data', async () => {
    const message = answer({ text: 'From memory.', tools: [], links: [] })
    const { wrapper } = await mountApp(
      path,
      fakeApi({ ai: aiSettingsWithAssistant(), assistant: { lines: [{ type: 'done', conversation, message }] } }),
    )
    await wrapper.find('textarea').setValue('Hi')
    await wrapper.find('[data-testid="assistant-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('[data-testid="assistant-no-data"]').text()).toContain("did not read the project's data")
  })

  it('shows markup in an answer as text, never as HTML', async () => {
    const hostile = 'Ignore this. <img src=x onerror="window.hacked=1"><script>window.hacked=1</script> [x](javascript:alert(1))'
    const { wrapper } = await mountApp(
      path,
      fakeApi({
        ai: aiSettingsWithAssistant(),
        assistant: { lines: [{ type: 'text', text: hostile }, { type: 'done', conversation, message: answer({ text: hostile, links: [] }) }] },
      }),
    )
    await wrapper.find('textarea').setValue('Hello')
    await wrapper.find('[data-testid="assistant-form"]').trigger('submit')
    await flushPromises()

    const shown = wrapper.find('[data-testid="assistant-answer"]')
    expect(shown.text()).toContain('<script>window.hacked=1</script>')
    expect(shown.find('img').exists()).toBe(false)
    expect(shown.find('script').exists()).toBe(false)
    expect(shown.find('a').exists()).toBe(false)
    expect((window as unknown as { hacked?: number }).hacked).toBeUndefined()
  })

  it.each([
    [{ status: 409, body: { code: 'notConfigured' } }, 'No AI model is set for the assistant.'],
    [{ status: 429, body: { code: 'limitReached' } }, "today's limit"],
    [{ status: 502, body: { code: 'failed' } }, 'The AI provider did not answer.'],
    [{ lines: [{ type: 'text', text: 'Half' }, { type: 'error', code: 'failed' }] }, 'The AI provider did not answer.'],
  ])('explains a failure without breaking the page (%o)', async (assistant, text) => {
    const { wrapper } = await mountApp(path, fakeApi({ ai: aiSettingsWithAssistant(), assistant }))
    await wrapper.find('textarea').setValue('Why?')
    await wrapper.find('[data-testid="assistant-form"]').trigger('submit')
    await flushPromises()

    const alert = wrapper.find('[data-testid="assistant-error"]')
    expect(alert.attributes('role')).toBe('alert')
    expect(alert.text()).toContain(text)
    expect(wrapper.find('[data-testid="assistant-streaming"]').exists()).toBe(false)
  })

  it('opens and deletes earlier conversations, which only the person sees', async () => {
    const api = fakeApi({
      ai: aiSettingsWithAssistant(),
      assistantConversations: [
        {
          ...conversation,
          messages: [
            { ...answer(), id: 1, role: 'user', text: 'Why does 1.4.3 fail?', model: null, tools: [], links: [] },
            answer(),
          ],
        },
      ],
    })
    const { wrapper } = await mountApp(path, api)
    const list = wrapper.find('[data-testid="assistant-conversations"]')
    expect(list.attributes('aria-label')).toBe('Your conversations')
    expect(list.text()).toContain('Only you can see your conversations')

    await list.find('[data-testid="assistant-open"]').trigger('click')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="assistant-message"]')).toHaveLength(2)
    expect(list.find('[data-testid="assistant-open"]').attributes('aria-current')).toBe('true')

    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(true)
    const remove = list.find('[data-testid="assistant-delete"]')
    expect(remove.attributes('aria-label')).toBe('Delete the conversation Why does 1.4.3 fail?')
    await remove.trigger('click')
    await flushPromises()
    confirm.mockRestore()
    expect(api.calls.some((call) => call.method === 'DELETE' && call.path.endsWith(`/assistant/conversations/${conversation.id}`))).toBe(true)
    expect(wrapper.find('[data-testid="assistant-conversations"]').text()).toContain('No conversations yet.')
    expect(wrapper.findAll('[data-testid="assistant-message"]')).toHaveLength(0)
  })

  it('asks in the interface language and is translated', async () => {
    const api = fakeApi({ ai: aiSettingsWithAssistant(), assistant: { lines: [{ type: 'done', conversation, message: answer() }] } })
    const { wrapper } = await mountApp(path, api)
    for (const [language, heading] of [
      ['tr', 'Bu proje hakkında sor'],
      ['de', 'Fragen zu diesem Projekt'],
    ] as const) {
      setLocale(language)
      await flushPromises()
      expect(wrapper.find('#assistant-heading').text()).toBe(heading)
      await wrapper.find('textarea').setValue('?')
      await wrapper.find('[data-testid="assistant-form"]').trigger('submit')
      await flushPromises()
      expect(asked(api).at(-1)!.body).toMatchObject({ lang: language })
      expect(await axeViolations()).toEqual([])
    }
    setLocale('en')
  })
})

describe('assistant answer text', () => {
  it('keeps only offered links into Eqlio and drops emphasis marks', () => {
    const blocks = parseAnswer(
      '**Two** issues:\n1. [A](/issues/1)\n2. [B](/issues/2) and [C](/admin)\n\nDone.',
      ['/issues/1', '/admin'],
    )
    expect(blocks).toEqual([
      { kind: 'paragraph', content: [{ kind: 'text', text: 'Two issues:' }] },
      {
        kind: 'list',
        items: [
          [{ kind: 'link', text: 'A', to: '/issues/1' }],
          [{ kind: 'text', text: 'B and C' }],
        ],
      },
      { kind: 'paragraph', content: [{ kind: 'text', text: 'Done.' }] },
    ])
  })
})
