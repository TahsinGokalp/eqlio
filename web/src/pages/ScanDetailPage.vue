<script setup lang="ts">
import { ArrowLeftIcon, ExternalLinkIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { api, NotFoundError, UnauthorizedError, type ScanDetail, type ScanIssue } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import StatusBadge from '@/components/scans/StatusBadge.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { usePolling } from '@/composables/usePolling'

const { t, d } = useI18n()
const route = useRoute()

const scan = ref<ScanDetail | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)

const id = computed(() => String(route.params.id))
const active = computed(() => scan.value?.summary.status === 'pending' || scan.value?.summary.status === 'running')

const impactOrder: ScanIssue['impact'][] = ['critical', 'serious', 'moderate', 'minor']

const groupedIssues = computed(() => {
  const groups = new Map<string, { rule: ScanIssue; elements: ScanIssue[] }>()

  for (const issue of scan.value?.issues ?? []) {
    const group = groups.get(issue.ruleId) ?? { rule: issue, elements: [] }
    group.elements.push(issue)
    groups.set(issue.ruleId, group)
  }

  return [...groups.values()].sort((a, b) => impactOrder.indexOf(a.rule.impact) - impactOrder.indexOf(b.rule.impact))
})

async function load() {
  try {
    scan.value = await api.getScan(id.value)
    error.value = null
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
      scan.value = null
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

const { refreshNow } = usePolling(async () => {
  await load()
  return active.value ? 2000 : 60000
})

watch(id, () => {
  scan.value = null
  void refreshNow()
})
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="scan ? { name: 'project', params: { id: scan.summary.projectId } } : { name: 'scans' }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ scan ? t('projects.backTo', { name: scan.summary.projectName }) : t('results.back') }}
    </RouterLink>

    <div class="grid grid-cols-1 gap-2">
      <PageHeading>{{ t('results.title') }}</PageHeading>
      <template v-if="scan">
        <p class="font-medium wrap-anywhere">{{ scan.summary.pageTitle || scan.summary.url }}</p>
        <p v-if="scan.summary.pageTitle" class="text-muted-foreground text-sm break-all">{{ scan.summary.url }}</p>
        <div class="text-muted-foreground flex flex-wrap items-center gap-2 text-sm" role="status">
          <StatusBadge :status="scan.summary.status" />
          <span>{{ d(new Date(scan.summary.createdAt), { dateStyle: 'medium', timeStyle: 'short' }) }}</span>
        </div>
      </template>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('results.notFound') : t('results.loadFailed') }}</AlertDescription>
    </Alert>

    <div v-if="!scan && !error" class="text-muted-foreground">{{ t('common.loading') }}</div>

    <section v-if="scan" class="grid grid-cols-1 gap-4">
      <p v-if="active" class="text-muted-foreground">{{ t('results.inProgress') }}</p>

      <Alert v-else-if="scan.summary.status === 'failed'" variant="destructive">
        <AlertTitle>{{ t('results.failed') }}</AlertTitle>
        <AlertDescription>{{ scan.summary.error }}</AlertDescription>
      </Alert>

      <template v-else>
        <h2 id="issues-heading" class="text-lg font-semibold">{{ t('results.issueCount', scan.issues.length) }}</h2>
        <Alert>
          <AlertDescription>{{ t('results.notice') }}</AlertDescription>
        </Alert>
        <p v-if="scan.issues.length === 0">{{ t('results.noIssues') }}</p>

        <ul class="grid gap-4">
          <li
            v-for="group in groupedIssues"
            :key="group.rule.ruleId"
            class="bg-card text-card-foreground grid gap-2 rounded-xl border p-4"
          >
            <h3 class="flex flex-wrap items-center gap-2 font-semibold">
              <Badge :variant="group.rule.impact === 'critical' || group.rule.impact === 'serious' ? 'destructive' : 'secondary'">
                {{ t(`results.impact.${group.rule.impact}`) }}
              </Badge>
              <span class="min-w-0 break-words">{{ group.rule.help }}</span>
            </h3>
            <p v-if="group.rule.description" class="text-sm">{{ group.rule.description }}</p>
            <p class="flex flex-wrap items-center gap-3 text-sm">
              <code class="bg-muted rounded px-1.5 py-0.5 text-xs">{{ group.rule.ruleId }}</code>
              <a
                v-if="group.rule.helpUrl"
                :href="group.rule.helpUrl"
                target="_blank"
                rel="noopener noreferrer"
                class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4"
              >
                {{ t('results.learnMore') }}
                <span class="sr-only">: {{ group.rule.help }} {{ t('results.newTab') }}</span>
                <ExternalLinkIcon class="size-3.5" aria-hidden="true" />
              </a>
            </p>
            <details class="text-sm">
              <summary class="min-h-6 cursor-pointer py-1 font-medium">
                {{ t('results.element') }} ({{ group.elements.length }})
              </summary>
              <ul class="mt-2 grid gap-2">
                <li v-for="(element, index) in group.elements" :key="index" class="grid gap-1">
                  <code class="text-xs break-all">{{ element.selector }}</code>
                  <pre
                    v-if="element.html"
                    class="bg-muted overflow-x-auto rounded-md p-2 text-xs whitespace-pre-wrap break-all"
                  ><code>{{ element.html }}</code></pre>
                </li>
              </ul>
            </details>
          </li>
        </ul>
      </template>
    </section>
  </div>
</template>
