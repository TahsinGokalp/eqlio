<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, ValidationError, type ScanDetail, type ScanIssue, type ScanSummary } from './api'
import { locales, setLocale, type LocaleCode } from './i18n'

const { t, locale, d } = useI18n()

const url = ref('')
const submitting = ref(false)
const formError = ref('')
const scans = ref<ScanSummary[]>([])
const selected = ref<ScanDetail | null>(null)
const resultError = ref('')
const urlInput = ref<HTMLInputElement | null>(null)
const resultHeading = ref<HTMLHeadingElement | null>(null)

let timer: number | undefined

const impactOrder: ScanIssue['impact'][] = ['critical', 'serious', 'moderate', 'minor']

const groupedIssues = computed(() => {
  const groups = new Map<string, { rule: ScanIssue; elements: ScanIssue[] }>()

  for (const issue of selected.value?.issues ?? []) {
    const group = groups.get(issue.ruleId) ?? { rule: issue, elements: [] }
    group.elements.push(issue)
    groups.set(issue.ruleId, group)
  }

  return [...groups.values()].sort(
    (a, b) => impactOrder.indexOf(a.rule.impact) - impactOrder.indexOf(b.rule.impact),
  )
})

const hasActiveScans = computed(() =>
  scans.value.some((scan) => scan.status === 'pending' || scan.status === 'running'),
)

async function refresh() {
  try {
    scans.value = await api.listScans()

    const current = selected.value?.summary
    if (current && (current.status === 'pending' || current.status === 'running')) {
      selected.value = await api.getScan(current.id)
    }
  } catch {
    // The list is refreshed again on the next tick...
  }

  timer = window.setTimeout(refresh, hasActiveScans.value ? 2000 : 15000)
}

async function submit() {
  formError.value = ''
  submitting.value = true

  try {
    const scan = await api.createScan(url.value)
    url.value = ''
    scans.value = [scan, ...scans.value]
    window.clearTimeout(timer)
    timer = window.setTimeout(refresh, 1500)
    await show(scan.id)
  } catch (error) {
    formError.value = error instanceof ValidationError ? t('scan.invalidUrl') : t('scan.failedToStart')
    await nextTick()
    urlInput.value?.focus()
  } finally {
    submitting.value = false
  }
}

async function show(id: string) {
  resultError.value = ''

  try {
    selected.value = await api.getScan(id)
  } catch {
    selected.value = null
    resultError.value = t('result.loadFailed')
  }

  await nextTick()
  resultHeading.value?.focus()
}

function changeLocale(event: Event) {
  setLocale((event.target as HTMLSelectElement).value as LocaleCode)
}

onMounted(refresh)
onBeforeUnmount(() => window.clearTimeout(timer))
</script>

<template>
  <header class="site-header">
    <div class="brand">
      <span class="brand-name">Eqlio</span>
      <span class="brand-tagline">{{ t('tagline') }}</span>
    </div>
    <label class="language">
      <span>{{ t('language') }}</span>
      <select :value="locale" @change="changeLocale">
        <option v-for="item in locales" :key="item.code" :value="item.code" :lang="item.code">
          {{ item.name }}
        </option>
      </select>
    </label>
  </header>

  <main>
    <section aria-labelledby="scan-heading">
      <h1 id="scan-heading">{{ t('scan.heading') }}</h1>
      <form class="scan-form" novalidate @submit.prevent="submit">
        <label for="scan-url">{{ t('scan.urlLabel') }}</label>
        <p id="scan-url-hint" class="hint">{{ t('scan.urlHint') }}</p>
        <div class="scan-form-row">
          <input
            id="scan-url"
            ref="urlInput"
            v-model="url"
            type="url"
            inputmode="url"
            autocomplete="url"
            required
            :aria-invalid="formError ? 'true' : undefined"
            :aria-describedby="formError ? 'scan-url-hint scan-url-error' : 'scan-url-hint'"
          />
          <button type="submit" :disabled="submitting">
            {{ submitting ? t('scan.submitting') : t('scan.submit') }}
          </button>
        </div>
        <p v-if="formError" id="scan-url-error" class="error" role="alert">{{ formError }}</p>
      </form>
    </section>

    <section aria-labelledby="scans-heading">
      <h2 id="scans-heading">{{ t('scans.heading') }}</h2>
      <p v-if="scans.length === 0">{{ t('scans.empty') }}</p>
      <div v-else class="table-wrap">
        <table>
          <thead>
            <tr>
              <th scope="col">{{ t('scans.page') }}</th>
              <th scope="col">{{ t('scans.status') }}</th>
              <th scope="col" class="number">{{ t('scans.issues') }}</th>
              <th scope="col">{{ t('scans.started') }}</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="scan in scans" :key="scan.id">
              <th scope="row">
                <button
                  type="button"
                  class="link"
                  :aria-label="t('scans.view', { url: scan.url })"
                  :aria-current="selected?.summary.id === scan.id ? 'true' : undefined"
                  @click="show(scan.id)"
                >
                  {{ scan.pageTitle || scan.url }}
                </button>
                <span v-if="scan.pageTitle" class="sub">{{ scan.url }}</span>
              </th>
              <td>
                <span class="status" :data-status="scan.status">{{ t(`status.${scan.status}`) }}</span>
              </td>
              <td class="number">{{ scan.status === 'completed' ? scan.issueCount : '–' }}</td>
              <td>{{ d(new Date(scan.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>

    <section v-if="selected || resultError" aria-labelledby="result-heading" aria-live="polite">
      <h2 id="result-heading" ref="resultHeading" tabindex="-1">{{ t('result.heading') }}</h2>
      <p v-if="resultError" class="error">{{ resultError }}</p>

      <template v-if="selected">
        <p class="result-url">{{ selected.summary.url }}</p>

        <p v-if="selected.summary.status === 'pending' || selected.summary.status === 'running'">
          {{ t(`status.${selected.summary.status}`) }}…
        </p>

        <p v-else-if="selected.summary.status === 'failed'" class="error">
          {{ t('result.failed') }} {{ selected.summary.error }}
        </p>

        <template v-else>
          <p class="count">{{ t('result.issueCount', selected.issues.length) }}</p>
          <p class="notice">{{ t('result.notice') }}</p>
          <p v-if="selected.issues.length === 0">{{ t('result.noIssues') }}</p>

          <ul class="issues">
            <li v-for="group in groupedIssues" :key="group.rule.ruleId" class="issue">
              <h3>
                <span class="impact" :data-impact="group.rule.impact">{{ t(`impact.${group.rule.impact}`) }}</span>
                {{ group.rule.help }}
              </h3>
              <p v-if="group.rule.description">{{ group.rule.description }}</p>
              <p class="meta">
                <code>{{ group.rule.ruleId }}</code>
                <a v-if="group.rule.helpUrl" :href="group.rule.helpUrl" target="_blank" rel="noopener noreferrer">
                  {{ t('result.learnMore') }}
                </a>
              </p>
              <details>
                <summary>{{ t('result.element') }} ({{ group.elements.length }})</summary>
                <ul class="elements">
                  <li v-for="(element, index) in group.elements" :key="index">
                    <code class="selector">{{ element.selector }}</code>
                    <pre v-if="element.html"><code>{{ element.html }}</code></pre>
                  </li>
                </ul>
              </details>
            </li>
          </ul>
        </template>
      </template>
    </section>
  </main>
</template>
