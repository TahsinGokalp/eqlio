<script setup lang="ts">
import { ChevronLeftIcon, ChevronRightIcon, DownloadIcon } from '@lucide/vue'
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { toast } from 'vue-sonner'
import {
  api,
  auditLogKindGroups,
  UnauthorizedError,
  ValidationError,
  type AuditLogEntry,
  type AuditLogFilter,
  type AuditLogPage,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { auditLogText, changedFields } from '@/lib/auditLog'
import { commonErrorMessage } from '@/lib/errors'

const { t, d, n } = useLocaleFormats()

const MIN_DAYS = 30
const MAX_DAYS = 3650

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'

// Filters, as chosen in the form.
const actor = ref('')
const kind = ref('')
const fromDate = ref('')
const toDate = ref('')
const page = ref(1)

const actors = ref<string[]>([])
const log = ref<AuditLogPage | null>(null)
const loadState = ref<'loading' | 'ready' | 'loadFailed'>('loading')

/** A date from a date field as the start of that day in the browser's time zone. */
function startOfDay(value: string, addDays = 0): string | undefined {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return undefined
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year!, month! - 1, day! + addDays).toISOString()
}

const filter = computed<AuditLogFilter>(() => ({
  actor: actor.value || undefined,
  kind: kind.value || undefined,
  from: startOfDay(fromDate.value),
  // The end date counts as a whole day.
  to: startOfDay(toDate.value, 1),
}))

const pageCount = computed(() => (log.value ? Math.max(1, Math.ceil(log.value.total / log.value.pageSize)) : 1))

let loadRequest = 0

async function load() {
  const current = ++loadRequest
  try {
    const loaded = await api.getAuditLog(filter.value, page.value)
    if (current !== loadRequest) return
    log.value = loaded
    loadState.value = 'ready'
  } catch (failure) {
    if (current === loadRequest && !(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

watch(filter, () => {
  page.value = 1
  void load()
})

const listHeading = ref<HTMLElement | null>(null)

async function goTo(next: number) {
  page.value = next
  await load()
  await nextTick()
  // The list starts again at the top; move there so keyboard and screen reader users follow.
  listHeading.value?.focus()
}

function formatDate(value: string): string {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'medium' })
}

function actorText(entry: AuditLogEntry): string {
  if (!entry.actorEmail) return t('auditLog.entry.noActor')
  return entry.actorTokenName
    ? t('auditLog.entry.actorWithToken', { email: entry.actorEmail, token: entry.actorTokenName })
    : entry.actorEmail
}

function recordText(entry: AuditLogEntry): string | null {
  if (!entry.recordType) return null
  const type = t(`auditLog.recordTypes.${entry.recordType}`)
  return entry.recordId ? t('auditLog.entry.recordWithId', { type, id: entry.recordId }) : type
}

// Settings.
const keepDays = ref('')
const storeIp = ref<string[]>([])
const keepDaysError = ref('')
const settingsError = ref('')
const saving = ref(false)
const settingsLoaded = ref(false)

async function loadSettings() {
  try {
    const settings = await api.getAuditLogSettings()
    keepDays.value = String(settings.keepDays)
    storeIp.value = settings.storeIpAddresses ? ['store'] : []
    settingsLoaded.value = true
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      settingsError.value = t('auditLog.settings.loadFailed')
    }
  }
}

async function saveSettings() {
  settingsError.value = ''
  const value = keepDays.value.trim()
  const days = /^\d+$/.test(value) ? Number(value) : NaN
  if (!(days >= MIN_DAYS && days <= MAX_DAYS)) {
    keepDaysError.value = t('auditLog.settings.keepDaysInvalid', { min: n(MIN_DAYS), max: n(MAX_DAYS) })
    await nextTick()
    document.getElementById('audit-log-keep-days')?.focus()
    return
  }
  keepDaysError.value = ''
  saving.value = true
  try {
    const saved = await api.updateAuditLogSettings({ keepDays: days, storeIpAddresses: storeIp.value.includes('store') })
    keepDays.value = String(saved.keepDays)
    storeIp.value = saved.storeIpAddresses ? ['store'] : []
    toast.success(t('auditLog.settings.saved'))
    await load()
  } catch (failure) {
    if (failure instanceof ValidationError && failure.has('keepDays')) {
      keepDaysError.value = t('auditLog.settings.keepDaysInvalid', { min: n(MIN_DAYS), max: n(MAX_DAYS) })
    } else {
      settingsError.value = commonErrorMessage(failure, t, 'auditLog.settings.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

onMounted(async () => {
  await Promise.all([
    load(),
    loadSettings(),
    api.getAuditLogActors().then(
      (list) => (actors.value = list),
      () => (actors.value = []),
    ),
  ])
})
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeading>{{ t('auditLog.title') }}</PageHeading>
    <p class="text-muted-foreground max-w-3xl">{{ t('auditLog.intro') }}</p>

    <section aria-labelledby="audit-log-filters-heading">
      <Card>
        <CardHeader>
          <CardTitle id="audit-log-filters-heading" as="h2" class="text-lg font-semibold">{{ t('auditLog.filters.title') }}</CardTitle>
        </CardHeader>
        <CardContent>
          <form class="grid gap-4 sm:grid-cols-2 lg:grid-cols-4" data-testid="audit-log-filters" @submit.prevent>
            <FormField id="audit-log-actor" v-slot="field" :label="t('auditLog.filters.actor')">
              <select v-bind="field" v-model="actor" :class="selectClass" data-testid="audit-log-actor">
                <option value="">{{ t('auditLog.filters.anyone') }}</option>
                <option v-for="email in actors" :key="email" :value="email">{{ email }}</option>
              </select>
            </FormField>
            <FormField id="audit-log-kind" v-slot="field" :label="t('auditLog.filters.kind')">
              <select v-bind="field" v-model="kind" :class="selectClass" data-testid="audit-log-kind">
                <option value="">{{ t('auditLog.filters.anyKind') }}</option>
                <optgroup v-for="group in auditLogKindGroups" :key="group.area" :label="t(`auditLog.areas.${group.area}`)">
                  <option :value="group.kinds.join(',')">{{ t('auditLog.filters.wholeArea', { area: t(`auditLog.areas.${group.area}`) }) }}</option>
                  <option v-for="option in group.kinds" :key="option" :value="option">{{ t(`auditLog.kinds.${option}`) }}</option>
                </optgroup>
              </select>
            </FormField>
            <FormField id="audit-log-from" v-slot="field" :label="t('auditLog.filters.from')">
              <Input v-bind="field" v-model="fromDate" type="date" class="h-9" data-testid="audit-log-from" />
            </FormField>
            <FormField id="audit-log-to" v-slot="field" :label="t('auditLog.filters.to')">
              <Input v-bind="field" v-model="toDate" type="date" class="h-9" data-testid="audit-log-to" />
            </FormField>
          </form>
        </CardContent>
      </Card>
    </section>

    <section aria-labelledby="audit-log-entries-heading" class="grid gap-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <h2 id="audit-log-entries-heading" ref="listHeading" tabindex="-1" class="text-lg font-semibold outline-hidden focus-visible:ring-ring focus-visible:ring-2">
          {{ t('auditLog.entries') }}
        </h2>
        <Button as-child variant="outline" class="h-auto min-h-9 max-w-full py-1.5 text-left whitespace-normal">
          <a :href="api.auditLogCsvUrl(filter)" data-testid="audit-log-csv" download>
            <DownloadIcon aria-hidden="true" />
            {{ t('auditLog.download') }}
          </a>
        </Button>
      </div>

      <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
      <Alert v-else-if="loadState === 'loadFailed'" variant="destructive">
        <AlertDescription>{{ t('auditLog.loadFailed') }}</AlertDescription>
      </Alert>
      <template v-else-if="log">
        <p class="text-sm" role="status" data-testid="audit-log-count">
          {{ log.total === 0 ? t('auditLog.empty') : t('auditLog.count', { count: n(log.total) }, log.total) }}
        </p>

        <ul class="grid gap-3" data-testid="audit-log-list">
          <li v-for="entry in log.items" :key="entry.id" class="bg-card grid gap-2 rounded-lg border p-4" data-testid="audit-log-entry">
            <h3 class="text-base font-semibold wrap-anywhere">{{ auditLogText(entry, t) }}</h3>
            <dl class="grid gap-x-6 gap-y-1 text-sm sm:grid-cols-[max-content_1fr]">
              <dt class="text-muted-foreground">{{ t('auditLog.entry.at') }}</dt>
              <dd><time :datetime="entry.at">{{ formatDate(entry.at) }}</time></dd>
              <dt class="text-muted-foreground">{{ t('auditLog.entry.actor') }}</dt>
              <dd class="break-all">{{ actorText(entry) }}</dd>
              <template v-if="entry.projectId">
                <dt class="text-muted-foreground">{{ t('auditLog.entry.project') }}</dt>
                <dd class="wrap-anywhere">{{ entry.projectName ?? t('auditLog.entry.projectGone') }}</dd>
              </template>
              <template v-if="recordText(entry)">
                <dt class="text-muted-foreground">{{ t('auditLog.entry.record') }}</dt>
                <dd class="break-all">{{ recordText(entry) }}</dd>
              </template>
              <dt class="text-muted-foreground">{{ t('auditLog.entry.ipAddress') }}</dt>
              <dd class="break-all">{{ entry.ipAddress ?? t('auditLog.entry.noIpAddress') }}</dd>
            </dl>
            <details v-if="changedFields(entry).length > 0" class="text-sm" data-testid="audit-log-changes">
              <summary class="text-primary w-fit cursor-pointer underline underline-offset-4 focus-visible:ring-ring rounded-sm outline-hidden focus-visible:ring-2">
                {{ t('auditLog.entry.changes', { count: n(changedFields(entry).length) }, changedFields(entry).length) }}
              </summary>
              <ul class="mt-2 grid gap-2">
                <li v-for="change in changedFields(entry)" :key="change.field" class="grid gap-0.5 border-l-2 pl-3">
                  <span class="font-medium break-all">{{ change.field }}</span>
                  <span class="wrap-anywhere">{{ t('auditLog.entry.before', { value: change.before ?? t('auditLog.entry.none') }) }}</span>
                  <span class="wrap-anywhere">{{ t('auditLog.entry.after', { value: change.after ?? t('auditLog.entry.none') }) }}</span>
                </li>
              </ul>
            </details>
          </li>
        </ul>

        <nav v-if="pageCount > 1" :aria-label="t('auditLog.pages')" class="flex flex-wrap items-center gap-3">
          <Button type="button" variant="outline" :disabled="page <= 1" data-testid="audit-log-previous" @click="goTo(page - 1)">
            <ChevronLeftIcon aria-hidden="true" />
            {{ t('auditLog.previous') }}
          </Button>
          <span class="text-sm">{{ t('auditLog.pageOf', { page: n(page), pages: n(pageCount) }) }}</span>
          <Button type="button" variant="outline" :disabled="page >= pageCount" data-testid="audit-log-next" @click="goTo(page + 1)">
            {{ t('auditLog.next') }}
            <ChevronRightIcon aria-hidden="true" />
          </Button>
        </nav>
      </template>
    </section>

    <section aria-labelledby="audit-log-settings-heading">
      <Card>
        <CardHeader>
          <CardTitle id="audit-log-settings-heading" as="h2" class="text-lg font-semibold">{{ t('auditLog.settings.title') }}</CardTitle>
          <CardDescription>{{ t('auditLog.settings.hint') }}</CardDescription>
        </CardHeader>
        <CardContent>
          <Alert v-if="settingsError" variant="destructive" role="alert" class="mb-4">
            <AlertDescription>{{ settingsError }}</AlertDescription>
          </Alert>
          <form v-if="settingsLoaded" class="grid max-w-xl gap-4" novalidate data-testid="audit-log-settings" @submit.prevent="saveSettings">
            <FormField
              id="audit-log-keep-days"
              v-slot="field"
              :label="t('auditLog.settings.keepDays')"
              :hint="t('auditLog.settings.keepDaysHint', { min: n(MIN_DAYS), max: n(MAX_DAYS) })"
              :error="keepDaysError"
            >
              <Input v-bind="field" v-model="keepDays" inputmode="numeric" autocomplete="off" class="h-9 max-w-40" />
            </FormField>
            <ChoiceGroup
              id="audit-log-store-ip"
              v-model="storeIp"
              type="checkbox"
              :legend="t('auditLog.settings.ipLegend')"
              :hint="t('auditLog.settings.ipHint')"
              :options="[{ value: 'store', label: t('auditLog.settings.storeIp') }]"
            />
            <div>
              <Button type="submit" :disabled="saving" data-testid="audit-log-save">
                {{ saving ? t('auditLog.settings.saving') : t('auditLog.settings.save') }}
              </Button>
            </div>
          </form>
        </CardContent>
      </Card>
    </section>
  </div>
</template>
