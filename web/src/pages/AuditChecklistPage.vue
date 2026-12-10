<script setup lang="ts">
import { ArrowLeftIcon, LockIcon } from '@lucide/vue'
import { computed, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { useRoute } from 'vue-router'
import { toast } from 'vue-sonner'
import { api, auditOutcomes, NotFoundError, UnauthorizedError, type Audit, type AuditChecklist, type AuditOutcome, type ChecklistItem } from '@/api'
import AuditItemTitle from '@/components/audits/AuditItemTitle.vue'
import AuditOutcomeBadge from '@/components/audits/AuditOutcomeBadge.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { selectClass } from '@/lib/audits'
import { isManualClause } from '@/lib/en301549'
import { isRgaaKey, rgaaWcag } from '@/lib/rgaa'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'

/** The checklist of an audit: every success criterion of its standard with its result, and locking it once done. */
const { t, d, locale } = useLocaleFormats()
const route = useRoute()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const audit = ref<Audit | null>(null)
const checklist = ref<AuditChecklist | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
useDocumentTitle(() => (audit.value ? t('checklist.documentTitle', { name: audit.value.name }) : undefined))

type Filter = 'all' | AuditOutcome | 'suggested'
const filter = ref<Filter>('all')
const filters: Filter[] = ['all', ...auditOutcomes, 'suggested']

const shown = computed(() =>
  (checklist.value?.criteria ?? []).filter((item) =>
    filter.value === 'all' ? true : filter.value === 'suggested' ? item.suggested !== null : item.outcome === filter.value,
  ),
)
const counts = computed(() => {
  const result: Record<AuditOutcome, number> = { notChecked: 0, pass: 0, fail: 0, notApplicable: 0 }
  for (const item of checklist.value?.criteria ?? []) {
    result[item.outcome]++
  }
  return result
})

const confirmOpen = ref(false)
const locking = ref(false)
const lockError = ref('')

let request = 0

async function load() {
  const current = ++request
  try {
    const [loadedAudit, loadedChecklist] = await Promise.all([
      api.getAudit(projectId.value, auditId.value),
      api.getChecklist(projectId.value, auditId.value, locale.value),
    ])
    if (current === request) {
      audit.value = loadedAudit
      checklist.value = loadedChecklist
      error.value = null
    }
  } catch (failure) {
    if (current !== request) {
      return
    }
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
      audit.value = null
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch([projectId, auditId, locale], load, { immediate: true })

async function lock() {
  lockError.value = ''
  locking.value = true
  try {
    audit.value = await api.lockAudit(projectId.value, auditId.value)
    confirmOpen.value = false
    await load()
    toast.success(t('checklist.lock.done'))
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      lockError.value = commonErrorMessage(failure, t, 'checklist.lock.failed')
    }
  } finally {
    locking.value = false
  }
}

function dateTime(value: string) {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}

function findings(item: ChecklistItem) {
  if (item.automated.violations === 0 && item.automated.needsReview === 0) {
    return t('checklist.item.noFindings')
  }
  return t('checklist.item.findings', {
    failures: t('checklist.item.failures', item.automated.violations),
    review: t('checklist.item.toReview', item.automated.needsReview),
  })
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('checklist.backToAudit') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>
        {{ t('checklist.title') }}<template v-if="audit">: {{ audit.name }}</template>
      </PageHeading>
      <p v-if="checklist" class="text-muted-foreground text-sm">
        WCAG {{ checklist.wcagVersion }} {{ checklist.wcagLevel }} · {{ t('checklist.pages', checklist.pageCount) }}
      </p>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('audits.notFound') : t('checklist.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!checklist && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="checklist && audit">
      <section aria-labelledby="checklist-progress-heading" class="grid max-w-3xl gap-3">
        <h2 id="checklist-progress-heading" class="text-lg font-semibold">{{ t('checklist.progress.heading') }}</h2>
        <label for="checklist-progress" class="text-sm" data-testid="checklist-progress-text">
          {{ t('checklist.progress.text', { checked: checklist.checked, total: checklist.total }) }}
        </label>
        <progress
          id="checklist-progress"
          class="checklist-progress h-3 w-full"
          :value="checklist.checked"
          :max="checklist.total"
        >
          {{ checklist.checked }} / {{ checklist.total }}
        </progress>
        <ul class="flex flex-wrap gap-x-5 gap-y-1 text-sm" data-testid="checklist-counts">
          <li v-for="outcome in auditOutcomes" :key="outcome">{{ t(`checklist.outcome.${outcome}`) }}: {{ counts[outcome] }}</li>
        </ul>
        <p class="text-muted-foreground text-sm" data-testid="checklist-scan">
          <template v-if="checklist.scanId && checklist.scanCreatedAt">
            {{ t('checklist.scan', { date: dateTime(checklist.scanCreatedAt) }) }}
            <RouterLink :to="{ name: 'scan', params: { id: checklist.scanId } }" class="text-primary underline underline-offset-4">
              {{ t('checklist.openScan') }}
            </RouterLink>
          </template>
          <template v-else>{{ t('checklist.noScan') }}</template>
        </p>
        <p class="text-sm">
          <RouterLink
            :to="{ name: 'audit-results', params: { id: projectId, auditId } }"
            class="text-primary underline underline-offset-4"
            data-testid="checklist-results-link"
          >
            {{ t('auditResults.open') }}
          </RouterLink>
        </p>
        <p class="text-sm">
          <RouterLink
            :to="{ name: 'audit-guided', params: { id: projectId, auditId } }"
            class="text-primary underline underline-offset-4"
            data-testid="checklist-guided-link"
          >
            {{ t('guided.open') }}
          </RouterLink>
        </p>
        <p v-if="checklist.pageCount === 0 && !checklist.lockedAt" class="text-sm" data-testid="checklist-no-sample">
          {{ t('checklist.noSample') }}
        </p>
      </section>

      <section aria-labelledby="checklist-lock-heading" class="grid max-w-3xl gap-3" data-testid="checklist-lock">
        <h2 id="checklist-lock-heading" class="text-lg font-semibold">{{ t('checklist.lock.heading') }}</h2>
        <p v-if="checklist.lockedAt" class="flex items-start gap-2 text-sm" data-testid="checklist-locked">
          <LockIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          <span>
            {{
              checklist.lockedBy
                ? t('checklist.lock.locked', { date: dateTime(checklist.lockedAt), user: checklist.lockedBy })
                : t('checklist.lock.lockedNoUser', { date: dateTime(checklist.lockedAt) })
            }}
          </span>
        </p>
        <template v-else>
          <p class="text-sm">{{ t('checklist.lock.intro') }}</p>
          <p v-if="checklist.checked < checklist.total" class="text-sm font-medium" data-testid="checklist-lock-open">
            {{ t('checklist.lock.openCriteria', checklist.total - checklist.checked) }}
          </p>
          <Alert v-if="lockError" variant="destructive" role="alert">
            <AlertDescription>{{ lockError }}</AlertDescription>
          </Alert>
          <Button variant="outline" class="w-full sm:w-fit" data-testid="checklist-lock-open-dialog" @click="confirmOpen = true">
            <LockIcon aria-hidden="true" />
            {{ t('checklist.lock.button') }}
          </Button>
        </template>
      </section>

      <section aria-labelledby="checklist-list-heading" class="grid gap-3">
        <h2 id="checklist-list-heading" class="text-lg font-semibold">{{ t('checklist.list.heading') }}</h2>
        <div class="grid max-w-xs gap-1">
          <label for="checklist-filter" class="text-sm font-medium">{{ t('checklist.list.filter') }}</label>
          <select id="checklist-filter" v-model="filter" :class="selectClass" data-testid="checklist-filter">
            <option v-for="value in filters" :key="value" :value="value">{{ t(`checklist.list.filters.${value}`) }}</option>
          </select>
        </div>
        <p role="status" class="text-muted-foreground text-sm" data-testid="checklist-shown">
          {{ t('checklist.list.shown', { shown: shown.length, total: checklist.total }) }}
        </p>
        <ul class="grid gap-3" aria-labelledby="checklist-list-heading" data-testid="checklist-items">
          <li
            v-for="item in shown"
            :key="item.number"
            class="bg-card text-card-foreground grid gap-2 rounded-xl border p-4 sm:grid-cols-[minmax(0,1fr)_auto] sm:items-start"
            data-testid="checklist-item"
          >
            <div class="grid min-w-0 gap-1">
              <h3 class="font-medium wrap-anywhere">
                <RouterLink
                  :to="{ name: 'audit-criterion', params: { id: projectId, auditId, criterion: item.number } }"
                  class="text-primary underline underline-offset-4"
                >
                  <AuditItemTitle :item="item" />
                </RouterLink>
              </h3>
              <p class="text-muted-foreground text-sm">
                {{
                  isRgaaKey(item.number)
                    ? t('rgaa.wcag', { criteria: rgaaWcag(item.number) })
                    : isManualClause(item)
                      ? t('en301549.manualClause')
                      : t('checklist.item.level', { level: item.level })
                }}
                ·
                {{ t(`checklist.automation.${item.automation}`) }}
              </p>
              <p class="text-sm">{{ findings(item) }}</p>
              <p class="text-sm">
                {{ t('checklist.item.pages', { checked: item.pagesChecked, total: checklist.pageCount }) }}
                <template v-if="item.evidenceCount > 0"> · {{ t('checklist.item.evidence', item.evidenceCount) }}</template>
              </p>
              <p v-if="item.updatedAt" class="text-muted-foreground text-xs">
                {{ t('checklist.item.updated', { date: dateTime(item.updatedAt), user: item.updatedBy ?? t('checklist.unknownUser') }) }}
              </p>
            </div>
            <div class="flex flex-wrap gap-2 sm:justify-end">
              <AuditOutcomeBadge :outcome="item.outcome" />
              <span
                v-if="item.suggested"
                class="border-destructive text-destructive inline-flex items-center rounded-md border px-2 py-0.5 text-xs font-medium"
                data-testid="checklist-suggested"
              >
                {{ t('checklist.item.suggested', { outcome: t(`checklist.outcome.${item.suggested}`) }) }}
              </span>
            </div>
          </li>
        </ul>
      </section>

      <Dialog v-model:open="confirmOpen">
        <DialogContent class="sm:max-w-md" role="alertdialog" data-testid="checklist-lock-confirm">
          <DialogHeader>
            <DialogTitle>{{ t('checklist.lock.confirmTitle') }}</DialogTitle>
            <DialogDescription>{{ t('checklist.lock.confirmBody') }}</DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button type="button" variant="outline" data-testid="checklist-lock-cancel" @click="confirmOpen = false">{{ t('common.cancel') }}</Button>
            <Button type="button" :disabled="locking" data-testid="checklist-lock-apply" @click="lock">
              {{ locking ? t('checklist.lock.locking') : t('checklist.lock.apply') }}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </template>
  </div>
</template>

<style scoped>
.checklist-progress {
  appearance: none;
  border: 1px solid currentColor;
  border-radius: 9999px;
  overflow: hidden;
  background-color: var(--muted);
}

.checklist-progress::-webkit-progress-bar {
  background-color: var(--muted);
}

.checklist-progress::-webkit-progress-value {
  background-color: var(--primary);
}

.checklist-progress::-moz-progress-bar {
  background-color: var(--primary);
}
</style>
