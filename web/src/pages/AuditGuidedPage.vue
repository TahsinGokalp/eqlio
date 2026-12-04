<script setup lang="ts">
import { ArrowLeftIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { api, NotFoundError, UnauthorizedError, type Audit, type GuidedOverview } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { selectClass } from '@/lib/audits'
import { useDocumentTitle } from '@/lib/documentTitle'

/** The guided tests of an audit: choose a page of the sample, then a test to start or resume. */
const { t } = useI18n()
const route = useRoute()
const router = useRouter()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const audit = ref<Audit | null>(null)
const overview = ref<GuidedOverview | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
useDocumentTitle(() => (audit.value ? t('guided.documentTitle', { name: audit.value.name }) : undefined))

const page = computed({
  get: () => (typeof route.query.page === 'string' ? route.query.page : ''),
  set: (value: string) => {
    void router.replace({ query: { ...route.query, page: value || undefined } })
  },
})

let request = 0

async function load() {
  const current = ++request
  try {
    const [loadedAudit, loadedOverview] = await Promise.all([
      api.getAudit(projectId.value, auditId.value),
      api.getGuidedOverview(projectId.value, auditId.value),
    ])
    if (current === request) {
      audit.value = loadedAudit
      overview.value = loadedOverview
      error.value = null
      if (page.value === '' && loadedOverview.pages.length > 0 && route.query.page === undefined) {
        page.value = loadedOverview.pages[0]!.url
      }
    }
  } catch (failure) {
    if (current !== request) {
      return
    }
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch([projectId, auditId], load, { immediate: true })

function progress(test: string) {
  return overview.value?.progress.find((p) => p.test === test && p.pageUrl === page.value) ?? null
}

function action(test: string) {
  const found = progress(test)
  const name = t(`guided.tests.${test}.name`)
  if (!found || found.answered === 0) return t('guided.list.start', { test: name })
  return found.complete ? t('guided.list.review', { test: name }) : t('guided.list.resume', { test: name })
}

function pageLabel(url: string, title: string | null) {
  return title ? `${title} (${url})` : url
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('guided.backToAudit') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>
        {{ t('guided.title') }}<template v-if="audit">: {{ audit.name }}</template>
      </PageHeading>
      <p v-if="overview" class="text-muted-foreground text-sm">WCAG {{ overview.wcagVersion }} {{ overview.wcagLevel }}</p>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('audits.notFound') : t('guided.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!overview && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="overview">
      <p class="max-w-3xl">{{ t('guided.intro') }}</p>
      <p v-if="overview.lockedAt" class="max-w-3xl text-sm font-medium" data-testid="guided-locked">{{ t('guided.locked') }}</p>

      <div class="grid max-w-3xl gap-1">
        <label for="guided-page" class="text-sm font-medium">{{ t('guided.page.label') }}</label>
        <p id="guided-page-hint" class="text-muted-foreground text-sm">
          {{ overview.pages.length === 0 ? t('guided.page.noSample') : t('guided.page.hint') }}
        </p>
        <select id="guided-page" v-model="page" :class="selectClass" aria-describedby="guided-page-hint" data-testid="guided-page">
          <option v-for="sample in overview.pages" :key="sample.url" :value="sample.url">{{ pageLabel(sample.url, sample.title) }}</option>
          <option value="">{{ t('guided.page.whole') }}</option>
        </select>
      </div>

      <section aria-labelledby="guided-tests-heading" class="grid gap-3">
        <h2 id="guided-tests-heading" class="text-lg font-semibold">{{ t('guided.list.heading') }}</h2>
        <ul class="grid gap-3 lg:grid-cols-2" data-testid="guided-tests">
          <li
            v-for="test in overview.tests"
            :key="test.id"
            class="bg-card text-card-foreground grid content-start gap-2 rounded-xl border p-4"
            data-testid="guided-test"
          >
            <h3 class="font-medium">{{ t(`guided.tests.${test.id}.name`) }}</h3>
            <p class="text-sm">{{ t(`guided.tests.${test.id}.summary`) }}</p>
            <p class="text-muted-foreground text-sm">
              {{ t('guided.list.steps', test.steps) }} · {{ t('guided.list.criteria', { list: test.criteria.join(', ') }) }}
            </p>
            <p class="text-sm" data-testid="guided-test-progress">
              <template v-if="progress(test.id)?.answered">
                {{ progress(test.id)!.complete ? t('guided.list.complete') : t('guided.list.progress', { answered: progress(test.id)!.answered, total: progress(test.id)!.total }) }}
                <template v-if="progress(test.id)!.failed > 0"> · {{ t('guided.list.failed', progress(test.id)!.failed) }}</template>
              </template>
              <template v-else>{{ t('guided.list.notStarted') }}</template>
            </p>
            <p>
              <RouterLink
                :to="{ name: 'audit-guided-test', params: { id: projectId, auditId, test: test.id }, query: { page: page || undefined } }"
                class="text-primary text-sm font-medium underline underline-offset-4"
                data-testid="guided-test-link"
              >
                {{ action(test.id) }}
              </RouterLink>
            </p>
          </li>
        </ul>
      </section>
    </template>
  </div>
</template>
