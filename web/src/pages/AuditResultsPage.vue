<script setup lang="ts">
import { ArrowLeftIcon, DownloadIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { useRoute } from 'vue-router'
import {
  api,
  criterionStatuses,
  rgaaStatuses,
  NotFoundError,
  UnauthorizedError,
  type AuditTable,
  type AuditTableRow,
  type CriterionStatus,
} from '@/api'
import AuditItemTitle from '@/components/audits/AuditItemTitle.vue'
import AuditOutcomeBadge from '@/components/audits/AuditOutcomeBadge.vue'
import AuditReports from '@/components/audits/AuditReports.vue'
import CriterionStatusBadge from '@/components/audits/CriterionStatusBadge.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Table } from '@/components/ui/table'
import { selectClass } from '@/lib/audits'
import { isManualClause } from '@/lib/en301549'
import { isRgaaKey } from '@/lib/rgaa'
import { useDocumentTitle } from '@/lib/documentTitle'

/**
 * An audit's results by success criterion: what the scan found and the result a person gave side by side, the status
 * that follows from the person's result only, the evidence, a summary, downloads and audit reports.
 */
const { t, tm, rt, d, n, locale } = useLocaleFormats()
const route = useRoute()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const table = ref<AuditTable | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
useDocumentTitle(() => (table.value ? t('auditResults.documentTitle', { name: table.value.auditName }) : undefined))

const filter = ref<'all' | CriterionStatus>('all')
const shown = computed(() =>
  (table.value?.criteria ?? []).filter((row) => filter.value === 'all' || row.status === filter.value),
)
const ruleItems = computed(() => (tm('auditResults.rules.items') as unknown[]).map((item) => rt(item as never)))

let request = 0

async function load() {
  const current = ++request
  try {
    const loaded = await api.getAuditTable(projectId.value, auditId.value, locale.value)
    if (current === request) {
      table.value = loaded
      error.value = null
    }
  } catch (failure) {
    if (current !== request) {
      return
    }
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
      table.value = null
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch([projectId, auditId, locale], load, { immediate: true })

function automated(row: AuditTableRow): string {
  return row.automated === 'violations'
    ? t('auditResults.automated.violations', row.violations)
    : t(`auditResults.automated.${row.automated}`)
}

/** A rate of the RGAA, given from 0 to 100, as a percentage with up to two decimals. */
function percent(value: number): string {
  return n(value / 100, { style: 'percent', maximumFractionDigits: 2 })
}

function dateTime(value: string) {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('auditResults.backToAudit') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>
        {{ t('auditResults.title') }}<template v-if="table">: {{ table.auditName }}</template>
      </PageHeading>
      <p v-if="table" class="text-muted-foreground text-sm">
        <template v-if="table.standard === 'en301549'">
          {{ t('en301549.standardName', { version: table.standardVersion ?? '' }) }} · WCAG {{ table.wcagVersion }} {{ table.wcagLevel }}
        </template>
        <template v-else-if="table.standard === 'bitv'">
          {{ t('bitv.standardName', { version: table.standardVersion ?? '' }) }} · WCAG {{ table.wcagVersion }} {{ table.wcagLevel }}
        </template>
        <template v-else-if="table.standard === 'rgaa'">
          {{ t('rgaa.standardName', { version: table.standardVersion ?? '' }) }} · WCAG {{ table.wcagVersion }} {{ table.wcagLevel }}
        </template>
        <template v-else>WCAG {{ table.wcagVersion }} {{ table.wcagLevel }}</template>
        <template v-if="table.scanCreatedAt"> · {{ t('checklist.scan', { date: dateTime(table.scanCreatedAt) }) }}</template>
        <template v-else> · {{ t('checklist.noScan') }}</template>
      </p>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('audits.notFound') : t('auditResults.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!table && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="table">
      <p class="max-w-3xl border-l-4 pl-3 text-sm font-medium" data-testid="audit-results-notice">{{ t('auditResults.notice') }}</p>

      <section aria-labelledby="audit-results-summary-heading" class="grid max-w-3xl gap-3" data-testid="audit-results-summary">
        <h2 id="audit-results-summary-heading" class="text-lg font-semibold">{{ t('auditResults.summary.heading') }}</h2>
        <dl class="grid grid-cols-[max-content_auto] gap-x-6 gap-y-1 text-sm">
          <template v-for="status in criterionStatuses" :key="status">
            <dt>{{ t(`auditResults.status.${status}`) }}</dt>
            <dd :data-testid="`audit-results-count-${status}`">{{ table.summary[status] }}</dd>
          </template>
          <dt class="font-semibold">{{ t('auditResults.summary.total') }}</dt>
          <dd class="font-semibold">{{ table.summary.total }}</dd>
        </dl>
        <p v-if="!table.rgaa" class="text-sm" data-testid="audit-results-met">
          {{
            table.summary.metPercent !== null
              ? t('auditResults.summary.met', { percent: table.summary.metPercent })
              : t('auditResults.summary.metNotShown', table.summary.notEvaluated)
          }}
        </p>
      </section>

      <section
        v-if="table.rgaa"
        aria-labelledby="audit-results-rgaa-heading"
        class="grid max-w-3xl gap-3"
        data-testid="audit-results-rgaa"
      >
        <h2 id="audit-results-rgaa-heading" class="text-lg font-semibold">{{ t('rgaa.results.heading') }}</h2>
        <p class="text-sm">{{ t('rgaa.results.intro') }}</p>
        <ul v-if="table.rgaa.complete" class="grid gap-1 text-sm font-medium" data-testid="audit-results-rgaa-rates">
          <li data-testid="audit-results-rgaa-percentage">
            {{ table.rgaa.percentage !== null ? t('rgaa.results.percentage', { value: percent(table.rgaa.percentage) }) : t('rgaa.results.noneApplicable') }}
          </li>
          <li v-if="table.rgaa.percentage !== null" data-testid="audit-results-rgaa-average">
            {{ t('rgaa.results.average', { value: table.rgaa.average !== null ? percent(table.rgaa.average) : '–' }) }}
          </li>
        </ul>
        <p v-else class="text-sm font-medium" data-testid="audit-results-rgaa-open">
          {{ t('rgaa.results.notAvailable', { count: table.rgaa.openCells }, table.rgaa.openCells) }}
        </p>
        <h3 class="font-semibold">{{ t('rgaa.results.countsLabel') }}</h3>
        <dl class="grid grid-cols-[max-content_auto] gap-x-6 gap-y-1 text-sm">
          <template v-for="status in rgaaStatuses" :key="status">
            <dt>{{ t(`rgaa.status.${status}`) }}</dt>
            <dd :data-testid="`audit-results-rgaa-count-${status}`">{{ table.rgaa[status] }}</dd>
          </template>
        </dl>
        <template v-if="table.rgaa.pages.length > 0 && table.pages.length > 0">
          <h3 class="font-semibold">{{ t('rgaa.results.pagesHeading') }}</h3>
          <ul class="grid gap-1 text-sm" data-testid="audit-results-rgaa-pages">
            <li v-for="page in table.rgaa.pages" :key="page.url">
              <span class="break-all">{{ page.url }}</span>:
              {{
                t('rgaa.results.pageRate', {
                  rate: page.rate !== null ? percent(page.rate * 100) : t('rgaa.results.noPageRate'),
                  conforming: page.conforming,
                  nonConforming: page.nonConforming,
                  notApplicable: page.notApplicable,
                  notTested: page.notTested,
                })
              }}
            </li>
          </ul>
        </template>
      </section>

      <section aria-labelledby="audit-results-rules-heading" class="grid max-w-3xl gap-2">
        <h2 id="audit-results-rules-heading" class="text-lg font-semibold">{{ t('auditResults.rules.heading') }}</h2>
        <p class="text-sm">{{ t('auditResults.rules.intro') }}</p>
        <ol class="grid list-decimal gap-1 pl-5 text-sm">
          <li v-for="(item, index) in ruleItems" :key="index">{{ item }}</li>
        </ol>
      </section>

      <section aria-labelledby="audit-results-table-heading" class="grid min-w-0 grid-cols-1 gap-3">
        <h2 id="audit-results-table-heading" class="text-lg font-semibold">{{ t('auditResults.table.heading') }}</h2>
        <div class="grid max-w-xs gap-1">
          <label for="audit-results-filter" class="text-sm font-medium">{{ t('auditResults.table.filter') }}</label>
          <select id="audit-results-filter" v-model="filter" :class="selectClass" data-testid="audit-results-filter">
            <option value="all">{{ t('auditResults.table.all') }}</option>
            <option v-for="status in criterionStatuses" :key="status" :value="status">{{ t(`auditResults.status.${status}`) }}</option>
          </select>
        </div>
        <p role="status" class="text-muted-foreground text-sm" data-testid="audit-results-shown">
          {{ t('auditResults.table.shown', { shown: shown.length, total: table.criteria.length }) }}
        </p>
        <!-- The automated and manual results are read side by side, so the table keeps its columns and scrolls on narrow screens. -->
        <div class="min-w-0 rounded-xl border">
          <Table :label="t('auditResults.table.region')" class="min-w-[48rem] border-collapse" data-two-dimensional data-testid="audit-results-table">
            <caption class="sr-only">{{ t('auditResults.table.caption') }}</caption>
            <thead class="bg-muted">
              <tr>
                <th scope="col" class="p-2 text-left font-semibold">
                  {{
                    table.standard === 'rgaa'
                      ? t('rgaa.criterionColumn')
                      : table.standard === 'bitv'
                      ? t('bitv.step')
                      : table.standard === 'en301549'
                        ? t('en301549.clause')
                        : t('auditResults.table.criterion')
                  }}
                </th>
                <th scope="col" class="p-2 text-left font-semibold">{{ t('auditResults.table.automated') }}</th>
                <th scope="col" class="p-2 text-left font-semibold">{{ t('auditResults.table.manual') }}</th>
                <th scope="col" class="p-2 text-left font-semibold">{{ t('auditResults.table.status') }}</th>
                <th scope="col" class="p-2 text-left font-semibold">{{ t('auditResults.table.evidence') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in shown" :key="row.number" class="border-t align-top" data-testid="audit-results-row">
                <th scope="row" class="p-2 text-left font-normal wrap-anywhere">
                  <RouterLink
                    :to="{ name: 'audit-criterion', params: { id: projectId, auditId, criterion: row.number } }"
                    class="text-primary font-medium underline underline-offset-4"
                  >
                    <AuditItemTitle :item="row" />
                  </RouterLink>
                  <span class="text-muted-foreground block text-xs">
                    {{
                      isRgaaKey(row.number)
                        ? t('rgaa.wcag', { criteria: (row.wcag ?? []).join(', ') })
                        : isManualClause(row)
                          ? t('en301549.manualClause')
                          : t('auditResults.table.level', { level: row.level })
                    }}
                  </span>
                </th>
                <td class="p-2" data-testid="audit-results-automated">
                  {{ automated(row) }}
                  <span v-if="row.needsReview > 0" class="text-muted-foreground block text-xs">
                    {{ t('auditResults.automated.needsReview', row.needsReview) }}
                  </span>
                </td>
                <td class="p-2" data-testid="audit-results-manual">
                  <AuditOutcomeBadge :outcome="row.manual" />
                  <span v-if="table.pages.length > 0" class="text-muted-foreground block text-xs">
                    {{ t('auditResults.table.pages', { checked: row.pagesChecked, total: table.pages.length, failed: row.pagesFailed }) }}
                  </span>
                  <span v-if="row.note" class="block text-xs wrap-anywhere">{{ row.note }}</span>
                </td>
                <td class="p-2"><CriterionStatusBadge :status="row.status" /></td>
                <td class="p-2">
                  <span v-if="row.evidence.length === 0" class="text-muted-foreground">{{ t('auditResults.table.noEvidence') }}</span>
                  <ul v-else class="grid gap-1">
                    <li v-for="item in row.evidence" :key="item.id" class="wrap-anywhere">
                      <a
                        v-if="item.kind === 'screenshot' && item.filePath"
                        :href="item.filePath"
                        target="_blank"
                        rel="noopener"
                        class="text-primary underline underline-offset-4"
                      >
                        {{ t('auditResults.table.screenshot', { name: item.value }) }}
                      </a>
                      <template v-else-if="item.kind === 'url'">
                        {{ t('auditResults.table.address') }}:
                        <a :href="item.value" target="_blank" rel="noopener noreferrer" class="text-primary underline underline-offset-4">
                          {{ item.value }}
                        </a>
                      </template>
                      <template v-else>
                        {{ t('auditResults.table.selector') }}: <code>{{ item.value }}</code>
                      </template>
                      <span v-if="item.pageUrl" class="text-muted-foreground"> ({{ t('auditResults.table.onPage', { page: item.pageUrl }) }})</span>
                      <span v-if="item.note" class="block text-xs">{{ item.note }}</span>
                    </li>
                  </ul>
                </td>
              </tr>
            </tbody>
          </Table>
        </div>
      </section>

      <section aria-labelledby="audit-results-export-heading" class="grid max-w-3xl gap-2" data-testid="audit-results-export">
        <h2 id="audit-results-export-heading" class="text-lg font-semibold">{{ t('auditResults.export.heading') }}</h2>
        <p class="text-sm">{{ t('auditResults.export.intro') }}</p>
        <p class="flex flex-wrap gap-x-4 gap-y-1 text-sm">
          <a
            v-for="format in ['csv', 'json'] as const"
            :key="format"
            :href="api.auditTableExportUrl(projectId, auditId, format, locale)"
            download
            class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4"
            :data-testid="`audit-results-${format}`"
          >
            <DownloadIcon class="size-4" aria-hidden="true" />
            {{ t(`auditResults.export.${format}`) }}
          </a>
        </p>
      </section>

      <AuditReports :project-id="projectId" :audit-id="auditId" :french-only="table.standard === 'rgaa'" />
    </template>
  </div>
</template>
