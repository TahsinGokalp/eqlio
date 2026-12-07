import { defineConfig } from '@playwright/test'

// Runs inside the Compose network (see compose.e2e.yml and run.sh): the installation is at BASE_URL, the test site
// at http://site and the fake AI provider at http://fakeai:8080/v1.
export default defineConfig({
  testDir: './specs',
  fullyParallel: false,
  workers: 1,
  retries: 0,
  timeout: 10 * 60_000,
  expect: { timeout: 15_000 },
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'report' }]],
  outputDir: 'results',
  use: {
    baseURL: process.env.BASE_URL ?? 'http://api:8080',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [
    { name: 'setup', testMatch: /setup\.spec\.ts/, use: { locale: 'en-GB' } },
    { name: 'en', testMatch: /mvp\.spec\.ts/, dependencies: ['setup'], use: { locale: 'en-GB' } },
    { name: 'tr', testMatch: /mvp\.spec\.ts/, dependencies: ['setup'], use: { locale: 'tr-TR' } },
    { name: 'de', testMatch: /mvp\.spec\.ts/, dependencies: ['setup'], use: { locale: 'de-DE' } },
    { name: 'fr', testMatch: /mvp\.spec\.ts/, dependencies: ['setup'], use: { locale: 'fr-FR' } },
    { name: 'es', testMatch: /mvp\.spec\.ts/, dependencies: ['setup'], use: { locale: 'es-ES' } },
    { name: 'it', testMatch: /mvp\.spec\.ts/, dependencies: ['setup'], use: { locale: 'it-IT' } },
    { name: 'nl', testMatch: /mvp\.spec\.ts/, dependencies: ['setup'], use: { locale: 'nl-NL' } },
    { name: 'pt', testMatch: /mvp\.spec\.ts/, dependencies: ['setup'], use: { locale: 'pt-PT' } },
    { name: 'pl', testMatch: /mvp\.spec\.ts/, dependencies: ['setup'], use: { locale: 'pl-PL' } },
  ],
})
