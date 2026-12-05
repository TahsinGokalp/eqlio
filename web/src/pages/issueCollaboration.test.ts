import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { linkify } from '@/lib/linkify'
import { axeViolations } from '@/test/axe'
import { fakeApi, mountApp, project, teammate, user } from '@/test/app'

const issuePath = '/issues/101'
const listPath = `/projects/${project.id}/issues`

/** Text that would run script or draw elements if the comment were read as markup. */
const markup = '<img src=x onerror="window.hacked=1"><script>window.hacked=2</script> <b>bold</b> javascript:alert(1) see https://example.com/a?b=1&c=2.'

describe('assigning issues', () => {
  it('assigns an issue on its page, says who has it, and adds it to the activity', async () => {
    const { wrapper, api } = await mountApp(issuePath)

    expect(wrapper.find('[data-testid="issue-assignee"]').text()).toBe('Assigned to: Nobody')
    expect(wrapper.find('#assignee-heading').text()).toBe('Assignee')
    expect(wrapper.find('#issue-assignee').attributes('aria-describedby')).toBe('issue-assignee-hint')
    expect(wrapper.find('[data-testid="assignee-save"]').attributes('disabled')).toBeDefined()

    await wrapper.find('#issue-assignee').setValue(teammate.id)
    await wrapper.find('[data-testid="assignee-panel"] form').trigger('submit')
    await flushPromises()

    expect(api.calls.find((c) => c.method === 'PATCH')!.body).toEqual({ assignee: teammate.id })
    expect(wrapper.find('[data-testid="issue-assignee"]').text()).toBe('Assigned to: dev@example.com')
    expect(wrapper.find('[data-testid="assignee-panel"] [role="status"]').text()).toBe('Assignee saved.')
    expect(wrapper.findAll('[data-testid="issue-activity"] li').at(-1)!.text()).toContain('Assigned to dev@example.com')
    expect(await axeViolations()).toEqual([])

    // Taking it back.
    await wrapper.find('#issue-assignee').setValue('none')
    await wrapper.find('[data-testid="assignee-panel"] form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('[data-testid="issue-assignee"]').text()).toBe('Assigned to: Nobody')
    expect(wrapper.findAll('[data-testid="issue-activity"] li').at(-1)!.text()).toContain('No longer assigned to dev@example.com')
  })

  it('filters the list by assignee and assigns the ticked issues together', async () => {
    const { wrapper, api } = await mountApp(listPath)

    await wrapper.find('#filter-assignee').setValue('me')
    await flushPromises()
    const query = new URL([...api.calls].reverse().find((c) => c.method === 'GET' && c.path.includes('/issues?'))!.path, 'http://localhost')
    expect(query.searchParams.get('assignee')).toBe('me')
    expect(wrapper.find('[data-testid="issue-count"]').text()).toBe('No issues match the filters.')

    await wrapper.find('[data-testid="clear-filters"]').trigger('click')
    await flushPromises()
    for (const box of wrapper.findAll('[data-testid="select-issue"]')) {
      await box.setValue(true)
    }
    expect(wrapper.find('label[for="bulk-assignee"]').text()).toBe('Assign the 2 selected issues to')
    await wrapper.find('#bulk-assignee').setValue(user.id)
    await wrapper.find('[data-testid="bulk-assign-form"]').trigger('submit')
    await flushPromises()

    const post = api.calls.find((c) => c.method === 'POST' && c.path === '/api/issues/status')!
    expect(post.body).toEqual({ ids: expect.arrayContaining([101]), assignee: user.id })
    expect(wrapper.find('[data-testid="bulk-message"]').text()).toBe('2 issues assigned.')
    expect(wrapper.findAll('[data-testid="issue-row-assignee"]').map((a) => a.text())).toEqual([
      'Assigned to admin@example.com',
      'Assigned to admin@example.com',
    ])

    await wrapper.find('#filter-assignee').setValue('me')
    await flushPromises()
    expect(wrapper.findAll('[data-testid="issue-row"]')).toHaveLength(2)
    expect(await axeViolations()).toEqual([])
  })

  it('shows viewers the assignee and the activity without the forms', async () => {
    const { wrapper } = await mountApp(issuePath, fakeApi({ user: { ...user, role: 'viewer' } }))

    expect(wrapper.find('[data-testid="issue-assignee"]').exists()).toBe(true)
    expect(wrapper.find('[data-testid="assignee-panel"]').exists()).toBe(false)
    expect(wrapper.find('#activity-heading').text()).toBe('Activity')
    expect(wrapper.find('[data-testid="comment-form"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="comment-viewer-note"]').text()).toBe('Your role can read comments but not write them.')
    expect(await axeViolations()).toEqual([])
  })
})

describe('comments', () => {
  it('shows a comment as plain text: markup does not run and only web addresses become links', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp(issuePath, api)

    // Empty comments are refused before they are sent, and focus goes to the field.
    await wrapper.find('[data-testid="comment-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#issue-comment-error').text()).toBe('Enter a comment.')
    expect(document.activeElement?.id).toBe('issue-comment')
    expect(api.calls.some((c) => c.path.endsWith('/comments'))).toBe(false)

    await wrapper.find('#issue-comment').setValue(markup)
    await wrapper.find('[data-testid="comment-form"]').trigger('submit')
    await flushPromises()

    expect(api.calls.find((c) => c.method === 'POST' && c.path === '/api/issues/101/comments')!.body).toEqual({ body: markup })
    expect(wrapper.find('[data-testid="activity-message"]').text()).toBe('Comment added.')
    expect((wrapper.find('#issue-comment').element as HTMLTextAreaElement).value).toBe('')

    const comment = wrapper.findAll('[data-testid="activity-comment"]').at(-1)!
    expect(comment.find('h3').text()).toBe('Comment by admin@example.com')
    const text = comment.find('[data-testid="comment-text"]')
    // The markup is shown as it was written, and none of it became an element.
    expect(text.text()).toContain('<img src=x onerror="window.hacked=1"><script>window.hacked=2</script> <b>bold</b>')
    expect(text.findAll('img, script, b')).toHaveLength(0)
    expect(document.querySelector('[data-testid="comment-text"] img')).toBeNull()
    expect((window as unknown as { hacked?: number }).hacked).toBeUndefined()
    // Only the web address is a link; the trailing full stop is not part of it, and javascript: is plain text.
    const links = text.findAll('a')
    expect(links.map((a) => a.attributes('href'))).toEqual(['https://example.com/a?b=1&c=2'])
    expect(links[0]!.attributes('rel')).toBe('noopener noreferrer nofollow')
    expect(links[0]!.text()).toMatch(/^https:\/\/example\.com\/a\?b=1&c=2\s?\(opens in a new tab\)$/)
    expect(await axeViolations()).toEqual([])
  })

  it('edits and deletes a comment, with focus kept in place', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp(issuePath, api)
    await wrapper.find('#issue-comment').setValue('First thought')
    await wrapper.find('[data-testid="comment-form"]').trigger('submit')
    await flushPromises()

    const edit = wrapper.find('[data-testid="comment-edit"]')
    expect(edit.attributes('aria-label')).toMatch(/^Edit the comment by admin@example.com from /)
    await edit.trigger('click')
    await flushPromises()
    const field = wrapper.find('[data-testid="activity-comment"] textarea')
    expect(document.activeElement).toBe(field.element)
    await field.setValue('Second thought')
    await wrapper.find('[data-testid="activity-comment"] form').trigger('submit')
    await flushPromises()

    expect(api.calls.find((c) => c.method === 'PATCH')!.body).toEqual({ body: 'Second thought' })
    expect(wrapper.find('[data-testid="activity-comment"] [data-testid="comment-text"]').text()).toBe('Second thought')
    expect(wrapper.find('[data-testid="activity-comment"]').text()).toContain('edited')
    expect(document.activeElement?.getAttribute('data-testid')).toBe('comment-edit')

    await wrapper.find('[data-testid="comment-delete"]').trigger('click')
    await flushPromises()
    expect(wrapper.find('[data-testid="comment-confirm"]').text()).toContain('Delete this comment? This cannot be undone.')
    expect(document.activeElement?.textContent?.trim()).toBe('Delete comment')
    expect(await axeViolations()).toEqual([])
    ;(document.activeElement as HTMLElement).click()
    await flushPromises()

    expect(api.calls.some((c) => c.method === 'DELETE' && c.path.startsWith('/api/issues/101/comments/'))).toBe(true)
    expect(wrapper.find('[data-testid="activity-comment"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="activity-message"]').text()).toBe('Comment deleted.')
    expect(document.activeElement?.id).toBe('activity-heading')
  })

  it('offers no change to comments of others for members', async () => {
    const api = fakeApi({
      user: { ...user, role: 'member' },
      comments: {
        101: [{ id: 1, issueId: 101, body: 'Not mine', author: 'someone@example.com', createdAt: '2026-12-05T08:00:00Z', editedAt: null, canChange: false }],
      },
    })
    const { wrapper } = await mountApp(issuePath, api)
    expect(wrapper.find('[data-testid="activity-comment"]').text()).toContain('Not mine')
    expect(wrapper.find('[data-testid="comment-edit"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="comment-delete"]').exists()).toBe(false)
  })

  it('reads in Turkish and German', async () => {
    const api = fakeApi({
      comments: {
        101: [{ id: 1, issueId: 101, body: 'Merhaba', author: 'admin@example.com', createdAt: '2026-12-05T08:00:00Z', editedAt: null, canChange: true }],
      },
    })
    const { wrapper } = await mountApp(issuePath, api)
    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('#activity-heading').text()).toBe('Etkinlik')
    expect(wrapper.find('#assignee-heading').text()).toBe('Atanan kişi')
    expect(wrapper.find('[data-testid="activity-comment"] h3').text()).toBe('Yorum: admin@example.com')
    expect(wrapper.find('label[for="issue-comment"]').text()).toBe('Yorum ekleyin')
    expect(wrapper.find('#issue-comment-hint').text()).toContain('@ad@example.org')
    expect(await axeViolations()).toEqual([])
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('#activity-heading').text()).toBe('Aktivität')
    expect(wrapper.find('[data-testid="comment-edit"]').attributes('aria-label')).toMatch(/^Bearbeiten: Kommentar von admin@example.com/)
    expect(wrapper.find('#issue-comment-hint').text()).toContain('@name@example.org')
    await setLocale('en')
  })
})

describe('notification settings', () => {
  it('turns the e-mails about issues off from the account menu', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp('/projects', api)
    await wrapper.find('[data-testid="user-menu"]').trigger('click')
    await flushPromises()
    const item = document.querySelector<HTMLElement>('[data-testid="open-notifications"]')!
    expect(item.textContent).toContain('Notifications')
    item.click()
    await flushPromises()

    const dialog = document.querySelector('[data-testid="notification-settings"]')!
    expect(dialog.textContent).toContain('E-mail me when an issue is assigned to me or a comment mentions me')
    const box = dialog.querySelector<HTMLInputElement>('[data-testid="notify-issues"]')!
    expect(box.checked).toBe(true)
    box.click()
    await flushPromises()
    const language = dialog.querySelector<HTMLSelectElement>('#notify-language')!
    expect(language.disabled).toBe(true)
    expect(await axeViolations()).toEqual([])
    dialog.querySelector('form')!.dispatchEvent(new Event('submit'))
    await flushPromises()

    expect(api.calls.find((c) => c.method === 'PUT' && c.path === '/api/account/notifications')!.body).toEqual({ issues: false, language: 'en' })
    expect(api.notificationSettings).toMatchObject({ issues: false, language: 'en', digest: false })
    // Without a mail server the weekly digest is hidden.
    expect(dialog.querySelector('[data-testid="digest-settings"]')).toBeNull()
  })
})

describe('linkify', () => {
  it('makes links of http and https addresses only, without trailing punctuation', () => {
    expect(linkify('See (https://example.com/x), http://a.test/b. ftp://c.test javascript:alert(1)')).toEqual([
      { text: 'See (' },
      { text: 'https://example.com/x', href: 'https://example.com/x' },
      { text: '), ' },
      { text: 'http://a.test/b', href: 'http://a.test/b' },
      { text: '. ftp://c.test javascript:alert(1)' },
    ])
    expect(linkify('<a href="https://evil.test">x</a>')).toEqual([
      { text: '<a href="' },
      { text: 'https://evil.test', href: 'https://evil.test' },
      { text: '">x</a>' },
    ])
    expect(linkify('')).toEqual([])
  })
})
