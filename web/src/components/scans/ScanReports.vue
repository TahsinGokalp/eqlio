<script setup lang="ts">
import { DownloadIcon, FileTextIcon, Share2Icon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, onMounted, ref, useId, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { toast } from 'vue-sonner'
import { api, ConflictError, UnauthorizedError, type ReportSharing, type ProjectLanguage, type ReportDetail, type ScanReport } from '@/api'
import DeleteReportDialog from '@/components/scans/DeleteReportDialog.vue'
import ShareReportDialog from '@/components/scans/ShareReportDialog.vue'
import { Button } from '@/components/ui/button'
import { usePolling } from '@/composables/usePolling'
import { locales } from '@/i18n'
import { commonErrorMessage } from '@/lib/errors'
import { hasRole } from '@/session'

/**
 * The reports of a finished scan: create one in any report language, whatever the interface language, and download
 * it as HTML or PDF once the worker has built it.
 */
const props = withDefaults(defineProps<{ scanId: string; summaryLanguages?: ProjectLanguage[] }>(), { summaryLanguages: () => [] })

const { t, d, n } = useLocaleFormats()
const id = useId()

const reports = ref<ScanReport[]>([])
const language = ref<ProjectLanguage>('en')
const languageChosen = ref(false)
const detail = ref<ReportDetail>('full')
const includeSummary = ref(false)
/** An AI summary is stored in the chosen report language, so the report can start with it. */
const summaryAvailable = computed(() => props.summaryLanguages.includes(language.value))
const creating = ref(false)
const loadFailed = ref(false)
/** Announced once when a report is queued and once when it is ready or failed, not on every poll. */
const announcement = ref('')

const busy = computed(() => reports.value.some((report) => report.status === 'pending' || report.status === 'running'))

function languageName(code: string): string {
  return locales.find((locale) => locale.code === code)?.name ?? code
}

function size(bytes: number | null): string {
  if (bytes === null) {
    return ''
  }
  return bytes >= 1024 * 1024
    ? t('reports.megabytes', { size: n(bytes / 1024 / 1024, { maximumFractionDigits: 1 }) })
    : t('reports.kilobytes', { size: n(Math.max(1, Math.round(bytes / 1024))) })
}

async function load() {
  try {
    const list = await api.listReports(props.scanId)
    const before = new Map(reports.value.map((report) => [report.id, report.status]))
    for (const report of list.items) {
      const previous = before.get(report.id)
      if ((previous === 'pending' || previous === 'running') && (report.status === 'ready' || report.status === 'failed')) {
        announcement.value = t(`reports.announce.${report.status}`, { language: languageName(report.language) })
      }
    }
    reports.value = list.items
    if (!languageChosen.value) {
      language.value = list.defaultLanguage
    }
    loadFailed.value = false
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadFailed.value = true
    }
  }
}

const { refreshNow } = usePolling(async () => {
  await load()
  return busy.value ? 2000 : 60000
})

watch(
  () => props.scanId,
  () => {
    reports.value = []
    languageChosen.value = false
    void refreshNow()
  },
)

function created(report: ScanReport): string {
  return d(new Date(report.createdAt), { dateStyle: 'medium', timeStyle: 'short' })
}

/** Whether reports may be shared by link; the share button shows only then. */
const sharing = ref<ReportSharing | null>(null)
onMounted(async () => {
  try {
    sharing.value = await api.getReportSharing()
  } catch {
    sharing.value = null
  }
})

/** The report the share dialog makes a link to. */
const sharingReport = ref<ScanReport | null>(null)
const shareOpen = ref(false)

function askShare(report: ScanReport) {
  sharingReport.value = report
  shareOpen.value = true
}

/** The report the delete dialog asks about; a report being prepared cannot be deleted. */
const deleting = ref<ScanReport | null>(null)
const deleteOpen = ref(false)

function askDelete(report: ScanReport) {
  deleting.value = report
  deleteOpen.value = true
}

async function deleted() {
  const report = deleting.value
  if (report) {
    reports.value = reports.value.filter((item) => item.id !== report.id)
    announcement.value = t('reports.delete.done', { language: languageName(report.language) })
  }
  // The button that opened the dialog is gone; keep focus in the section.
  await nextTick()
  document.getElementById(`${id}-heading`)?.focus()
  await refreshNow()
}

async function create() {
  creating.value = true
  try {
    const report = await api.createReport(props.scanId, language.value, detail.value, includeSummary.value && summaryAvailable.value)
    announcement.value = t('reports.announce.queued', { language: languageName(report.language) })
    await refreshNow()
  } catch (failure) {
    toast.error(
      failure instanceof ConflictError
        ? t(failure.problem.code === 'noSummary' ? 'aiSummary.report.noSummary' : 'reports.scanNotFinished')
        : commonErrorMessage(failure, t, 'reports.createFailed'),
    )
  } finally {
    creating.value = false
  }
}
</script>

<template>
  <section :aria-labelledby="`${id}-heading`" class="grid gap-3 rounded-xl border p-4" data-testid="reports">
    <h2 :id="`${id}-heading`" tabindex="-1" class="text-lg font-semibold outline-hidden">{{ t('reports.heading') }}</h2>
    <p class="max-w-3xl text-sm">{{ t('reports.intro') }}</p>

    <form v-if="hasRole('member')" class="flex flex-wrap items-end gap-3" @submit.prevent="create">
      <div class="grid w-full max-w-60 gap-2">
        <label :for="`${id}-language`" class="text-sm font-medium">{{ t('reports.language') }}</label>
        <select
          :id="`${id}-language`"
          v-model="language"
          class="border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2"
          data-testid="report-language"
          @change="languageChosen = true"
        >
          <option v-for="locale in locales" :key="locale.code" :value="locale.code" :lang="locale.code">{{ locale.name }}</option>
        </select>
      </div>
      <div class="grid w-full max-w-60 gap-2">
        <label :for="`${id}-detail`" class="text-sm font-medium">{{ t('reports.detail') }}</label>
        <select
          :id="`${id}-detail`"
          v-model="detail"
          :aria-describedby="`${id}-detail-hint`"
          class="border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2"
          data-testid="report-detail"
        >
          <option v-for="option in ['full', 'summary'] as const" :key="option" :value="option">{{ t(`reports.detailOption.${option}`) }}</option>
        </select>
      </div>
      <div v-if="summaryAvailable" class="flex min-h-9 w-full max-w-sm items-start gap-2">
        <input
          :id="`${id}-summary`"
          v-model="includeSummary"
          type="checkbox"
          class="accent-primary focus-visible:ring-ring mt-1 size-4 shrink-0 outline-hidden focus-visible:ring-3"
          :aria-describedby="`${id}-summary-hint`"
          data-testid="report-include-summary"
        />
        <div class="grid gap-1">
          <label :for="`${id}-summary`" class="text-sm font-medium">{{ t('aiSummary.report.include') }}</label>
          <p :id="`${id}-summary-hint`" class="text-muted-foreground text-sm">{{ t('aiSummary.report.includeHint') }}</p>
        </div>
      </div>
      <Button type="submit" :disabled="creating" data-testid="create-report">
        <FileTextIcon aria-hidden="true" />
        {{ t('reports.create') }}
      </Button>
    </form>
    <p :id="`${id}-detail-hint`" class="text-muted-foreground max-w-3xl text-sm">{{ t('reports.detailHint') }}</p>

    <p class="sr-only" role="status">{{ announcement }}</p>
    <p v-if="loadFailed" class="text-destructive text-sm">{{ t('reports.loadFailed') }}</p>

    <ul v-if="reports.length > 0" class="grid gap-3" :aria-label="t('reports.listLabel')">
      <li
        v-for="report in reports"
        :key="report.id"
        class="grid gap-1 border-t pt-3 text-sm first:border-t-0 first:pt-0"
        :data-report-status="report.status"
      >
        <p>
          <span class="font-medium" :lang="report.language">{{ languageName(report.language) }}</span>
          ·
          {{ t(`reports.detailOption.${report.detail}`) }}
          <template v-if="report.includeSummary">· {{ t('aiSummary.heading') }}</template>
          ·
          {{ created(report) }}
        </p>
        <p v-if="report.status === 'pending' || report.status === 'running'" class="text-muted-foreground">
          {{ t('reports.preparing') }}
        </p>
        <p v-else-if="report.status === 'failed'" class="text-destructive">{{ t('reports.failed') }}</p>
        <template v-else>
          <p class="text-muted-foreground">{{ t('reports.issueCount', report.issueCount ?? 0) }}</p>
          <p class="flex flex-wrap gap-x-4 gap-y-1">
            <a
              v-for="format in ['html', 'pdf'] as const"
              :key="format"
              :href="api.reportFileUrl(report.id, format)"
              download
              class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4"
              :data-testid="`report-${format}`"
            >
              <DownloadIcon class="size-4" aria-hidden="true" />
              {{ t(`reports.download.${format}`) }}
              <span class="sr-only">
                {{ t('reports.download.context', { language: languageName(report.language), date: created(report) }) }}
              </span>
              <span class="text-muted-foreground">({{ size(format === 'html' ? report.htmlBytes : report.pdfBytes) }})</span>
            </a>
          </p>
        </template>
        <p v-if="report.status === 'ready' || report.status === 'failed'" class="flex flex-wrap gap-2">
          <Button
            v-if="report.status === 'ready' && sharing?.enabled && hasRole('member')"
            type="button"
            variant="outline"
            size="sm"
            :data-testid="`share-report-${report.id}`"
            @click="askShare(report)"
          >
            <Share2Icon aria-hidden="true" />
            {{ t('reports.share.button') }}
            <span class="sr-only">{{ t('reports.share.context', { language: languageName(report.language), date: created(report) }) }}</span>
          </Button>
          <Button
            type="button"
            variant="outline"
            size="sm"
            :data-testid="`delete-report-${report.id}`"
            @click="askDelete(report)"
          >
            <Trash2Icon aria-hidden="true" />
            {{ t('reports.delete.button') }}
            <span class="sr-only">{{ t('reports.delete.context', { language: languageName(report.language), date: created(report) }) }}</span>
          </Button>
        </p>
      </li>
    </ul>

    <ShareReportDialog
      v-if="sharingReport && sharing"
      v-model:open="shareOpen"
      :report="{ scanReportId: sharingReport.id }"
      :language="languageName(sharingReport.language)"
      :date="created(sharingReport)"
      :default-days="sharing.defaultDays"
      :max-days="sharing.maxDays"
    />


    <DeleteReportDialog
      v-if="deleting"
      v-model:open="deleteOpen"
      :report-id="deleting.id"
      :language="languageName(deleting.language)"
      :date="created(deleting)"
      @deleted="deleted"
    />
  </section>
</template>
