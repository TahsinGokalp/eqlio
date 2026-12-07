<script setup lang="ts">
import { useElementSize } from '@vueuse/core'
import { computed, nextTick, ref, useId, useTemplateRef } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { niceMax, shapePath, ticks, type Marker, type Pattern } from '@/lib/charts'

/**
 * A small line or bar chart drawn as SVG, with the same data in a table that opens below it. Series are told apart by
 * colour and also by marker shape and line style (lines) or fill pattern (bars), and named in a legend. The points are
 * one Tab stop: the arrow keys, Home and End move between them, and each one is read out with all of its values.
 */
export interface ChartSeries {
  key: string
  name: string
  /** One value per point; null where the series has no value (nothing is drawn there). */
  values: (number | null)[]
  /** A CSS colour, normally a theme variable. */
  color: string
  marker?: Marker
  /** An SVG stroke-dasharray for the line. */
  dash?: string
  pattern?: Pattern
}

const props = defineProps<{
  /** Names the chart; also the table's caption. */
  title: string
  kind: 'line' | 'bar'
  /** A full description of each point, such as the date and time of the scan. */
  labels: string[]
  /** Shorter labels for the axis; the full ones are used where left out. */
  axisLabels?: string[]
  series: ChartSeries[]
  /** The top of the value axis; computed from the values when left out. */
  max?: number
  /** Vertical marks before some points, such as a change of the score formula. */
  marks?: { index: number; label: string }[]
  /** How a value is read out and shown in the table; the number itself by default. */
  format?: (value: number, series: ChartSeries) => string
  /** Read out and shown in the table where a series has no value. */
  emptyText?: string
  /** The first column's heading in the table. */
  labelHeading: string
  /** Extra columns in the table, after the series. */
  extraColumns?: { name: string; values: string[] }[]
}>()

const { t, n } = useLocaleFormats()
const id = useId()
const box = useTemplateRef<HTMLElement>('box')
const { width: measured } = useElementSize(box)

/** jsdom has no layout; draw at a fixed width there. */
const width = computed(() => (measured.value > 0 ? measured.value : 640))
const height = 240
const pad = { top: 16, right: 16, bottom: 36, left: 44 }
const plotWidth = computed(() => Math.max(width.value - pad.left - pad.right, 40))
const plotHeight = height - pad.top - pad.bottom

const count = computed(() => props.labels.length)
const top = computed(() => props.max ?? niceMax(Math.max(0, ...props.series.flatMap((s) => s.values.map((v) => v ?? 0)))))
const yTicks = computed(() => ticks(top.value))

/** Each point gets an equal slot; lines join the slot centres. */
const slot = computed(() => plotWidth.value / Math.max(count.value, 1))
const x = (index: number) => pad.left + slot.value * (index + 0.5)
const y = (value: number) => pad.top + plotHeight - (value / top.value) * plotHeight

/** Axis labels that fit, about one per 72 pixels, always with the first and the last. */
const shownTicks = computed(() => {
  const room = Math.max(1, Math.floor(plotWidth.value / 72))
  if (count.value <= room) {
    return [...Array(count.value).keys()]
  }
  const step = Math.ceil((count.value - 1) / Math.max(room - 1, 1))
  const shown = [...Array(count.value).keys()].filter((index) => index % step === 0)
  if (count.value - 1 - shown[shown.length - 1]! < step / 2) {
    shown.pop()
  }
  return [...shown, count.value - 1]
})

function text(value: number | null, series: ChartSeries) {
  if (value === null) {
    return props.emptyText ?? t('trends.noValue')
  }
  return props.format ? props.format(value, series) : n(value)
}

/** A line through the series' values, broken where a value is missing. */
function linePath(series: ChartSeries) {
  let path = ''
  let drawing = false
  series.values.forEach((value, index) => {
    if (value === null) {
      drawing = false
      return
    }
    path += `${drawing ? 'L' : 'M'}${x(index).toFixed(1)},${y(value).toFixed(1)}`
    drawing = true
  })
  return path
}

const barGap = computed(() => Math.min(slot.value * 0.2, 12))
const barWidth = computed(() => Math.max((slot.value - barGap.value) / props.series.length, 1))
const barX = (index: number, seriesIndex: number) => x(index) - (slot.value - barGap.value) / 2 + seriesIndex * barWidth.value

const pointNames = computed(() =>
  props.labels.map((label, index) =>
    [label, ...props.series.map((s) => `${s.name}: ${text(s.values[index] ?? null, s)}`)].join(', '),
  ),
)

const active = ref<number | null>(null)
const focusIndex = ref(0)
const points = ref<SVGGElement[]>([])

async function move(index: number) {
  const next = Math.min(Math.max(index, 0), count.value - 1)
  focusIndex.value = next
  active.value = next
  await nextTick()
  points.value[next]?.focus()
}

function keydown(event: KeyboardEvent, index: number) {
  const steps: Record<string, number> = {
    ArrowRight: index + 1,
    ArrowDown: index + 1,
    ArrowLeft: index - 1,
    ArrowUp: index - 1,
    Home: 0,
    End: count.value - 1,
    PageDown: index + 10,
    PageUp: index - 10,
  }
  const target = steps[event.key]
  if (target === undefined) {
    return
  }
  event.preventDefault()
  void move(target)
}

function patternFill(series: ChartSeries) {
  return series.pattern && series.pattern !== 'solid' ? `url(#${id}-${series.key})` : series.color
}
</script>

<template>
  <figure class="grid min-w-0 gap-3" :aria-labelledby="`${id}-title`">
    <figcaption :id="`${id}-title`" class="font-medium">{{ title }}</figcaption>

    <ul class="flex flex-wrap gap-x-5 gap-y-1 text-sm" :aria-label="t('trends.legend', { chart: title })">
      <li v-for="s in series" :key="s.key" class="inline-flex items-center gap-2">
        <svg v-if="kind === 'line'" width="28" height="14" aria-hidden="true" class="shrink-0">
          <line x1="1" y1="7" x2="27" y2="7" :stroke="s.color" stroke-width="2" :stroke-dasharray="s.dash" />
          <path :d="shapePath(s.marker ?? 'circle', 14, 7, 4.5)" :fill="s.color" />
        </svg>
        <svg v-else width="16" height="16" aria-hidden="true" class="shrink-0">
          <rect x="1" y="1" width="14" height="14" :fill="patternFill(s)" :stroke="s.color" stroke-width="2" />
        </svg>
        {{ s.name }}
      </li>
    </ul>

    <div ref="box" class="relative min-w-0">
      <svg
        :width="width"
        :height="height"
        :viewBox="`0 0 ${width} ${height}`"
        role="group"
        :aria-labelledby="`${id}-title`"
        :aria-describedby="`${id}-keys`"
        class="block max-w-full overflow-visible"
        @pointerleave="active = null"
      >
        <defs>
          <template v-for="s in series" :key="s.key">
            <pattern
              v-if="s.pattern === 'hatch'"
              :id="`${id}-${s.key}`"
              width="6"
              height="6"
              patternUnits="userSpaceOnUse"
              patternTransform="rotate(45)"
            >
              <rect width="6" height="6" fill="var(--card)" />
              <rect width="3" height="6" :fill="s.color" />
            </pattern>
            <pattern v-else-if="s.pattern === 'dots'" :id="`${id}-${s.key}`" width="5" height="5" patternUnits="userSpaceOnUse">
              <rect width="5" height="5" fill="var(--card)" />
              <circle cx="2.5" cy="2.5" r="1.5" :fill="s.color" />
            </pattern>
          </template>
        </defs>

        <g aria-hidden="true">
          <g v-for="tick in yTicks" :key="tick">
            <line :x1="pad.left" :x2="pad.left + plotWidth" :y1="y(tick)" :y2="y(tick)" stroke="var(--border)" />
            <text :x="pad.left - 8" :y="y(tick)" text-anchor="end" dominant-baseline="middle" class="fill-muted-foreground text-xs">
              {{ n(tick) }}
            </text>
          </g>
          <line :x1="pad.left" :x2="pad.left + plotWidth" :y1="y(0)" :y2="y(0)" stroke="var(--muted-foreground)" />
          <text
            v-for="index in shownTicks"
            :key="index"
            :x="x(index)"
            :y="height - pad.bottom + 18"
            :text-anchor="count === 1 ? 'middle' : index === 0 ? 'start' : index === count - 1 ? 'end' : 'middle'"
            :dx="count === 1 ? 0 : index === 0 ? -slot / 2 + 2 : index === count - 1 ? slot / 2 - 2 : 0"
            class="fill-muted-foreground text-xs"
          >
            {{ (axisLabels ?? labels)[index] }}
          </text>

          <g v-for="mark in marks ?? []" :key="mark.index" data-testid="chart-mark">
            <line
              :x1="x(mark.index) - slot / 2"
              :x2="x(mark.index) - slot / 2"
              :y1="pad.top - 4"
              :y2="y(0)"
              stroke="var(--foreground)"
              stroke-dasharray="2 3"
            />
            <text :x="x(mark.index) - slot / 2 + 4" :y="pad.top + 6" class="fill-foreground text-xs">{{ mark.label }}</text>
          </g>

          <rect
            v-if="active !== null"
            :x="x(active) - slot / 2"
            :y="pad.top"
            :width="slot"
            :height="plotHeight"
            fill="var(--muted)"
            opacity="0.6"
          />

          <template v-if="kind === 'line'">
            <g v-for="s in series" :key="s.key">
              <path :d="linePath(s)" fill="none" :stroke="s.color" stroke-width="2" :stroke-dasharray="s.dash" stroke-linejoin="round" />
              <template v-for="(value, index) in s.values" :key="index">
                <path
                  v-if="value !== null"
                  :d="shapePath(s.marker ?? 'circle', x(index), y(value), active === index ? 6 : 4)"
                  :fill="s.color"
                  stroke="var(--card)"
                  stroke-width="1"
                />
              </template>
            </g>
          </template>
          <template v-else>
            <g v-for="(s, seriesIndex) in series" :key="s.key">
              <template v-for="(value, index) in s.values" :key="index">
                <rect
                  v-if="value !== null && value > 0"
                  :x="barX(index, seriesIndex) + 0.5"
                  :y="y(value)"
                  :width="Math.max(barWidth - 1, 1)"
                  :height="y(0) - y(value)"
                  :fill="patternFill(s)"
                  :stroke="s.color"
                  stroke-width="1.5"
                />
              </template>
            </g>
          </template>
        </g>

        <g>
          <g
            v-for="(name, index) in pointNames"
            :key="index"
            :ref="(el) => (points[index] = el as SVGGElement)"
            role="img"
            :aria-label="name"
            :tabindex="index === focusIndex ? 0 : -1"
            class="chart-point"
            data-testid="chart-point"
            @focus="((focusIndex = index), (active = index))"
            @blur="active = null"
            @pointerenter="active = index"
            @keydown="keydown($event, index)"
          >
            <rect :x="x(index) - slot / 2" :y="pad.top" :width="slot" :height="plotHeight" fill="transparent" />
            <rect
              class="chart-focus"
              :x="x(index) - slot / 2 + 1"
              :y="pad.top + 1"
              :width="Math.max(slot - 2, 2)"
              :height="plotHeight - 2"
              fill="none"
              stroke="var(--ring)"
              stroke-width="2"
            />
          </g>
        </g>
      </svg>
      <p :id="`${id}-keys`" class="sr-only">{{ t('trends.keys') }}</p>
    </div>

    <p class="min-h-5 text-sm" aria-hidden="true" data-testid="chart-readout">
      <template v-if="active !== null">{{ pointNames[active] }}</template>
    </p>

    <details class="min-w-0" data-testid="chart-table">
      <summary class="text-primary inline-flex min-h-6 cursor-pointer items-center text-sm underline underline-offset-4">
        {{ t('trends.showTable', { chart: title }) }}
      </summary>
      <div class="mt-2 rounded-xl border">
        <Table data-two-dimensional :label="title">
          <caption class="sr-only">{{ title }}</caption>
          <TableHeader>
            <TableRow>
              <TableHead scope="col">{{ labelHeading }}</TableHead>
              <TableHead v-for="s in series" :key="s.key" scope="col" class="text-right">{{ s.name }}</TableHead>
              <TableHead v-for="column in extraColumns ?? []" :key="column.name" scope="col">{{ column.name }}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            <TableRow v-for="(label, index) in labels" :key="index">
              <TableHead scope="row" class="font-normal">{{ label }}</TableHead>
              <TableCell v-for="s in series" :key="s.key" class="text-right tabular-nums">{{ text(s.values[index] ?? null, s) }}</TableCell>
              <TableCell v-for="column in extraColumns ?? []" :key="column.name">{{ column.values[index] }}</TableCell>
            </TableRow>
          </TableBody>
        </Table>
      </div>
    </details>
  </figure>
</template>

<style scoped>
.chart-focus {
  visibility: hidden;
}

.chart-point:focus-visible .chart-focus {
  visibility: visible;
}

.chart-point:focus-visible {
  outline: 2px solid var(--ring);
  outline-offset: 0;
}

@media (forced-colors: active) {
  .chart-point:focus-visible .chart-focus {
    stroke: CanvasText;
  }
}
</style>
