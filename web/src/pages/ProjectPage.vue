<script setup lang="ts">
import { ArrowLeftIcon, ListFilterIcon, PencilIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import { api, NotFoundError, UnauthorizedError, ValidationError, type ProjectDetail, type ScanSummary } from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import DeleteProjectDialog from '@/components/projects/DeleteProjectDialog.vue'
import ScanTable from '@/components/scans/ScanTable.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { usePolling } from '@/composables/usePolling'
import { locales } from '@/i18n'
import { commonErrorMessage } from '@/lib/errors'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()

const id = computed(() => String(route.params.id))
const project = ref<ProjectDetail | null>(null)
const scans = ref<ScanSummary[] | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)

const pageUrl = ref('')
const urlError = ref('')
const siteError = ref('')
const starting = ref(false)
const deleteOpen = ref(false)

const host = computed(() => (project.value ? new URL(project.value.baseUrl).host : ''))
const active = computed(() => (scans.value ?? []).some((scan) => scan.status === 'pending' || scan.status === 'running'))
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
      </div>
      <div v-if="project" class="flex flex-wrap gap-2">
        <Button as-child variant="outline">
          <RouterLink :to="{ name: 'project-issues', params: { id: project.id } }" data-testid="project-issues">
            <ListFilterIcon aria-hidden="true" />
            {{ t('issues.openList') }}
          </RouterLink>
        </Button>
        <Button as-child variant="outline">
          <RouterLink :to="{ name: 'project-edit', params: { id: project.id } }">
            <PencilIcon aria-hidden="true" />
            {{ t('projects.detail.edit') }}
          </RouterLink>
        </Button>
        <Button variant="destructive" data-testid="delete-project" @click="deleteOpen = true">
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
      <section aria-labelledby="scan-form-heading">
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

      <section aria-labelledby="settings-heading" class="grid gap-3">
        <h2 id="settings-heading" class="text-lg font-semibold">{{ t('projects.form.settings') }}</h2>
        <dl class="grid gap-x-6 gap-y-3 text-sm sm:grid-cols-[max-content_1fr]">
          <dt class="text-muted-foreground">{{ t('projects.form.language') }}</dt>
          <dd :lang="project.defaultLanguage">{{ languageName }}</dd>
          <dt class="text-muted-foreground">{{ t('projects.detail.standard') }}</dt>
          <dd>WCAG {{ project.settings.wcagVersion }} {{ project.settings.wcagLevel }}</dd>
          <dt class="text-muted-foreground">{{ t('projects.form.viewports') }}</dt>
          <dd>{{ project.settings.viewports.map((v) => t(`projects.viewport.${v}`)).join(', ') }}</dd>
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
        </dl>
      </section>

      <section class="grid grid-cols-1 gap-3">
        <h2 id="project-scans-heading" class="text-lg font-semibold">{{ t('scans.list.heading') }}</h2>
        <p v-if="scans?.length === 0" class="text-muted-foreground">{{ t('projects.detail.noScans') }}</p>
        <ScanTable v-else-if="scans" :scans="scans" :label="t('scans.list.heading')" />
      </section>

      <DeleteProjectDialog v-model:open="deleteOpen" :project="project" @deleted="deleted" />
    </template>
  </div>
</template>
