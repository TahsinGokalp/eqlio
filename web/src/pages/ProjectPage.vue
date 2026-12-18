<script setup lang="ts">
import { ArrowLeftIcon, ClipboardCheckIcon, ContrastIcon, ExternalLinkIcon, EyeIcon, FileTextIcon, HandIcon, Link2OffIcon, ListFilterIcon, PencilIcon, PlayIcon, QrCodeIcon, Trash2Icon, VolumeIcon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  NotFoundError,
  UnauthorizedError,
  ValidationError,
  type CriterionListItem,
  type ProjectDetail,
  type ScanSummary,
} from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import AuthenticationSection from '@/components/projects/AuthenticationSection.vue'
import FlowsSection from '@/components/projects/FlowsSection.vue'
import DeleteProjectDialog from '@/components/projects/DeleteProjectDialog.vue'
import AlertSection from '@/components/alerts/AlertSection.vue'
import WebhookSection from '@/components/alerts/WebhookSection.vue'
import IssueTrackerSection from '@/components/trackers/IssueTrackerSection.vue'
import ScheduleSection from '@/components/projects/ScheduleSection.vue'
import ReportSharesSection from '@/components/projects/ReportSharesSection.vue'
import ToolbarSection from '@/components/projects/ToolbarSection.vue'
import ScanTable from '@/components/scans/ScanTable.vue'
import ScoreSummary from '@/components/score/ScoreSummary.vue'
import TrendSection from '@/components/trends/TrendSection.vue'
import TopFixesSection from '@/components/issues/TopFixesSection.vue'
import AssistantPanel from '@/components/ai/AssistantPanel.vue'
import { useAiStatus } from '@/composables/useAiStatus'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { usePolling } from '@/composables/usePolling'
import { locales } from '@/i18n'
import { commonErrorMessage } from '@/lib/errors'
import { useDocumentTitle } from '@/lib/documentTitle'
import { hasRole } from '@/session'

const { t, d, locale } = useLocaleFormats()
const aiStatus = useAiStatus()
const route = useRoute()
const router = useRouter()

const id = computed(() => String(route.params.id))
const project = ref<ProjectDetail | null>(null)
useDocumentTitle(() => project.value?.name)
const scans = ref<ScanSummary[] | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)

const pageUrl = ref('')
const urlError = ref('')
const siteError = ref('')
const starting = ref(false)
const deleteOpen = ref(false)

const host = computed(() => (project.value ? new URL(project.value.baseUrl).host : ''))
const active = computed(() => (scans.value ?? []).some((scan) => scan.status === 'pending' || scan.status === 'running'))
/** The latest completed site scan, whose documents the documents section links to. */
const documentScan = computed(() => (scans.value ?? []).find((scan) => scan.mode === 'site' && scan.status === 'completed') ?? null)
/** The latest completed scan of pages (not a user flow), whose media the media section links to. */
const mediaScan = computed(() => (scans.value ?? []).find((scan) => scan.mode !== 'flow' && scan.status === 'completed') ?? null)
const languageName = computed(() => locales.find((locale) => locale.code === project.value?.defaultLanguage)?.name ?? '')

async function load() {
  try {
    const [loaded, recent] = await Promise.all([api.getProject(id.value), api.listProjectScans(id.value)])
    project.value = loaded
    scans.value = recent
    error.value = null
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
      project.value = null
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

/** The success criteria of the project's WCAG version and level that no rule checks, or only in part. */
const criteria = ref<CriterionListItem[] | null>(null)
const criteriaFailed = ref(false)
const manualCriteria = computed(() => (criteria.value ?? []).filter((c) => c.automation === 'manual'))
const partialCount = computed(() => (criteria.value ?? []).filter((c) => c.automation === 'partial').length)

watch(
  [() => project.value?.settings.wcagVersion, () => project.value?.settings.wcagLevel, locale],
  async ([version, level, language]) => {
    if (!version || !level) {
      return
    }
    try {
      criteria.value = (await api.listCriteria(version, level, language)).criteria
      criteriaFailed.value = false
    } catch (failure) {
      if (!(failure instanceof UnauthorizedError)) {
        criteriaFailed.value = true
      }
    }
  },
)

const { refreshNow } = usePolling(async () => {
  await load()
  return active.value ? 2000 : 30000
})

watch(id, () => {
  project.value = null
  scans.value = null
  void refreshNow()
})

const findsPages = computed(() => !!project.value && (project.value.settings.useSitemap || project.value.settings.followLinks))

const discoveryText = computed(() => {
  const settings = project.value?.settings
  if (!settings) {
    return ''
  }
  const ways = [
    ...(settings.useSitemap ? [t('projects.form.discoverySitemap')] : []),
    ...(settings.followLinks ? [t('projects.form.discoveryLinks')] : []),
  ]
  return ways.length > 0 ? ways.join(', ') : t('projects.detail.homeOnly')
})

/** Starts a scan of the whole site, or of one page when `url` is given. */
async function startScan(url?: string) {
  if (!project.value) {
    return
  }

  urlError.value = ''
  siteError.value = ''
  starting.value = true
  try {
    const scan = await api.startScan(project.value.id, url)
    pageUrl.value = ''
    toast.success(t('scans.form.started'))
    await router.push({ name: 'scan', params: { id: scan.id } })
  } catch (failure) {
    if (url) {
      urlError.value =
        failure instanceof ValidationError
          ? t('projects.scan.otherHost', { host: host.value })
          : commonErrorMessage(failure, t, 'scans.form.failedToStart')
      await nextTick()
      document.getElementById('scan-url')?.focus()
    } else {
      siteError.value = commonErrorMessage(failure, t, 'scans.form.failedToStart')
    }
  } finally {
    starting.value = false
  }
}

async function startPageScan() {
  const url = pageUrl.value.trim()
  if (!url) {
    urlError.value = t('projects.scan.urlRequired')
    await nextTick()
    document.getElementById('scan-url')?.focus()
    return
  }

  await startScan(url)
}

const authSection = ref<InstanceType<typeof AuthenticationSection> | null>(null)

/** Adds the exclude patterns the sign-in section suggests for sign-out links to the project's settings. */
async function addExcludes(patterns: string[]) {
  const current = project.value
  if (!current) {
    return
  }
  try {
    const excludePatterns = [...current.settings.excludePatterns, ...patterns.filter((p) => !current.settings.excludePatterns.includes(p))]
    const updated = await api.updateProject(current.id, {
      name: current.name,
      baseUrl: current.baseUrl,
      defaultLanguage: current.defaultLanguage,
      settings: { ...current.settings, excludePatterns },
    })
    project.value = { ...current, ...updated }
    toast.success(t('siteAuth.excludesAdded'))
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      toast.error(commonErrorMessage(failure, t, 'siteAuth.excludesFailed'))
    }
  } finally {
    await authSection.value?.refresh()
  }
}

async function deleted() {
  toast.success(t('projects.delete.done', { name: project.value?.name ?? '' }))
  await router.push({ name: 'projects' })
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'projects' }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('projects.back') }}
    </RouterLink>

    <div class="flex flex-wrap items-start justify-between gap-3">
      <div class="grid min-w-0 gap-1">
        <PageHeading>
          <span class="sr-only">{{ t('projects.detail.title') }}: </span>{{ project?.name ?? t('projects.detail.title') }}
        </PageHeading>
        <p v-if="project" class="text-muted-foreground text-sm break-all">{{ project.baseUrl }}</p>
        <p v-if="project?.team" class="text-muted-foreground text-sm" data-testid="project-team">
          {{ t('projects.detail.team', { team: project.team.name }) }}
        </p>
      </div>
      <div v-if="project" class="flex flex-wrap gap-2">
        <Button as-child variant="outline">
          <RouterLink :to="{ name: 'project-issues', params: { id: project.id } }" data-testid="project-issues">
            <ListFilterIcon aria-hidden="true" />
            {{ t('issues.openList') }}
          </RouterLink>
        </Button>
        <Button v-if="hasRole('admin')" as-child variant="outline">
          <RouterLink :to="{ name: 'project-edit', params: { id: project.id } }">
            <PencilIcon aria-hidden="true" />
            {{ t('projects.detail.edit') }}
          </RouterLink>
        </Button>
        <Button v-if="hasRole('admin')" variant="destructive" data-testid="delete-project" @click="deleteOpen = true">
          <Trash2Icon aria-hidden="true" />
          {{ t('projects.detail.delete') }}
        </Button>
      </div>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('projects.detail.notFound') : t('projects.detail.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!project && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="project">
      <ScoreSummary v-if="project.score" :score="project.score" :heading="t('score.projectHeading')">
        <p class="text-sm">
          {{ t('score.fromScan', { date: d(new Date(project.score.scannedAt), { dateStyle: 'medium', timeStyle: 'short' }) }) }}
          <RouterLink
            :to="{ name: 'scan', params: { id: project.score.scanId } }"
            class="text-primary underline underline-offset-4"
            data-testid="score-scan"
          >
            {{ t('score.openScan') }}
          </RouterLink>
        </p>
      </ScoreSummary>

      <TrendSection :project-id="project.id" :refresh-key="project.score?.scanId ?? null" />

      <TopFixesSection :project-id="project.id" :refresh-key="project.score?.scanId ?? null" />

      <AssistantPanel v-if="aiStatus.enabled('assistant')" :key="`assistant-${project.id}`" :project-id="project.id" />

      <section v-if="hasRole('member')" aria-labelledby="scan-form-heading">
        <Card>
          <CardHeader>
            <CardTitle id="scan-form-heading" as="h2" class="text-lg font-semibold">{{ t('projects.scan.heading') }}</CardTitle>
          </CardHeader>
          <CardContent class="grid gap-6">
            <div class="grid gap-3">
              <h3 class="font-medium">{{ t('projects.scan.siteHeading') }}</h3>
              <p id="scan-site-hint" class="text-muted-foreground text-sm">
                {{
                  findsPages
                    ? t('projects.scan.siteHint', { url: project.baseUrl, max: project.settings.maxPages })
                    : t('projects.scan.siteHintHomeOnly', { url: project.baseUrl })
                }}
              </p>
              <Alert v-if="siteError" variant="destructive" role="alert">
                <AlertDescription>{{ siteError }}</AlertDescription>
              </Alert>
              <Button
                size="lg"
                class="w-full sm:w-fit"
                :disabled="starting"
                aria-describedby="scan-site-hint"
                data-testid="scan-site"
                @click="startScan()"
              >
                {{ starting ? t('scans.form.submitting') : t('projects.scan.site') }}
              </Button>
            </div>
            <form class="grid gap-4" novalidate aria-labelledby="scan-page-heading" @submit.prevent="startPageScan">
              <h3 id="scan-page-heading" class="font-medium">{{ t('projects.scan.pageHeading') }}</h3>
              <FormField
                id="scan-url"
                v-slot="field"
                :label="t('projects.scan.urlLabel')"
                :hint="t('projects.scan.urlHint', { host })"
                :error="urlError"
              >
                <Input v-bind="field" v-model="pageUrl" type="url" inputmode="url" autocomplete="url" class="h-9" />
              </FormField>
              <Button type="submit" variant="outline" size="lg" class="w-full sm:w-fit" :disabled="starting">
                {{ t('projects.scan.page') }}
              </Button>
            </form>
          </CardContent>
        </Card>
      </section>

      <AuthenticationSection v-if="hasRole('admin')" ref="authSection" :key="`auth-${project.id}`" :project-id="project.id" @add-excludes="addExcludes" />

      <FlowsSection :key="`flows-${project.id}`" :project-id="project.id" />

      <ScheduleSection v-if="hasRole('admin')" :project="project" @saved="(schedule) => project && (project.schedule = schedule)" />

      <AlertSection v-if="hasRole('admin')" :key="`alerts-${project.id}`" :project-id="project.id" />
      <WebhookSection v-if="hasRole('admin')" :key="`webhooks-${project.id}`" :project-id="project.id" />
      <IssueTrackerSection v-if="hasRole('admin')" :key="`tracker-${project.id}`" :project-id="project.id" />

      <section aria-labelledby="settings-heading" class="grid gap-3">
        <h2 id="settings-heading" class="text-lg font-semibold">{{ t('projects.form.settings') }}</h2>
        <dl class="grid gap-x-6 gap-y-3 text-sm sm:grid-cols-[max-content_1fr]">
          <dt class="text-muted-foreground">{{ t('projects.form.language') }}</dt>
          <dd :lang="project.defaultLanguage">{{ languageName }}</dd>
          <dt class="text-muted-foreground">{{ t('projects.detail.standard') }}</dt>
          <dd>WCAG {{ project.settings.wcagVersion }} {{ project.settings.wcagLevel }}</dd>
          <dt class="text-muted-foreground">{{ t('projects.form.viewports') }}</dt>
          <dd>{{ project.settings.viewports.map((v) => t(`projects.viewport.${v}`)).join(', ') }}</dd>
          <template v-if="project.settings.modes?.length">
            <dt class="text-muted-foreground">{{ t('projects.form.modes') }}</dt>
            <dd>{{ project.settings.modes.map((m) => t(`projects.mode.${m}`)).join(', ') }}</dd>
          </template>
          <dt class="text-muted-foreground">{{ t('projects.form.discovery') }}</dt>
          <dd>{{ discoveryText }}</dd>
          <dt class="text-muted-foreground">{{ t('projects.form.maxPages') }}</dt>
          <dd class="tabular-nums">{{ project.settings.maxPages }}</dd>
          <dt class="text-muted-foreground">{{ t('projects.form.maxDepth') }}</dt>
          <dd class="tabular-nums">{{ project.settings.maxDepth }}</dd>
          <dt class="text-muted-foreground">{{ t('projects.form.concurrency') }}</dt>
          <dd class="tabular-nums">{{ project.settings.concurrency }}</dd>
          <dt class="text-muted-foreground">{{ t('projects.form.requestDelay') }}</dt>
          <dd class="tabular-nums">{{ t('projects.detail.milliseconds', { count: project.settings.requestDelayMs }) }}</dd>
          <dt class="text-muted-foreground">robots.txt</dt>
          <dd>{{ project.settings.respectRobotsTxt ? t('projects.detail.robotsFollowed') : t('projects.detail.robotsIgnored') }}</dd>
          <dt class="text-muted-foreground">{{ t('projects.form.include') }}</dt>
          <dd class="font-mono break-all">{{ project.settings.includePatterns.join(', ') || t('projects.detail.allPages') }}</dd>
          <dt class="text-muted-foreground">{{ t('projects.form.exclude') }}</dt>
          <dd class="font-mono break-all">{{ project.settings.excludePatterns.join(', ') || t('projects.detail.none') }}</dd>
          <dt class="text-muted-foreground">{{ t('projects.form.important') }}</dt>
          <dd class="font-mono break-all" data-testid="important-patterns">
            {{ (project.settings.importantPatterns ?? []).join(', ') || t('projects.detail.none') }}
          </dd>
        </dl>
      </section>

      <section aria-labelledby="review-heading" class="grid gap-3">
        <h2 id="review-heading" class="text-lg font-semibold">{{ t('issues.review.title') }}</h2>
        <p class="max-w-3xl text-sm">{{ t('projects.detail.reviewIntro') }}</p>
        <Button as-child variant="outline" class="w-fit">
          <RouterLink :to="{ name: 'project-review', params: { id: project.id } }" data-testid="project-review">
            <EyeIcon aria-hidden="true" />
            {{ t('projects.detail.reviewLink') }}
          </RouterLink>
        </Button>
      </section>

      <section aria-labelledby="audits-heading" class="grid gap-3">
        <h2 id="audits-heading" class="text-lg font-semibold">{{ t('audits.projectLink') }}</h2>
        <p class="max-w-3xl text-sm">{{ t('audits.projectIntro') }}</p>
        <Button as-child variant="outline" class="w-fit">
          <RouterLink :to="{ name: 'project-audits', params: { id: project.id } }" data-testid="project-audits">
            <ClipboardCheckIcon aria-hidden="true" />
            {{ t('audits.title') }}
          </RouterLink>
        </Button>
      </section>

      <section aria-labelledby="documents-heading" class="grid gap-3" data-testid="project-documents">
        <h2 id="documents-heading" class="text-lg font-semibold">{{ t('documents.title') }}</h2>
        <p class="max-w-3xl text-sm">{{ t('documents.projectIntro') }}</p>
        <Button v-if="documentScan" as-child variant="outline" class="h-auto min-h-9 w-fit max-w-full py-1.5 text-left whitespace-normal">
          <RouterLink :to="{ name: 'scan-documents', params: { id: documentScan.id } }" data-testid="project-documents-link">
            <FileTextIcon aria-hidden="true" />
            {{ t('documents.projectLink', { date: d(new Date(documentScan.finishedAt ?? documentScan.createdAt), { dateStyle: 'medium' }) }) }}
          </RouterLink>
        </Button>
        <p v-else class="text-muted-foreground text-sm">{{ t('documents.projectNone') }}</p>
      </section>

      <section aria-labelledby="links-heading" class="grid gap-3" data-testid="project-links">
        <h2 id="links-heading" class="text-lg font-semibold">{{ t('links.title') }}</h2>
        <p class="max-w-3xl text-sm">{{ t('links.projectIntro') }}</p>
        <Button v-if="documentScan" as-child variant="outline" class="h-auto min-h-9 w-fit max-w-full py-1.5 text-left whitespace-normal">
          <RouterLink :to="{ name: 'scan-links', params: { id: documentScan.id } }" data-testid="project-links-link">
            <Link2OffIcon aria-hidden="true" />
            {{ t('links.projectLink', { date: d(new Date(documentScan.finishedAt ?? documentScan.createdAt), { dateStyle: 'medium' }) }) }}
          </RouterLink>
        </Button>
        <p v-else class="text-muted-foreground text-sm">{{ t('links.projectNone') }}</p>
      </section>

      <section aria-labelledby="colors-heading" class="grid gap-3" data-testid="project-colors">
        <h2 id="colors-heading" class="text-lg font-semibold">{{ t('colors.title') }}</h2>
        <p class="max-w-3xl text-sm">{{ t('colors.project.intro') }}</p>
        <Button as-child variant="outline" class="h-auto min-h-9 w-fit max-w-full py-1.5 text-left whitespace-normal">
          <RouterLink :to="{ name: 'color-tool', query: { project: project.id } }" data-testid="project-colors-link">
            <ContrastIcon aria-hidden="true" />
            {{ t('colors.project.link') }}
          </RouterLink>
        </Button>
      </section>

      <section aria-labelledby="media-heading" class="grid gap-3" data-testid="project-media">
        <h2 id="media-heading" class="text-lg font-semibold">{{ t('media.title') }}</h2>
        <p class="max-w-3xl text-sm">{{ t('media.projectIntro') }}</p>
        <Button v-if="mediaScan" as-child variant="outline" class="h-auto min-h-9 w-fit max-w-full py-1.5 text-left whitespace-normal">
          <RouterLink :to="{ name: 'scan-media', params: { id: mediaScan.id } }" data-testid="project-media-link">
            <PlayIcon aria-hidden="true" />
            {{ t('media.projectLink', { date: d(new Date(mediaScan.finishedAt ?? mediaScan.createdAt), { dateStyle: 'medium' }) }) }}
          </RouterLink>
        </Button>
        <p v-else class="text-muted-foreground text-sm">{{ t('media.projectNone') }}</p>
      </section>

      <section aria-labelledby="audio-versions-heading" class="grid gap-3" data-testid="project-audio-versions">
        <h2 id="audio-versions-heading" class="text-lg font-semibold">{{ t('audioVersions.title') }}</h2>
        <p class="max-w-3xl text-sm">{{ t('audioVersions.project.intro') }}</p>
        <Button as-child variant="outline" class="w-fit">
          <RouterLink :to="{ name: 'project-audio-versions', params: { id: project.id } }" data-testid="project-audio-versions-link">
            <VolumeIcon aria-hidden="true" />
            {{ t('audioVersions.project.link') }}
          </RouterLink>
        </Button>
      </section>

      <section aria-labelledby="content-pages-heading" class="grid gap-3" data-testid="project-content-pages">
        <h2 id="content-pages-heading" class="text-lg font-semibold">{{ t('contentPages.title') }}</h2>
        <p class="max-w-3xl text-sm">{{ t('contentPages.project.intro') }}</p>
        <Button as-child variant="outline" class="w-fit">
          <RouterLink :to="{ name: 'project-content-pages', params: { id: project.id } }" data-testid="project-content-pages-link">
            <QrCodeIcon aria-hidden="true" />
            {{ t('contentPages.project.link') }}
          </RouterLink>
        </Button>
      </section>

      <section aria-labelledby="sign-heading" class="grid gap-3" data-testid="project-sign-language">
        <h2 id="sign-heading" class="text-lg font-semibold">{{ t('signLanguage.title') }}</h2>
        <p class="max-w-3xl text-sm">{{ t('signLanguage.project.intro') }}</p>
        <Button as-child variant="outline" class="w-fit">
          <RouterLink :to="{ name: 'project-sign-language', params: { id: project.id } }" data-testid="project-sign-language-link">
            <HandIcon aria-hidden="true" />
            {{ t('signLanguage.project.link') }}
          </RouterLink>
        </Button>
      </section>

      <section aria-labelledby="manual-heading" class="grid gap-3" data-testid="manual-criteria">
        <h2 id="manual-heading" class="text-lg font-semibold">{{ t('projects.detail.manual.heading') }}</h2>
        <p class="max-w-3xl text-sm">
          {{ t('projects.detail.manual.intro', { version: project.settings.wcagVersion, level: project.settings.wcagLevel }) }}
        </p>
        <Alert v-if="criteriaFailed" variant="destructive">
          <AlertDescription>{{ t('projects.detail.manual.loadFailed') }}</AlertDescription>
        </Alert>
        <template v-else-if="criteria">
          <p class="text-sm font-medium" data-testid="manual-count">{{ t('projects.detail.manual.count', manualCriteria.length) }}</p>
          <ul v-if="manualCriteria.length > 0" class="grid gap-x-6 gap-y-1.5 text-sm md:grid-cols-2">
            <li v-for="criterion in manualCriteria" :key="criterion.number" data-testid="manual-criterion">
              <a
                v-if="criterion.understandingUrl"
                :href="criterion.understandingUrl"
                target="_blank"
                rel="noopener noreferrer"
                class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4"
              >
                {{ t('results.criterion', { number: criterion.number, name: criterion.name, level: criterion.level }) }}
                <span class="sr-only">{{ t('results.newTab') }}</span>
                <ExternalLinkIcon class="size-3.5 shrink-0" aria-hidden="true" />
              </a>
              <span v-else>
                {{ t('results.criterion', { number: criterion.number, name: criterion.name, level: criterion.level }) }}
              </span>
            </li>
          </ul>
          <p v-if="partialCount > 0" class="text-muted-foreground text-sm">{{ t('projects.detail.manual.partial', partialCount) }}</p>
        </template>
        <p v-else class="text-muted-foreground text-sm">{{ t('common.loading') }}</p>
      </section>

      <section class="grid grid-cols-1 gap-3">
        <h2 id="project-scans-heading" class="text-lg font-semibold">{{ t('scans.list.heading') }}</h2>
        <p v-if="scans?.length === 0" class="text-muted-foreground">{{ t('projects.detail.noScans') }}</p>
        <ScanTable v-else-if="scans" :scans="scans" :label="t('scans.list.heading')" />
      </section>

      <ReportSharesSection :key="`shares-${project.id}`" :project-id="project.id" />

      <ToolbarSection v-if="hasRole('admin')" :project="project" @saved="(toolbar) => project && (project.toolbar = toolbar)" />

      <DeleteProjectDialog v-model:open="deleteOpen" :project="project" @deleted="deleted" />
    </template>
  </div>
</template>
