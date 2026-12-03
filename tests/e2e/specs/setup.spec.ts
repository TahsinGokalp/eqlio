import { expect, test } from '@playwright/test'
import { checkPage, email, fakeModel, password, providerName, t } from './helpers'

// A clean installation: the first visit asks for the administrator account. Then the fake AI provider is added and
// chosen for both tasks, so the language runs can ask for explanations and fixes.
test('first-run setup and an AI provider', async ({ page }) => {
  await page.goto('/')
  await expect(page).toHaveURL(/\/setup$/)
  await checkPage(page, 'en', 'setup')

  await page.locator('#setup-email').fill(email)
  await page.locator('#setup-password').fill(password)
  await page.locator('#setup-confirmation').fill(password)
  await page.locator('form button[type=submit]').click()
  await expect(page).toHaveURL(/\/$/)

  // Setup is done once: the setup page now sends a signed-in user to the projects.
  await page.goto('/setup')
  await expect(page).not.toHaveURL(/\/setup$/)

  await page.goto('/settings/ai/providers/new')
  await checkPage(page, 'en', 'new AI provider')
  await page.locator('#ai-provider-name').fill(providerName)
  await page.locator('#ai-provider-baseUrl').fill('http://fakeai:8080/v1')
  await page.locator('form button[type=submit]').click()
  await expect(page).toHaveURL(/\/settings\/ai$/)

  await page.getByTestId('test-provider').click()
  await expect(page.getByTestId('test-result')).toContainText(fakeModel)

  for (const task of ['explain', 'fix']) {
    await page.locator(`#ai-task-${task}-providerId`).selectOption({ label: providerName })
    await page.locator(`#ai-task-${task}-model`).fill(fakeModel)
  }
  await page.getByRole('button', { name: t('en', 'ai.tasks.save') }).click()
  await expect(page.getByText(t('en', 'ai.tasks.saved'))).toBeVisible()
  await checkPage(page, 'en', 'AI settings')
})
