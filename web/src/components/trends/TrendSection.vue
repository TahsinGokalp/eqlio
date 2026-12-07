<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { api, UnauthorizedError, type ProjectTrend, type TrendPoint } from '@/api'
import ScoreNote from '@/components/score/ScoreNote.vue'
import TrendChart, { type ChartSeries } from '@/components/trends/TrendChart.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { rangeStart, trendRanges, type TrendRange } from '@/lib/charts'

/** The project's score, counted issues by severity and changes per scan over time, as charts with tables. */
const props = defineProps<{
  projectId: string
  /** Changes when a scan finishes, so the charts load again. */
  refreshKey?: string | null
}>()

const { t, d } = useLocaleFormats()

const range = ref<TrendRange>('all')
const trend = ref<ProjectTrend | null>(null)
const failed = ref(false)

async function load() {
  try {
    trend.value = await api.getProjectTrend(props.projectId, rangeStart(range.value))
    failed.value = false
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      failed.value = true
    }
  }
}

watch([() => props.projectId, () => props.refreshKey, range], load, { immediate: true })

const points = computed<TrendPoint[]>(() => trend.value?.points ?? [])
const labels = computed(() => points.value.map((p) => d(new Date(p.createdAt), { dateStyle: 'medium', timeStyle: 'short' })))
const axisLabels = computed(() => points.value.map((p) => d(new Date(p.createdAt), { day: 'numeric', month: 'short' })))

/** Where the score formula's version changes from one scan to the next. */
const versionMarks = computed(() =>
  points.value.flatMap((p, index) =>
    index > 0 && p.score.version !== points.value[index - 1]!.score.version
      ? [{ index, label: t('trends.version', { version: p.score.version }) }]
      : [],
  ),
)
const versions = computed(() => [...new Set(points.value.map((p) => p.score.version))])

const scoreSeries = computed<ChartSeries[]>(() => [
  { key: 'score', name: t('trends.score.series'), values: points.value.map((p) => p.score.value), color: 'var(--primary)', marker: 'circle' },
])

const severityStyles = [
  { key: 'critical', marker: 'diamond', dash: undefined },
  { key: 'serious', marker: 'triangle', dash: '6 3' },
  { key: 'moderate', marker: 'square', dash: '2 3' },
  { key: 'minor', marker: 'circle', dash: '8 3 2 3' },
] as const

const severitySeries = computed<ChartSeries[]>(() =>
  severityStyles.map((style) => ({
    key: style.key,
    name: t(`results.impact.${style.key}`),
    values: points.value.map((p) => (p.score.value === null ? null : p.score.issues[style.key])),
    color: `var(--severity-${style.key})`,
    marker: style.marker,
    dash: style.dash,
  })),
)

const changeSeries = computed<ChartSeries[]>(() => [
  { key: 'new', name: t('trends.changes.new'), values: points.value.map((p) => p.changes?.new ?? null), color: 'var(--change-new)', pattern: 'solid' },
  { key: 'reopened', name: t('trends.changes.reopened'), values: points.value.map((p) => p.changes?.reopened ?? null), color: 'var(--change-reopened)', pattern: 'hatch' },
  { key: 'fixed', name: t('trends.changes.fixed'), values: points.value.map((p) => p.changes?.fixed ?? null), color: 'var(--change-fixed)', pattern: 'dots' },
])

const scanColumns = computed(() => [
  {
    name: t('trends.table.scan'),
    values: points.value.map((p) =>
      [
        t(p.mode === 'page' ? 'trends.table.page' : 'trends.table.site'),
        t('trends.table.pages', p.checkedPages),
        ...(p.status === 'completed' ? [] : [t(`scans.status.${p.status}`)]),
        ...(p.trigger === 'scheduled' ? [t('scans.trigger.scheduled')] : []),
      ].join(', '),
    ),
  },
])

const scoreColumns = computed(() => [
  { name: t('trends.table.version'), values: points.value.map((p) => String(p.score.version)) },
  ...scanColumns.value,
])
</script>

<template>
  <section aria-labelledby="trends-heading" class="grid min-w-0 gap-4" data-testid="trends">
    <div class="flex flex-wrap items-end justify-between gap-3">
      <h2 id="trends-heading" class="text-lg font-semibold">{{ t('trends.heading') }}</h2>
      <div class="grid gap-1.5">
        <label for="trend-range" class="text-sm font-medium">{{ t('trends.range.label') }}</label>
        <select
          id="trend-range"
          v-model="range"
          class="border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 sm:w-56"
          data-testid="trend-range"
        >
          <option v-for="option in trendRanges" :key="option" :value="option">{{ t(`trends.range.${option}`) }}</option>
        </select>
      </div>
    </div>

    <Alert v-if="failed" variant="destructive">
      <AlertDescription>{{ t('trends.loadFailed') }}</AlertDescription>
    </Alert>
    <p v-else-if="!trend" class="text-muted-foreground text-sm">{{ t('common.loading') }}</p>
    <p v-else-if="points.length === 0" class="text-sm" data-testid="trends-empty">
      {{ range === 'all' ? t('trends.empty.none') : t('trends.empty.noneInRange') }}
    </p>
    <p v-else-if="points.length === 1" class="text-sm" data-testid="trends-one">
      {{ range === 'all' ? t('trends.empty.one') : t('trends.empty.oneInRange') }}
    </p>
    <template v-else>
      <p class="text-muted-foreground max-w-3xl text-sm">
        {{ t('trends.intro', { count: points.length }) }}
        <template v-if="trend.total > points.length">{{ t('trends.truncated', { shown: points.length, total: trend.total }) }}</template>
      </p>

      <div class="grid min-w-0 gap-3 rounded-xl border p-4" data-testid="trend-score">
        <TrendChart
          kind="line"
          :title="t('trends.score.title')"
          :labels="labels"
          :axis-labels="axisLabels"
          :series="scoreSeries"
          :max="100"
          :marks="versionMarks"
          :label-heading="t('trends.table.date')"
          :extra-columns="scoreColumns"
        />
        <ScoreNote />
        <p v-if="versions.length > 1" class="text-sm font-medium" data-testid="trend-versions">
          {{ t('trends.versionsDiffer', { versions: versions.join(', ') }) }}
        </p>
      </div>

      <div class="grid min-w-0 gap-3 rounded-xl border p-4" data-testid="trend-severity">
        <TrendChart
          kind="line"
          :title="t('trends.severity.title')"
          :labels="labels"
          :axis-labels="axisLabels"
          :series="severitySeries"
          :label-heading="t('trends.table.date')"
          :extra-columns="scanColumns"
        />
        <p class="text-muted-foreground max-w-3xl text-sm">{{ t('trends.severity.note') }}</p>
      </div>

      <div class="grid min-w-0 gap-3 rounded-xl border p-4" data-testid="trend-changes">
        <TrendChart
          kind="bar"
          :title="t('trends.changes.title')"
          :labels="labels"
          :axis-labels="axisLabels"
          :series="changeSeries"
          :empty-text="t('trends.changes.notCompared')"
          :label-heading="t('trends.table.date')"
          :extra-columns="scanColumns"
        />
        <p class="text-muted-foreground max-w-3xl text-sm">{{ t('trends.changes.note') }}</p>
      </div>
    </template>
  </section>
</template>
