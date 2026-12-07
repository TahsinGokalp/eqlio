<script setup lang="ts">
import { CopyIcon, DownloadIcon, ImportIcon } from '@lucide/vue'
import { computed, onMounted, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { useRoute, useRouter } from 'vue-router'
import { api, ApiError, type ProjectSummary } from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import {
  confusablePairs,
  contrastUses,
  dataUrl,
  decodePalette,
  displayRatio,
  encodePalette,
  exportCss,
  exportJson,
  maxColors,
  pairResult,
  paletteText,
  parsePalette,
  simulate,
  simulations,
  type PaletteColor,
  type View,
} from '@/lib/colorTool'
import { useDocumentTitle } from '@/lib/documentTitle'
import { rgbToOklch } from '@/lib/palette'
import { parseHex } from '@/lib/contrast'

const { t, n, d } = useLocaleFormats()
const route = useRoute()
const router = useRouter()

useDocumentTitle(() => t('colors.title'))

const examplePalette = '--text: #1f2937;\n--background: #ffffff;\n--brand: #2563eb;\n--muted: #9ca3af;\n--error: #dc2626;\n--success: #16a34a;'

function queryValues(value: unknown): (string | null)[] {
  if (Array.isArray(value)) return value.map((item) => (typeof item === 'string' ? item : null))
  return typeof value === 'string' ? [value] : []
}

const fromAddress = decodePalette(queryValues(route.query.c))
/** A project whose latest scan's contrast colours to take in, as linked from the project page. */
const projectFromAddress = typeof route.query.project === 'string' ? route.query.project : ''
const text = ref(fromAddress.length > 0 ? paletteText(fromAddress) : examplePalette)
const parsed = computed(() => parsePalette(text.value))
const colors = computed(() => parsed.value.colors)

function label(color: PaletteColor): string {
  return color.name ? t('colors.named', { name: color.name, hex: color.hex }) : color.hex
}

/* ---- The address holds the palette, so it can be shared ---- */

watch(
  colors,
  (list) => {
    const { project: _taken, ...rest } = route.query
    void router.replace({ query: { ...rest, c: encodePalette(list) } })
  },
  { immediate: true },
)

const copyMessage = ref('')

async function copyLink(): Promise<void> {
  try {
    await navigator.clipboard.writeText(new URL(router.resolve(route.fullPath).href, window.location.href).href)
    copyMessage.value = t('colors.share.copied')
  } catch {
    copyMessage.value = t('colors.share.copyFailed')
  }
}

const jsonHref = computed(() => dataUrl(exportJson(colors.value), 'application/json'))
const cssHref = computed(() => dataUrl(exportCss(colors.value), 'text/css'))

/* ---- Contrast matrix ---- */

const matrix = computed(() =>
  colors.value.map((foreground) => ({
    foreground,
    cells: colors.value.map((background) => (background === foreground ? null : pairResult(foreground, background))),
  })),
)

const passingCount = computed(() => matrix.value.flatMap((row) => row.cells).filter((cell) => cell?.passes.normalText).length)
const pairCount = computed(() => colors.value.length * (colors.value.length - 1))

function useSuggestion(color: PaletteColor, hex: string): void {
  const list = colors.value.map((item) => (item === color ? { ...item, hex } : item))
  text.value = paletteText(list)
}

/* ---- Colour vision ---- */

const views: View[] = ['normal', ...simulations]

const luminanceOf = (hex: string) => rgbToOklch(parseHex(hex)!).l

/** The example interface: the lightest colour as the page, the darkest as text, the others as accents. */
const sample = computed(() => {
  const sorted = [...colors.value].sort((x, y) => luminanceOf(y.hex) - luminanceOf(x.hex))
  return {
    background: sorted[0]?.hex ?? '#ffffff',
    text: sorted[sorted.length - 1]?.hex ?? '#000000',
    accents: sorted.slice(1, -1).slice(0, 3).map((color) => color.hex),
  }
})

const visionViews = computed(() =>
  views.map((view) => ({
    view,
    swatches: colors.value.map((color) => ({ color, shown: simulate(color.hex, view) })),
    sample: {
      background: simulate(sample.value.background, view),
      text: simulate(sample.value.text, view),
      accents: sample.value.accents.map((hex) => simulate(hex, view)),
    },
    confusable: confusablePairs(colors.value, view),
  })),
)

/* ---- Colours from a project's latest scan ---- */

const projects = ref<ProjectSummary[] | null>(null)
const projectId = ref('')
const importing = ref(false)
const importMessage = ref('')
const importFailed = ref(false)

async function showProjects(): Promise<void> {
  try {
    projects.value = await api.listProjects()
    projectId.value = projects.value[0]?.id ?? ''
  } catch {
    importFailed.value = true
    importMessage.value = t('colors.import.projectsFailed')
  }
}

async function importFrom(id: string): Promise<void> {
  importing.value = true
  importFailed.value = false
  try {
    const list = await api.getContrastColors(id)
    if (!list.scanId) {
      importMessage.value = t('colors.import.noScan')
      return
    }
    const found = list.pairs.flatMap((pair) => [pair.foreground, pair.background])
    const known = new Set(colors.value.map((color) => color.hex))
    const added = [...new Set(found)].filter((hex) => !known.has(hex))
    const date = d(new Date(list.scanCreatedAt!), { dateStyle: 'medium' })
    if (list.pairs.length === 0) {
      importMessage.value = t('colors.import.none', { date })
      return
    }
    const room = Math.max(0, maxColors - colors.value.length)
    const taken = added.slice(0, room)
    text.value = paletteText([...colors.value, ...taken.map((hex) => ({ name: null, hex }))])
    importMessage.value =
      t('colors.import.done', { count: n(taken.length), pairs: n(list.pairs.length), date }, taken.length) +
      (taken.length < added.length ? ' ' + t('colors.import.full', { max: n(maxColors) }) : '')
  } catch (caught) {
    importFailed.value = true
    importMessage.value = caught instanceof ApiError && caught.status === 404 ? t('colors.import.notFound') : t('colors.import.failed')
  } finally {
    importing.value = false
  }
}

onMounted(() => {
  if (projectFromAddress) {
    void importFrom(projectFromAddress)
  }
})

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 max-w-full rounded-lg border px-2 text-sm focus-visible:ring-3 focus-visible:outline-hidden'
</script>

<template>
  <div class="grid grid-cols-1 gap-8">
    <div class="grid gap-3">
      <PageHeading>{{ t('colors.title') }}</PageHeading>
      <p class="text-muted-foreground max-w-3xl">{{ t('colors.intro') }}</p>
    </div>

    <section aria-labelledby="colors-input-heading" class="grid max-w-3xl min-w-0 grid-cols-1 gap-3">
      <h2 id="colors-input-heading" class="text-lg font-semibold">{{ t('colors.input.heading') }}</h2>
      <div class="grid gap-1">
        <label for="colors-input" class="text-sm font-medium">{{ t('colors.input.label') }}</label>
        <p id="colors-input-hint" class="text-muted-foreground text-sm">{{ t('colors.input.hint', { max: n(maxColors) }) }}</p>
        <textarea
          id="colors-input"
          v-model="text"
          rows="8"
          spellcheck="false"
          aria-describedby="colors-input-hint colors-input-status"
          class="border-input bg-background focus-visible:ring-ring w-full rounded-lg border p-2 font-mono text-sm focus-visible:ring-3 focus-visible:outline-hidden"
          data-testid="colors-input"
        />
      </div>
      <div id="colors-input-status" class="grid gap-1 text-sm" role="status" data-testid="colors-status">
        <p>{{ t('colors.input.count', { count: n(colors.length) }, colors.length) }}</p>
        <p v-if="parsed.invalid.length > 0" class="text-destructive" data-testid="colors-invalid">
          {{ t('colors.input.invalid', { entries: parsed.invalid.join(', ') }) }}
        </p>
        <p v-if="parsed.alphaIgnored" data-testid="colors-alpha">{{ t('colors.input.alpha') }}</p>
        <p v-if="parsed.dropped > 0" data-testid="colors-dropped">{{ t('colors.input.dropped', { max: n(maxColors), count: n(parsed.dropped) }) }}</p>
      </div>

      <div class="grid gap-2" data-testid="colors-import">
        <h3 class="font-medium">{{ t('colors.import.heading') }}</h3>
        <p class="text-sm">{{ t('colors.import.intro') }}</p>
        <Button v-if="!projects" type="button" variant="outline" class="w-fit" data-testid="colors-import-show" @click="showProjects">
          <ImportIcon aria-hidden="true" />
          {{ t('colors.import.show') }}
        </Button>
        <div v-else-if="projects.length > 0" class="flex flex-wrap items-end gap-3">
          <div class="grid gap-1">
            <label for="colors-project" class="text-sm font-medium">{{ t('colors.import.project') }}</label>
            <select id="colors-project" v-model="projectId" :class="selectClass" data-testid="colors-project">
              <option v-for="project in projects" :key="project.id" :value="project.id">{{ project.name }}</option>
            </select>
          </div>
          <Button type="button" :disabled="importing || !projectId" data-testid="colors-import-run" @click="importFrom(projectId)">
            {{ t('colors.import.run') }}
          </Button>
        </div>
        <p v-else class="text-sm">{{ t('colors.import.noProjects') }}</p>
        <p role="status" :class="importFailed ? 'text-destructive text-sm' : 'text-sm'" data-testid="colors-import-message">{{ importMessage }}</p>
      </div>

      <div class="grid gap-2">
        <h3 class="font-medium">{{ t('colors.share.heading') }}</h3>
        <p class="text-sm">{{ t('colors.share.intro') }}</p>
        <div class="flex flex-wrap gap-3">
          <Button type="button" variant="outline" data-testid="colors-copy" @click="copyLink">
            <CopyIcon aria-hidden="true" />
            {{ t('colors.share.copy') }}
          </Button>
          <Button as-child variant="outline">
            <a :href="jsonHref" download="palette.json" data-testid="colors-export-json">
              <DownloadIcon aria-hidden="true" />
              {{ t('colors.share.json') }}
            </a>
          </Button>
          <Button as-child variant="outline">
            <a :href="cssHref" download="palette.css" data-testid="colors-export-css">
              <DownloadIcon aria-hidden="true" />
              {{ t('colors.share.css') }}
            </a>
          </Button>
        </div>
        <p role="status" class="text-sm" data-testid="colors-copy-message">{{ copyMessage }}</p>
      </div>
    </section>

    <section aria-labelledby="colors-contrast-heading" class="grid min-w-0 grid-cols-1 gap-3">
      <h2 id="colors-contrast-heading" class="text-lg font-semibold">{{ t('colors.contrast.heading') }}</h2>
      <p class="max-w-3xl text-sm">{{ t('colors.contrast.intro') }}</p>
      <p v-if="colors.length < 2" data-testid="colors-too-few">{{ t('colors.contrast.tooFew') }}</p>
      <template v-else>
        <p class="text-sm" data-testid="colors-summary">
          {{ t('colors.contrast.summary', { passing: n(passingCount), total: n(pairCount) }) }}
        </p>
        <div class="min-w-0 rounded-xl border">
          <Table :label="t('colors.contrast.region')" class="min-w-[40rem]" data-two-dimensional data-testid="colors-matrix">
            <caption class="sr-only">{{ t('colors.contrast.caption') }}</caption>
            <TableHeader>
              <TableRow>
                <TableHead scope="col" class="align-bottom">{{ t('colors.contrast.corner') }}</TableHead>
                <TableHead v-for="color in colors" :key="color.hex" scope="col" class="align-bottom whitespace-normal">
                  <span class="flex items-center gap-2">
                    <svg class="size-4 shrink-0" viewBox="0 0 16 16" aria-hidden="true">
                      <rect x="0.5" y="0.5" width="15" height="15" rx="3" :fill="color.hex" stroke="currentColor" />
                    </svg>
                    <span class="break-all">{{ label(color) }}</span>
                  </span>
                </TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              <TableRow v-for="row in matrix" :key="row.foreground.hex">
                <TableHead scope="row" class="whitespace-normal">
                  <span class="flex items-center gap-2">
                    <svg class="size-4 shrink-0" viewBox="0 0 16 16" aria-hidden="true">
                      <rect x="0.5" y="0.5" width="15" height="15" rx="3" :fill="row.foreground.hex" stroke="currentColor" />
                    </svg>
                    <span class="break-all">{{ label(row.foreground) }}</span>
                  </span>
                </TableHead>
                <TableCell v-for="(cell, index) in row.cells" :key="index" class="align-top whitespace-normal" data-testid="colors-cell">
                  <span v-if="!cell" class="text-muted-foreground">{{ t('colors.contrast.same') }}</span>
                  <div v-else class="grid gap-1">
                    <span class="flex items-center gap-2">
                      <svg class="h-5 w-8 shrink-0" viewBox="0 0 32 20" aria-hidden="true">
                        <rect x="0.5" y="0.5" width="31" height="19" rx="3" :fill="cell.background.hex" stroke="currentColor" />
                        <rect x="6" y="7" width="20" height="6" rx="2" :fill="cell.foreground.hex" />
                      </svg>
                      <strong data-testid="colors-ratio">{{ t('colors.contrast.ratio', { ratio: n(displayRatio(cell.ratio), { minimumFractionDigits: 2, maximumFractionDigits: 2 }) }) }}</strong>
                    </span>
                    <ul class="grid gap-0.5 text-xs">
                      <li v-for="use in contrastUses" :key="use" data-testid="colors-verdict">
                        {{ t(`colors.contrast.use.${use}`) }}: {{ cell.passes[use] ? t('colors.contrast.pass') : t('colors.contrast.fail') }}
                      </li>
                    </ul>
                    <div v-if="cell.suggestion" class="grid gap-1 text-xs" data-testid="colors-suggestion">
                      <span>
                        {{
                          t('colors.contrast.suggestion', {
                            hex: cell.suggestion.hex,
                            ratio: n(displayRatio(cell.suggestion.ratio), { minimumFractionDigits: 2, maximumFractionDigits: 2 }),
                          })
                        }}
                      </span>
                      <Button
                        type="button"
                        variant="outline"
                        size="sm"
                        class="h-auto min-h-6 w-fit py-0.5 text-xs whitespace-normal"
                        :aria-label="t('colors.contrast.useSuggestionLabel', { hex: cell.suggestion.hex, color: label(cell.foreground) })"
                        data-testid="colors-use-suggestion"
                        @click="useSuggestion(cell.foreground, cell.suggestion.hex)"
                      >
                        {{ t('colors.contrast.useSuggestion') }}
                      </Button>
                    </div>
                  </div>
                </TableCell>
              </TableRow>
            </TableBody>
          </Table>
        </div>
      </template>
    </section>

    <section aria-labelledby="colors-vision-heading" class="grid min-w-0 grid-cols-1 gap-4">
      <h2 id="colors-vision-heading" class="text-lg font-semibold">{{ t('colors.vision.heading') }}</h2>
      <p class="max-w-3xl text-sm">{{ t('colors.vision.intro') }}</p>
      <div class="grid grid-cols-1 gap-4 lg:grid-cols-2">
        <section
          v-for="item in visionViews"
          :key="item.view"
          :aria-labelledby="`colors-vision-${item.view}`"
          class="bg-card grid content-start gap-3 rounded-lg border p-4"
          :data-testid="`colors-vision-${item.view}`"
        >
          <h3 :id="`colors-vision-${item.view}`" class="font-medium">{{ t(`colors.vision.views.${item.view}.name`) }}</h3>
          <p class="text-muted-foreground text-sm">{{ t(`colors.vision.views.${item.view}.description`) }}</p>
          <svg
            v-if="item.swatches.length > 0"
            role="img"
            :aria-label="t('colors.vision.paletteLabel', { view: t(`colors.vision.views.${item.view}.name`) })"
            :viewBox="`0 0 ${item.swatches.length * 36} 32`"
            class="h-8 max-w-full"
            preserveAspectRatio="xMinYMid meet"
          >
            <rect
              v-for="(swatch, index) in item.swatches"
              :key="swatch.color.hex"
              :x="index * 36 + 0.5"
              y="0.5"
              width="31"
              height="31"
              rx="4"
              :fill="swatch.shown"
              stroke="currentColor"
            />
          </svg>
          <svg
            v-if="item.swatches.length > 0"
            role="img"
            :aria-label="t('colors.vision.sampleLabel', { view: t(`colors.vision.views.${item.view}.name`) })"
            viewBox="0 0 240 120"
            class="h-auto w-full max-w-sm"
          >
            <rect x="0.5" y="0.5" width="239" height="119" rx="6" :fill="item.sample.background" stroke="currentColor" />
            <rect x="12" y="12" width="120" height="10" rx="3" :fill="item.sample.text" />
            <rect x="12" y="32" width="200" height="5" rx="2" :fill="item.sample.text" opacity="0.85" />
            <rect x="12" y="43" width="180" height="5" rx="2" :fill="item.sample.text" opacity="0.85" />
            <rect x="12" y="54" width="70" height="5" rx="2" :fill="item.sample.accents[0] ?? item.sample.text" />
            <rect x="12" y="76" width="84" height="28" rx="5" :fill="item.sample.accents[0] ?? item.sample.text" />
            <rect x="26" y="87" width="56" height="6" rx="2" :fill="item.sample.background" />
            <circle cx="120" cy="90" r="9" :fill="item.sample.accents[1] ?? item.sample.text" />
            <circle cx="146" cy="90" r="9" :fill="item.sample.accents[2] ?? item.sample.text" />
            <rect x="166" y="80" width="62" height="20" rx="10" fill="none" :stroke="item.sample.accents[1] ?? item.sample.text" stroke-width="3" />
          </svg>
          <div class="grid gap-1 text-sm" data-testid="colors-confusable">
            <p v-if="item.confusable.length === 0">{{ t('colors.vision.noConfusion') }}</p>
            <template v-else>
              <p class="font-medium">{{ t('colors.vision.confusion', { count: n(item.confusable.length) }, item.confusable.length) }}</p>
              <ul class="list-disc ps-5">
                <li v-for="[first, second] in item.confusable" :key="first.hex + second.hex" data-testid="colors-confusable-pair">
                  {{ t('colors.vision.pair', { first: label(first), second: label(second) }) }}
                </li>
              </ul>
            </template>
          </div>
        </section>
      </div>
      <Alert>
        <AlertDescription>{{ t('colors.vision.note') }}</AlertDescription>
      </Alert>
    </section>
  </div>
</template>
