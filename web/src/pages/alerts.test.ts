import { flushPromises } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import { setLocale } from '@/i18n'
import { configuredMail, delivery, fakeApi, mountApp, project, webhook } from '@/test/app'
import { axeViolations } from '@/test/axe'

describe('mail settings', () => {
  it('sets a mail server without ever showing the password, and sends a test message', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp('/settings/mail', api)

    expect(wrapper.find('h1').text()).toBe('E-mail')
    expect(wrapper.find('[data-testid="mail-state"]').text()).toContain('No mail server is set')
    expect(wrapper.find('[data-testid="mail-test-form"]').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])

    // Missing fields are named, and focus goes to the first.
    await wrapper.find('[data-testid="mail-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#mail-host-error').text()).toBe("Enter the mail server's host name or address.")
    expect(wrapper.find('#mail-fromAddress-error').text()).toBe("Enter the sender's e-mail address.")
    expect(document.activeElement?.id).toBe('mail-host')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('#mail-host').setValue('smtp.example.org')
    await wrapper.find('#mail-security-1').setValue(true) // TLS: the port follows
    expect((wrapper.find('#mail-port').element as HTMLInputElement).value).toBe('465')
    await wrapper.find('#mail-userName').setValue('eqlio@example.org')
    await wrapper.find('#mail-password').setValue('smtp secret 123')
    await wrapper.find('#mail-fromAddress').setValue('eqlio@example.org')
    await wrapper.find('[data-testid="mail-form"]').trigger('submit')
    await flushPromises()

    const saved = api.calls.find((call) => call.method === 'PUT' && call.path === '/api/settings/mail')
    expect(saved?.body).toEqual({
      host: 'smtp.example.org',
      port: 465,
      security: 'tls',
      userName: 'eqlio@example.org',
      password: 'smtp secret 123',
      fromAddress: 'eqlio@example.org',
      fromName: '',
    })
    // The password is gone from the page once saved; the hint says one is stored.
    expect((wrapper.find('#mail-password').element as HTMLInputElement).value).toBe('')
    expect(wrapper.find('#mail-password-hint').text()).toContain('A password is stored')
    expect(wrapper.html()).not.toContain('smtp secret 123')
    expect(wrapper.find('[data-testid="mail-state"]').text()).toContain('A mail server is set')

    // A stored password is not sent to another server unless it is entered again.
    await wrapper.find('#mail-host').setValue('mail.example.net')
    await wrapper.find('[data-testid="mail-form"]').trigger('submit')
    await flushPromises()
    expect(wrapper.find('#mail-password-error').text()).toContain('Enter the password again')
    expect(document.activeElement?.id).toBe('mail-password')
    await wrapper.find('#mail-host').setValue('smtp.example.org')

    // The test message: sent, and not sent with the server's reason, both announced.
    await wrapper.find('#mail-test-to').setValue('me@example.org')
    await wrapper.find('[data-testid="mail-test-form"]').trigger('submit')
    await flushPromises()
    const result = wrapper.find('[data-testid="mail-test-result"]')
    expect(result.attributes('role')).toBe('status')
    expect(result.text()).toContain('The test message was sent to me@example.org.')
    expect(api.calls.find((call) => call.path === '/api/settings/mail/test')?.body).toEqual({ to: 'me@example.org', language: 'en' })

    await wrapper.find('#mail-test-to').setValue('me@unreachable.example')
    await wrapper.find('[data-testid="mail-test-form"]').trigger('submit')
    await flushPromises()
    expect(result.text()).toBe('The test message could not be sent: Could not reach the mail server: Connection refused')
    expect(await axeViolations()).toEqual([])

    await wrapper.find('[data-testid="mail-remove"]').trigger('click')
    await flushPromises()
    expect(api.mail.configured).toBe(false)
    expect(wrapper.find('[data-testid="mail-state"]').text()).toContain('No mail server is set')
  })

  it('is in the sidebar and reads in Turkish and German', async () => {
    const { wrapper } = await mountApp('/settings/mail', fakeApi({ mail: configuredMail() }))
    const link = wrapper.findAll('nav a').find((a) => a.text() === 'E-mail')
    expect(link?.attributes('aria-current')).toBe('page')

    await setLocale('tr')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('E-posta')
    expect(wrapper.find('#mail-password-hint').text()).toContain('Kayıtlı bir parola var')
    await setLocale('de')
    await flushPromises()
    expect(wrapper.find('h1').text()).toBe('E-Mail')
    expect(wrapper.find('[data-testid="mail-test-send"]').text()).toBe('Testnachricht senden')
    await setLocale('en')
  })
})

describe('project alerts', () => {
  it('hides the e-mail settings while no mail server is set', async () => {
    const { wrapper } = await mountApp(`/projects/${project.id}`)
    expect(wrapper.find('[data-testid="alerts-mail-section"]').exists()).toBe(false)
    expect(wrapper.find('[data-testid="webhooks-section"]').exists()).toBe(true)
  })

  it('saves who is told by e-mail and when', async () => {
    const api = fakeApi({ mail: configuredMail() })
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)
    const section = wrapper.find('[data-testid="alerts-mail-section"]')
    expect(section.find('h2').text()).toBe('Alerts by e-mail')
    expect(section.find('[data-testid="alerts-mail-unsaved"]').exists()).toBe(true)
    expect((section.find('#alerts-new-issues-1').element as HTMLInputElement).checked).toBe(true)

    await section.find('#alerts-recipients').setValue('web@example.org\nnot-an-address')
    await section.find('#alerts-score-drop').setValue('200')
    await section.find('form').trigger('submit')
    await flushPromises()
    expect(section.find('#alerts-recipients-error').text()).toBe('not-an-address is not an e-mail address.')
    expect(section.find('#alerts-score-drop-error').text()).toBe('Enter a whole number from 1 to 100, or leave it empty.')
    expect(document.activeElement?.id).toBe('alerts-recipients')
    expect(await axeViolations()).toEqual([])

    await section.find('#alerts-recipients').setValue('web@example.org, lead@example.org')
    await section.find('#alerts-new-issues-2').setValue(true)
    await section.find('#alerts-scan-failed').setValue(false)
    await section.find('#alerts-score-drop').setValue('5')
    await section.find('form').trigger('submit')
    await flushPromises()
    expect(api.calls.find((call) => call.method === 'PUT' && call.path === `/api/projects/${project.id}/alerts`)?.body).toEqual({
      recipients: ['web@example.org', 'lead@example.org'],
      newIssues: 'serious',
      scanFailed: false,
      scoreDrop: 5,
    })
    expect(section.find('[data-testid="alerts-mail-unsaved"]').exists()).toBe(false)
    expect((section.find('#alerts-recipients').element as HTMLTextAreaElement).value).toBe('web@example.org\nlead@example.org')

    await setLocale('tr')
    await flushPromises()
    expect(section.find('h2').text()).toBe('E-posta uyarıları')
    await setLocale('de')
    await flushPromises()
    expect(section.find('h2').text()).toBe('Benachrichtigungen per E-Mail')
    await setLocale('en')
  })
})

describe('webhooks', () => {
  it('adds a webhook with a generated secret, which the page then forgets', async () => {
    const api = fakeApi()
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)
    const section = wrapper.find('[data-testid="webhooks-section"]')
    expect(section.find('[data-testid="webhooks-empty"]').text()).toBe('No webhooks yet.')

    await section.find('[data-testid="webhook-add"]').trigger('click')
    await flushPromises()
    expect(document.activeElement?.id).toBe('webhook-kind')

    // An internal address is refused by the server, with a translated reason.
    await section.find('#webhook-url').setValue('http://10.0.0.5/hook')
    await section.find('[data-testid="webhook-generate"]').trigger('click')
    const secret = (section.find('#webhook-secret').element as HTMLInputElement).value
    expect(secret).toMatch(/^[0-9a-f]{64}$/)
    await section.find('[data-testid="webhook-form"]').trigger('submit')
    await flushPromises()
    expect(section.find('#webhook-url-error').text()).toBe(
      'This address is on the internal network. Webhooks are sent there only when the installation allows it in its settings.',
    )
    expect(document.activeElement?.id).toBe('webhook-url')
    expect(await axeViolations()).toEqual([])

    await section.find('#webhook-url').setValue('https://hooks.example.org/eqlio')
    await section.find('#webhook-events-3').setValue(false) // no fixed issues
    await section.find('[data-testid="webhook-form"]').trigger('submit')
    await flushPromises()

    const created = api.calls.filter((call) => call.method === 'POST' && call.path === `/api/projects/${project.id}/webhooks`).at(-1)
    expect(created?.body).toEqual({
      kind: 'webhook',
      url: 'https://hooks.example.org/eqlio',
      secret,
      events: ['scan.completed', 'scan.failed', 'issues.new'],
      enabled: true,
    })
    expect(section.find('[data-testid="webhook-form"]').exists()).toBe(false)
    expect(wrapper.html()).not.toContain(secret)
    const item = section.find('[data-testid="webhook-item"]')
    expect(item.find('h3').text()).toBe('https://hooks.example.org/eqlio')
    expect(item.text()).toContain('Scan completed, Scan failed, New issues')
    expect(item.find('[data-testid="webhook-last-delivery"]').text()).toBe('Nothing sent yet.')
  })

  it('sends a test event, lists the deliveries in a table and removes a webhook', async () => {
    const hook = webhook({ lastDelivery: delivery() })
    const api = fakeApi({
      webhooks: { [project.id]: [hook] },
      deliveries: {
        [hook.id]: [
          delivery(),
          delivery({
            id: '0193c000-0000-7000-8000-0000000000d2',
            event: 'scan.completed',
            status: 'pending',
            attempts: 2,
            responseStatus: 503,
            error: 'The receiver answered 503.',
            nextAttemptAt: '2026-12-03T10:35:00Z',
          }),
        ],
      },
      webhookTest: { ok: false, error: 'The receiver answered 401.' },
    })
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)
    const section = wrapper.find('[data-testid="webhooks-section"]')
    expect(section.find('[data-testid="webhook-last-delivery"]').text()).toContain('New issues: Received (status 204)')

    const toggle = section.find('[data-testid="webhook-deliveries-toggle"]')
    expect(toggle.attributes('aria-expanded')).toBe('false')
    await toggle.trigger('click')
    await flushPromises()
    expect(toggle.attributes('aria-expanded')).toBe('true')
    const table = section.find('[data-testid="webhook-deliveries"] table')
    expect(table.find('caption').text()).toBe('The 50 most recent deliveries, newest first')
    expect(table.findAll('thead th').map((th) => th.text())).toEqual(['Time', 'Event', 'Result', 'Reason'])
    expect(table.findAll('tbody tr')[1]!.text()).toContain('Attempts: 2')
    const rows = table.findAll('tbody tr')
    expect(rows).toHaveLength(2)
    expect(rows[1]!.text()).toContain('Failed; next attempt')
    expect(rows[1]!.find('[lang="en"]').text()).toBe('The receiver answered 503.')
    expect(await axeViolations()).toEqual([])

    await section.find('[data-testid="webhook-test"]').trigger('click')
    await flushPromises()
    expect(section.find('[data-testid="webhook-last-delivery"]').text()).toContain('Test event: Failed; not tried again')
    expect(section.findAll('[data-testid="webhook-deliveries"] tbody tr')).toHaveLength(3)

    await section.findAll('[data-testid="webhook-item"] button').find((b) => b.text().startsWith('Remove'))!.trigger('click')
    await flushPromises()
    const confirm = document.querySelector<HTMLButtonElement>('[data-testid="webhook-remove-confirm"]')
    expect(document.querySelector('[role="alertdialog"]')?.textContent).toContain('https://hooks.example.org/eqlio')
    confirm!.click()
    await flushPromises()
    expect(api.calls.some((call) => call.method === 'DELETE' && call.path === `/api/projects/${project.id}/webhooks/${hook.id}`)).toBe(true)
    expect(section.find('[data-testid="webhooks-empty"]').exists()).toBe(true)
  })

  it('keeps the stored secret when a webhook is changed without one', async () => {
    const hook = webhook()
    const api = fakeApi({ webhooks: { [project.id]: [hook] } })
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)
    const section = wrapper.find('[data-testid="webhooks-section"]')

    await section.find(`#webhook-edit-${hook.id}`).trigger('click')
    await flushPromises()
    expect(section.find('#webhook-secret-hint').text()).toContain('Leave it empty to keep the stored secret')
    await section.find('#webhook-enabled').setValue(false)
    await section.find('[data-testid="webhook-form"]').trigger('submit')
    await flushPromises()

    const saved = api.calls.find((call) => call.method === 'PUT' && call.path === `/api/projects/${project.id}/webhooks/${hook.id}`)
    expect(saved?.body).toEqual({ url: hook.url, events: hook.events, enabled: false })
    expect(section.find('[data-testid="webhook-item"]').text()).toContain('Off')
    expect(document.activeElement?.id).toBe(`webhook-edit-${hook.id}`)

    await setLocale('tr')
    await flushPromises()
    expect(section.find('h2').text()).toBe("Webhook'lar ve sohbet kanalları")
    expect(section.find('[data-testid="webhook-item"]').text()).toContain('Kapalı')
    await setLocale('de')
    await flushPromises()
    expect(section.find('[data-testid="webhook-item"]').text()).toContain('Inaktiv')
    await setLocale('en')
  })

  it('adds a chat channel whose address is never shown again, and sends it a test message', async () => {
    const api = fakeApi({ webhooks: { [project.id]: [] } })
    const { wrapper } = await mountApp(`/projects/${project.id}`, api)
    const section = wrapper.find('[data-testid="webhooks-section"]')

    await section.find('[data-testid="webhook-add"]').trigger('click')
    await flushPromises()
    await section.find('#webhook-kind-1').setValue(true) // Slack
    await flushPromises()
    expect(section.find('label[for="webhook-url"]').text()).toContain('Channel address')
    expect(section.find('#webhook-url-hint').text()).toContain('https://hooks.slack.com/services/')
    expect(section.find('#webhook-url-hint').text()).toContain('stored encrypted and never shown again')
    expect(section.find('#webhook-secret').exists()).toBe(false)
    expect(await axeViolations()).toEqual([])

    // An address that is not Slack's is refused, with a translated reason.
    await section.find('#webhook-url').setValue('https://example.org/services/T0/B0/x')
    await section.find('[data-testid="webhook-form"]').trigger('submit')
    await flushPromises()
    expect(section.find('#webhook-url-error').text()).toBe(
      'Use the address Slack gives: an https address on its own domain. Other addresses are refused unless the installation allows them.',
    )
    expect(document.activeElement?.id).toBe('webhook-url')

    const address = 'https://hooks.slack.com/services/T000/B000/very-secret-token'
    await section.find('#webhook-url').setValue(address)
    await section.find('[data-testid="webhook-form"]').trigger('submit')
    await flushPromises()
    const created = api.calls.filter((call) => call.method === 'POST' && call.path === `/api/projects/${project.id}/webhooks`).at(-1)
    expect(created?.body).toEqual({ kind: 'slack', url: address, events: ['scan.completed', 'scan.failed', 'issues.new', 'issues.fixed'], enabled: true })
    expect(wrapper.html()).not.toContain('very-secret-token')
    const item = section.find('[data-testid="webhook-item"]')
    expect(item.find('h3').text()).toBe('Slack channel (hooks.slack.com)')
    expect(item.find('[data-testid="webhook-test"]').text()).toContain('Send a test message')

    await item.find('[data-testid="webhook-test"]').trigger('click')
    await flushPromises()
    expect(item.find('[data-testid="webhook-last-delivery"]').text()).toContain('Test event: Received (status 200)')

    // Changing it without an address keeps the stored one; the type is shown, not offered.
    const hook = api.webhooks[project.id]![0]!
    await section.find(`#webhook-edit-${hook.id}`).trigger('click')
    await flushPromises()
    expect(section.find('#webhook-kind').exists()).toBe(false)
    expect(section.find('[data-testid="webhook-kind-shown"]').text()).toBe('Slack')
    expect((section.find('#webhook-url').element as HTMLInputElement).value).toBe('')
    expect(section.find('#webhook-url-hint').text()).toContain('Leave it empty to keep the stored address')
    await section.find('#webhook-events-3').setValue(false)
    await section.find('[data-testid="webhook-form"]').trigger('submit')
    await flushPromises()
    const saved = api.calls.find((call) => call.method === 'PUT' && call.path === `/api/projects/${project.id}/webhooks/${hook.id}`)
    expect(saved?.body).toEqual({ events: ['scan.completed', 'scan.failed', 'issues.new'], enabled: true })
    expect(api.webhookSecrets[hook.id]).toBe(address)
    expect(await axeViolations()).toEqual([])

    for (const [locale, heading, test] of [
      ['tr', 'Slack kanalı (hooks.slack.com)', 'Deneme iletisi gönder'],
      ['de', 'Slack-Kanal (hooks.slack.com)', 'Testnachricht senden'],
      ['fr', 'Canal Slack (hooks.slack.com)', 'Envoyer un message de test'],
      ['es', 'Canal de Slack (hooks.slack.com)', 'Enviar un mensaje de prueba'],
    ] as const) {
      await setLocale(locale)
      await flushPromises()
      expect(section.find('[data-testid="webhook-item"] h3').text()).toBe(heading)
      expect(section.find('[data-testid="webhook-test"]').text()).toContain(test)
    }
    await setLocale('en')
  })
})
