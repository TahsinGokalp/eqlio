<script setup lang="ts">
import { DownloadIcon, FileTextIcon, Share2Icon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, onMounted, ref, useId, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { toast } from 'vue-sonner'
import { api, ConflictError, UnauthorizedError, type ReportSharing, type AuditReport, type AuditReportKind, type ProjectLanguage } from '@/api'
import DeleteReportDialog from '@/components/scans/DeleteReportDialog.vue'
import ShareReportDialog from '@/components/scans/ShareReportDialog.vue'
import { Button } from '@/components/ui/button'
import { usePolling } from '@/composables/usePolling'
import { locales } from '@/i18n'
import { commonErrorMessage } from '@/lib/errors'
import { hasRole } from '@/session'

/**
 * The reports of an audit: create one in any report language, whatever the interface language, and download it as
 * HTML or PDF once the worker has built it. With `kind="review"`, the review report of the Turkish checklist, which is
 * written in Turkish only. With `kind="statement"`, the files of one accessibility statement, in its language; with
 * `kind="conformance"`, the files of one accessibility conformance report, in its language (`statementId` and
 * `statementLanguage` then name the conformance report). With `frenchOnly`, the results report of an audit under the
 * RGAA, which follows the referential's French audit report and is written in French only.
 */
const props = withDefaults(
  defineProps<{
    projectId: string
    auditId: string
    kind?: AuditReportKind
    statementId?: string
    statementLanguage?: ProjectLanguage
    frenchOnly?: boolean
  }>(),
  { kind: 'results', statementId: undefined, statementLanguage: undefined, frenchOnly: false },
)
const review = computed(() => props.kind === 'review')
/** The files of one document drafted from the audit: a statement or a conformance report. */
const statement = computed(() => props.kind === 'statement' || props.kind === 'conformance')
const conformance = computed(() => props.kind === 'conformance')
/** The one language the files can be in, when it is fixed. */
/** The results report of an audit under the RGAA is written in French only. */
const french = computed(() => props.kind === 'results' && props.frenchOnly)
const fixedLanguage = computed<ProjectLanguage | null>(() =>
  review.value ? 'tr' : statement.value ? (props.statementLanguage ?? 'en') : french.value ? 'fr' : null,
)
const emit = defineEmits<{ incomplete: [] }>()

const { t, d, n } = useLocaleFormats()
const id = useId()

const reports = ref<AuditReport[]>([])
const language = ref<ProjectLanguage>('en')
const languageChosen = ref(false)
/** Off by default: a results report numbers the testers of the user test sessions instead of naming them. */
const nameTesters = ref(false)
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
    const list = conformance.value
      ? await api.listAuditReports(props.projectId, props.auditId, undefined, props.statementId)
      : await api.listAuditReports(props.projectId, props.auditId, statement.value ? props.statementId : undefined)
    const before = new Map(reports.value.map((report) => [report.id, report.status]))
    for (const report of list.items.filter((item) => (item.kind ?? 'results') === props.kind)) {
      const previous = before.get(report.id)
      if ((previous === 'pending' || previous === 'running') && (report.status === 'ready' || report.status === 'failed')) {
        announcement.value = t(`reports.announce.${report.status}`, { language: languageName(report.language) })
      }
    }
    reports.value = list.items.filter((report) => (report.kind ?? 'results') === props.kind)
    if (fixedLanguage.value) {
      language.value = fixedLanguage.value
    } else if (!languageChosen.value) {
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
  () => props.auditId,
  () => {
    reports.value = []
    languageChosen.value = false
    void refreshNow()
  },
)

function created(report: AuditReport): string {
  return d(new Date(report.createdAt), { dateStyle: 'medium', timeStyle: 'short' })
}

/** The report the delete dialog asks about; a report being prepared cannot be deleted. */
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
const sharingReport = ref<AuditReport | null>(null)
const shareOpen = ref(false)

function askShare(report: AuditReport) {
  sharingReport.value = report
  shareOpen.value = true
}

const deleting = ref<AuditReport | null>(null)
const deleteOpen = ref(false)

function askDelete(report: AuditReport) {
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
    const report = await api.createAuditReport(
      props.projectId,
      props.auditId,
      fixedLanguage.value ?? language.value,
      props.kind,
      statement.value ? props.statementId : undefined,
      props.kind === 'results' && nameTesters.value,
    )
    announcement.value = t('reports.announce.queued', { language: languageName(report.language) })
    await refreshNow()
  } catch (failure) {
    if (failure instanceof ConflictError && failure.code === 'incomplete') {
      toast.error(t(conformance.value ? 'conformance.files.incomplete' : 'statements.files.incomplete'))
      emit('incomplete')
    } else {
      toast.error(commonErrorMessage(failure, t, 'reports.createFailed'))
    }
  } finally {
    creating.value = false
  }
}
</script>

<template>
  <section
    :aria-labelledby="`${id}-heading`"
    class="grid gap-3 rounded-xl border p-4"
    :data-testid="review ? 'review-reports' : conformance ? 'conformance-files' : statement ? 'statement-files' : 'audit-reports'"
  >
    <h2 :id="`${id}-heading`" tabindex="-1" class="text-lg font-semibold outline-hidden">
      {{ review ? t('review.report.heading') : conformance ? t('conformance.files.heading') : statement ? t('statements.files.heading') : t('auditResults.reports.heading') }}
    </h2>
    <p class="max-w-3xl text-sm">
      {{ review ? t('review.report.intro') : conformance ? t('conformance.files.intro') : statement ? t('statements.files.intro') : t('auditResults.reports.intro') }}
    </p>

    <form v-if="hasRole('member')" class="flex flex-wrap items-end gap-3" @submit.prevent="create">
      <p v-if="review" class="text-sm">{{ t('review.report.language') }}</p>
      <p v-else-if="french" class="w-full text-sm" data-testid="report-language-french">{{ t('rgaa.report.language') }}</p>
      <p v-else-if="statement" class="text-sm">
        {{ t(conformance ? 'conformance.files.language' : 'statements.files.language', { language: languageName(fixedLanguage ?? 'en') }) }}
      </p>
      <div v-else class="grid w-full max-w-60 gap-2">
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
      <label
        v-if="kind === 'results'"
        :for="`${id}-name-testers`"
        class="flex min-h-9 w-full cursor-pointer items-center gap-2 text-sm"
      >
        <input :id="`${id}-name-testers`" v-model="nameTesters" type="checkbox" class="accent-primary size-4" data-testid="report-name-testers" />
        {{ t('userTests.report.nameTesters') }}
      </label>
      <Button type="submit" :disabled="creating" data-testid="create-report">
        <FileTextIcon aria-hidden="true" />
        {{ conformance ? t('conformance.files.create') : statement ? t('statements.files.create') : t('reports.create') }}
      </Button>
    </form>

    <p class="sr-only" role="status">{{ announcement }}</p>
    <p v-if="loadFailed" class="text-destructive text-sm">{{ t('reports.loadFailed') }}</p>

    <ul v-if="reports.length > 0" class="grid gap-3" :aria-label="t('auditResults.reports.listLabel')">
      <li
        v-for="report in reports"
        :key="report.id"
        class="grid gap-1 border-t pt-3 text-sm first:border-t-0 first:pt-0"
        :data-report-status="report.status"
      >
        <p>
          <span class="font-medium" :lang="report.language">{{ languageName(report.language) }}</span>
          ·
          {{ created(report) }}
          <template v-if="report.nameTesters"> · {{ t('userTests.report.named') }}</template>
        </p>
        <p v-if="report.status === 'pending' || report.status === 'running'" class="text-muted-foreground">
          {{ t('reports.preparing') }}
        </p>
        <p v-else-if="report.status === 'failed'" class="text-destructive">{{ t('reports.failed') }}</p>
        <template v-else>
          <p class="flex flex-wrap gap-x-4 gap-y-1">
            <a
              v-for="format in ['html', 'pdf'] as const"
              :key="format"
              :href="api.auditReportFileUrl(report.id, format)"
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
      :report="{ auditReportId: sharingReport.id }"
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
      audit
      @deleted="deleted"
    />
  </section>
</template>
