<script setup lang="ts">
import { ArrowLeftIcon, SparklesIcon } from '@lucide/vue'
import { computed, reactive, ref, watch } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  ApiError,
  ConflictError,
  aiReviewKinds,
  type AiReviewFinding,
  type AiReviewKind,
  type AiReviewOverview,
  type AiReviewPlan,
} from '@/api'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { refreshAiStatus } from '@/composables/useAiStatus'
import { usePolling } from '@/composables/usePolling'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { useLocaleFormats } from '@/lib/localeFormats'
import { hasRole } from '@/session'

const { t, n, d, locale } = useLocaleFormats()
const route = useRoute()

const scanId = computed(() => String(route.params.id))

useDocumentTitle(() => t('aiReview.title'))

const data = ref<AiReviewOverview | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
const status = ref('')
const kindFilter = ref<'all' | AiReviewKind>('all')
const statusFilter = ref<'open' | 'all' | 'dismissed' | 'accepted'>('open')
const busy = reactive<Record<number, boolean>>({})
const imageFailed = reactive<Record<number, boolean>>({})

const canAct = computed(() => hasRole('member'))
const usable = computed(() => (data.value?.kinds ?? []).filter((k) => k.available && k.configured))
const running = computed(() => data.value?.runs.find((r) => r.status !== 'completed') ?? null)
const latest = computed(() => data.value?.runs[0] ?? null)
const findings = computed(() => data.value?.findings ?? [])
const shown = computed(() =>
  findings.value.filter(
    (f) => (kindFilter.value === 'all' || f.kind === kindFilter.value) && (statusFilter.value === 'all' || f.status === statusFilter.value),
  ),
)

let loadRequest = 0
let wasRunning = false

async function load(): Promise<void> {
  const current = ++loadRequest
  try {
    const loaded = await api.getAiReview(scanId.value)
    if (current !== loadRequest) return
    data.value = loaded
    error.value = null
    const active = loaded.runs.some((r) => r.status !== 'completed')
    if (wasRunning && !active) status.value = t('aiReview.done', loaded.findings.filter((f) => f.status === 'open').length)
    wasRunning = active
    for (const kind of aiReviewKinds) {
      if (chosen[kind] === undefined) chosen[kind] = loaded.kinds.some((k) => k.kind === kind && k.available && k.configured)
    }
  } catch (caught) {
    if (current === loadRequest) error.value = caught instanceof ApiError && caught.status === 404 ? 'notFound' : 'loadFailed'
  }
}

const { refreshNow } = usePolling(async () => {
  await load()
  return running.value ? 3000 : 60000
})

watch(scanId, () => {
  data.value = null
  void refreshNow()
})

// Starting a review: the person chooses the reviews and the pages, then a dialog shows how many requests it sends
// and where to, and for a site behind a sign-in asks for a separate confirmation, before anything is sent.
const chosen = reactive<Partial<Record<AiReviewKind, boolean>>>({})
const scope = ref<'all' | 'sample'>('all')
const auditId = ref<string>('')
const formError = ref('')
const askOpen = ref(false)
const plan = ref<AiReviewPlan | null>(null)
const planning = ref(false)
const confirmSignedIn = ref(false)
const askError = ref('')
const sending = ref(false)

const chosenKinds = computed(() => aiReviewKinds.filter((k) => chosen[k] && usable.value.some((u) => u.kind === k)))
const providers = computed(() =>
  [...new Set(usable.value.filter((k) => chosenKinds.value.includes(k.kind)).map((k) => `${k.provider} (${k.model})`))].join(', '),
)

function kindStatus(kind: AiReviewKind) {
  return data.value?.kinds.find((k) => k.kind === kind)
}

async function openPlan() {
  formError.value = ''
  if (chosenKinds.value.length === 0) {
    formError.value = t('aiReview.start.chooseKind')
    return
  }
  if (scope.value === 'sample' && !auditId.value) {
    formError.value = t('aiReview.start.chooseAudit')
    return
  }
  planning.value = true
  try {
    plan.value = await api.planAiReview(scanId.value, chosenKinds.value, scope.value === 'sample' ? auditId.value : null)
    confirmSignedIn.value = false
    askError.value = ''
    askOpen.value = true
  } catch (failure) {
    formError.value = commonErrorMessage(failure, t, 'aiReview.start.planFailed')
  } finally {
    planning.value = false
  }
}

async function start() {
  if (data.value?.signInRequired && !confirmSignedIn.value) {
    askError.value = t('aiReview.start.confirmRequired')
    return
  }
  sending.value = true
  askError.value = ''
  try {
    const started = await api.startAiReview(scanId.value, {
      kinds: chosenKinds.value,
      auditId: scope.value === 'sample' ? auditId.value : null,
      lang: locale.value,
      confirmSignedIn: confirmSignedIn.value,
    })
    askOpen.value = false
    status.value = t('aiReview.started', { pages: n(started.pages), requests: n(started.requests) })
    wasRunning = true
    await refreshNow()
  } catch (failure) {
    if (failure instanceof ConflictError) {
      if (failure.code === 'notConfigured') await refreshAiStatus()
      const known = ['notConfigured', 'signInConfirmationRequired', 'running', 'nothingToReview', 'reviewOff']
      askError.value = known.includes(failure.code ?? '')
        ? t(`aiReview.start.errors.${failure.code}`)
        : commonErrorMessage(failure, t, 'aiReview.start.failed')
    } else {
      askError.value = commonErrorMessage(failure, t, 'aiReview.start.failed')
    }
  } finally {
    sending.value = false
  }
}

function replace(updated: AiReviewFinding) {
  const list = data.value?.findings
  const index = list?.findIndex((f) => f.id === updated.id) ?? -1
  if (list && index >= 0) list[index] = updated
}

async function decide(finding: AiReviewFinding, decision: 'open' | 'dismissed') {
  busy[finding.id] = true
  try {
    replace(await api.decideAiReviewFinding(finding.id, decision))
    status.value = t(`aiReview.finding.${decision === 'open' ? 'reopened' : 'dismissed'}`)
  } catch (failure) {
    toast.error(commonErrorMessage(failure, t, 'aiReview.finding.failed'))
  } finally {
    busy[finding.id] = false
  }
}

// Recording a finding as an issue: a person confirms it is a problem and chooses its title, criterion and severity.
const criteriaByKind: Record<AiReviewKind, string[]> = {
  altText: ['1.1.1'],
  links: ['2.4.4', '2.4.9', '2.5.3'],
  headings: ['2.4.6', '3.3.2', '1.3.1'],
  plainLanguage: ['3.1.5', '3.1.3', '3.1.4'],
}
const recordOpen = ref(false)
const recording = ref<AiReviewFinding | null>(null)
const recordTitle = ref('')
const recordCriterion = ref('')
const recordImpact = ref('moderate')
const recordError = ref('')

function openRecord(finding: AiReviewFinding) {
  recording.value = finding
  recordTitle.value = finding.problem.slice(0, 300)
  recordCriterion.value = criteriaByKind[finding.kind][0]!
  recordImpact.value = 'moderate'
  recordError.value = ''
  recordOpen.value = true
}

async function record() {
  const finding = recording.value
  if (!finding) return
  if (!recordTitle.value.trim()) {
    recordError.value = t('aiReview.record.titleRequired')
    return
  }
  busy[finding.id] = true
  try {
    const result = await api.recordAiReviewFinding(finding.id, {
      title: recordTitle.value.trim(),
      criterion: recordCriterion.value,
      impact: recordImpact.value,
    })
    replace(result.finding)
    recordOpen.value = false
    status.value = t('aiReview.record.done')
  } catch (failure) {
    recordError.value = commonErrorMessage(failure, t, 'aiReview.record.failed')
  } finally {
    busy[finding.id] = false
  }
}

function pageLabel(url: string): string {
  try {
    const parsed = new URL(url)
    return parsed.pathname + parsed.search || url
  } catch {
    return url
  }
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'scan', params: { id: scanId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('aiReview.back') }}
    </RouterLink>

    <PageHeading>{{ t('aiReview.title') }}</PageHeading>

    <p class="text-muted-foreground max-w-3xl">{{ t('aiReview.intro') }}</p>

    <div role="status" class="sr-only" data-testid="review-status">{{ status }}</div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('aiReview.notFound') : t('aiReview.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!data && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="data">
      <Alert>
        <AlertTitle>{{ t('aiReview.suggestionsTitle') }}</AlertTitle>
        <AlertDescription>{{ t('aiReview.suggestions') }}</AlertDescription>
      </Alert>

      <Alert v-if="usable.length === 0" data-testid="review-disabled">
        <AlertDescription>{{ t('aiReview.disabled') }}</AlertDescription>
      </Alert>

      <section v-else-if="canAct" class="bg-card grid gap-4 rounded-lg border p-4" aria-labelledby="review-start-heading">
        <h2 id="review-start-heading" class="text-lg font-semibold">{{ t('aiReview.start.heading') }}</h2>
        <fieldset class="grid gap-2">
          <legend class="mb-1 text-sm font-medium">{{ t('aiReview.start.kinds') }}</legend>
          <div v-for="kind in aiReviewKinds" :key="kind" class="flex items-start gap-2">
            <input
              :id="`review-kind-${kind}`"
              v-model="chosen[kind]"
              type="checkbox"
              class="accent-primary mt-0.5 size-4"
              :disabled="!kindStatus(kind)?.available || !kindStatus(kind)?.configured"
              :aria-describedby="`review-kind-${kind}-hint`"
              :data-testid="`review-kind-${kind}`"
            />
            <div class="grid gap-0.5">
              <label :for="`review-kind-${kind}`" class="text-sm font-medium">{{ t(`aiReview.kind.${kind}`) }}</label>
              <p :id="`review-kind-${kind}-hint`" class="text-muted-foreground text-sm">
                {{
                  !kindStatus(kind)?.available
                    ? t('aiReview.start.off')
                    : !kindStatus(kind)?.configured
                      ? t(kind === 'altText' ? 'aiReview.start.noVisionModel' : 'aiReview.start.noModel')
                      : t(`aiReview.kindHint.${kind}`)
                }}
              </p>
            </div>
          </div>
        </fieldset>

        <fieldset class="grid gap-2">
          <legend class="mb-1 text-sm font-medium">{{ t('aiReview.start.pages') }}</legend>
          <div class="flex items-start gap-2">
            <input id="review-scope-all" v-model="scope" type="radio" value="all" class="accent-primary mt-0.5 size-4" />
            <label for="review-scope-all" class="text-sm">{{ t('aiReview.start.allPages', data.pages) }}</label>
          </div>
          <div class="flex items-start gap-2">
            <input
              id="review-scope-sample"
              v-model="scope"
              type="radio"
              value="sample"
              class="accent-primary mt-0.5 size-4"
              :disabled="data.audits.length === 0"
              data-testid="review-scope-sample"
            />
            <label for="review-scope-sample" class="text-sm">
              {{ data.audits.length === 0 ? t('aiReview.start.noSample') : t('aiReview.start.sample') }}
            </label>
          </div>
          <div v-if="scope === 'sample'" class="grid max-w-md gap-1 ps-6">
            <label for="review-audit" class="text-sm font-medium">{{ t('aiReview.start.audit') }}</label>
            <select
              id="review-audit"
              v-model="auditId"
              class="border-input bg-background focus-visible:ring-ring h-9 rounded-lg border px-2 text-sm focus-visible:ring-3 focus-visible:outline-hidden"
              data-testid="review-audit"
            >
              <option value="" disabled>{{ t('aiReview.start.chooseAudit') }}</option>
              <option v-for="audit in data.audits" :key="audit.id" :value="audit.id">
                {{ t('aiReview.start.auditOption', { name: audit.name, pages: n(audit.pages) }) }}
              </option>
            </select>
          </div>
        </fieldset>

        <p v-if="formError" class="text-destructive text-sm" role="alert" data-testid="review-form-error">{{ formError }}</p>
        <div>
          <Button type="button" :disabled="planning || !!running" data-testid="review-plan" @click="openPlan">
            <SparklesIcon aria-hidden="true" />
            {{ running ? t('aiReview.start.busy') : t('aiReview.start.continue') }}
          </Button>
        </div>
      </section>

      <section v-if="latest" class="grid gap-1 text-sm" aria-labelledby="review-run-heading" data-testid="review-run">
        <h2 id="review-run-heading" class="text-lg font-semibold">{{ t('aiReview.run.heading') }}</h2>
        <p>
          {{ t(`aiReview.run.status.${latest.status}`) }}
          {{ t('aiReview.run.counts', { pages: n(latest.pages), done: n(latest.pagesDone), failed: n(latest.pagesFailed) }) }}
        </p>
        <p>{{ t('aiReview.run.requests', { sent: n(latest.requestsSent), planned: n(latest.requestsPlanned) }) }}</p>
        <p class="text-muted-foreground">
          {{ t('aiReview.run.started', { date: d(new Date(latest.createdAt), { dateStyle: 'medium', timeStyle: 'short' }), kinds: latest.kinds.map((k) => t(`aiReview.kind.${k}`)).join(', ') }) }}
        </p>
      </section>

      <section class="grid gap-4" aria-labelledby="review-findings-heading">
        <h2 id="review-findings-heading" class="text-lg font-semibold">{{ t('aiReview.findings.heading') }}</h2>
        <div v-if="findings.length > 0" class="flex flex-wrap items-end gap-3">
          <div class="grid gap-1">
            <label for="review-kind-filter" class="text-sm font-medium">{{ t('aiReview.findings.kind') }}</label>
            <select
              id="review-kind-filter"
              v-model="kindFilter"
              class="border-input bg-background focus-visible:ring-ring h-9 rounded-lg border px-2 text-sm focus-visible:ring-3 focus-visible:outline-hidden"
            >
              <option value="all">{{ t('aiReview.findings.allKinds') }}</option>
              <option v-for="kind in aiReviewKinds" :key="kind" :value="kind">{{ t(`aiReview.kind.${kind}`) }}</option>
            </select>
          </div>
          <div class="grid gap-1">
            <label for="review-status-filter" class="text-sm font-medium">{{ t('aiReview.findings.status') }}</label>
            <select
              id="review-status-filter"
              v-model="statusFilter"
              class="border-input bg-background focus-visible:ring-ring h-9 rounded-lg border px-2 text-sm focus-visible:ring-3 focus-visible:outline-hidden"
              data-testid="review-status-filter"
            >
              <option v-for="value in ['open', 'accepted', 'dismissed', 'all']" :key="value" :value="value">
                {{ t(`aiReview.findings.filter.${value}`) }}
              </option>
            </select>
          </div>
        </div>
        <p v-if="findings.length === 0" data-testid="review-empty">{{ latest ? t('aiReview.findings.none') : t('aiReview.findings.notYet') }}</p>
        <p v-else class="text-sm">{{ t('aiReview.findings.count', { shown: shown.length, total: findings.length }) }}</p>

        <ul class="grid gap-4" data-testid="review-findings">
          <li v-for="(finding, index) in shown" :key="finding.id" class="bg-card grid gap-3 rounded-lg border p-4" data-testid="review-finding">
            <h3 class="text-base font-semibold wrap-anywhere">
              {{ t('aiReview.finding.heading', { number: index + 1, kind: t(`aiReview.kind.${finding.kind}`) }) }}
            </h3>
            <div class="flex flex-wrap items-center gap-2">
              <Badge variant="secondary">{{ t('aiReview.finding.aiSuggestion') }}</Badge>
              <Badge variant="outline">{{ t(`aiReview.confidence.${finding.confidence}`) }}</Badge>
              <Badge :variant="finding.status === 'accepted' ? 'default' : 'outline'">{{ t(`aiReview.finding.status.${finding.status}`) }}</Badge>
            </div>
            <dl class="grid gap-x-6 gap-y-1 text-sm sm:grid-cols-[max-content_1fr]">
              <dt class="text-muted-foreground">{{ t('aiReview.finding.page') }}</dt>
              <dd class="break-all">{{ pageLabel(finding.pageUrl) }}</dd>
              <template v-if="finding.selector">
                <dt class="text-muted-foreground">{{ t('aiReview.finding.selector') }}</dt>
                <dd><code class="break-all">{{ finding.selector }}</code></dd>
              </template>
              <dt class="text-muted-foreground">{{ t(`aiReview.excerpt.${finding.kind}`) }}</dt>
              <dd class="wrap-anywhere">{{ finding.excerpt }}</dd>
              <dt class="text-muted-foreground">{{ t('aiReview.finding.problem') }}</dt>
              <dd class="wrap-anywhere">{{ finding.problem }}</dd>
              <template v-if="finding.suggestion">
                <dt class="text-muted-foreground">{{ t('aiReview.finding.suggestion') }}</dt>
                <dd class="wrap-anywhere">{{ finding.suggestion }}</dd>
              </template>
            </dl>
            <img
              v-if="finding.hasImage && !imageFailed[finding.id]"
              :src="api.aiReviewImageUrl(finding.id)"
              :alt="t('aiReview.finding.imageAlt', { alt: finding.excerpt })"
              class="max-h-48 w-auto max-w-full justify-self-start border object-contain"
              @error="imageFailed[finding.id] = true"
            />
            <p class="text-muted-foreground text-xs">{{ t('aiReview.finding.writtenBy', { model: finding.model ?? '–' }) }}</p>

            <p v-if="finding.status === 'accepted' && finding.issueId">
              <RouterLink
                :to="{ name: 'issue', params: { issueId: finding.issueId } }"
                class="text-primary inline-flex min-h-6 items-center underline underline-offset-4"
                :data-testid="`review-issue-${index}`"
              >{{ t('aiReview.finding.openIssue') }}</RouterLink>
            </p>
            <div v-else-if="canAct" class="flex flex-wrap gap-2">
              <Button
                v-if="finding.status === 'open'"
                type="button"
                :disabled="busy[finding.id]"
                :data-testid="`review-record-${index}`"
                @click="openRecord(finding)"
              >
                {{ t('aiReview.finding.record') }}<span class="sr-only">: {{ finding.excerpt }}</span>
              </Button>
              <Button
                v-if="finding.status === 'open'"
                type="button"
                variant="outline"
                :disabled="busy[finding.id]"
                :data-testid="`review-dismiss-${index}`"
                @click="decide(finding, 'dismissed')"
              >
                {{ t('aiReview.finding.dismiss') }}<span class="sr-only">: {{ finding.excerpt }}</span>
              </Button>
              <Button
                v-else
                type="button"
                variant="outline"
                :disabled="busy[finding.id]"
                :data-testid="`review-reopen-${index}`"
                @click="decide(finding, 'open')"
              >
                {{ t('aiReview.finding.reopen') }}<span class="sr-only">: {{ finding.excerpt }}</span>
              </Button>
            </div>
          </li>
        </ul>
      </section>
    </template>

    <Dialog v-model:open="askOpen">
      <DialogContent class="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{{ t('aiReview.start.dialogTitle') }}</DialogTitle>
          <DialogDescription>{{ t('aiReview.start.dialogBody', { providers }) }}</DialogDescription>
        </DialogHeader>
        <dl v-if="plan" class="grid gap-x-6 gap-y-1 text-sm sm:grid-cols-[max-content_1fr]" data-testid="review-estimate">
          <dt class="text-muted-foreground">{{ t('aiReview.start.planPages') }}</dt>
          <dd>{{ n(plan.pages) }}</dd>
          <dt class="text-muted-foreground">{{ t('aiReview.start.planRequests') }}</dt>
          <dd data-testid="review-requests">{{ n(plan.requests) }}</dd>
          <template v-for="kind in chosenKinds" :key="kind">
            <dt class="text-muted-foreground ps-3">{{ t(`aiReview.kind.${kind}`) }}</dt>
            <dd>{{ n(plan.byKind[kind] ?? 0) }}</dd>
          </template>
          <dt class="text-muted-foreground">{{ t('aiReview.start.planTokens') }}</dt>
          <dd>{{ t('aiReview.start.tokensValue', { tokens: n(plan.estimatedInputTokens) }) }}</dd>
        </dl>
        <p class="text-muted-foreground text-sm">{{ t('aiReview.start.costHint') }}</p>
        <div v-if="data?.signInRequired" class="flex items-start gap-2">
          <input
            id="review-confirm-sign-in"
            v-model="confirmSignedIn"
            type="checkbox"
            class="accent-primary mt-0.5 size-4"
            data-testid="review-confirm-sign-in"
          />
          <label for="review-confirm-sign-in" class="text-sm">{{ t('aiReview.start.confirmSignIn') }}</label>
        </div>
        <Alert v-if="askError" variant="destructive" role="alert" data-testid="review-ask-error">
          <AlertDescription>{{ askError }}</AlertDescription>
        </Alert>
        <DialogFooter>
          <Button type="button" variant="outline" @click="askOpen = false">{{ t('common.cancel') }}</Button>
          <Button type="button" :disabled="sending || plan?.requests === 0" data-testid="review-start" @click="start">
            {{ sending ? t('aiReview.start.sending') : t('aiReview.start.confirm', plan?.requests ?? 0) }}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>

    <Dialog v-model:open="recordOpen">
      <DialogContent class="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{{ t('aiReview.record.title') }}</DialogTitle>
          <DialogDescription>{{ t('aiReview.record.body') }}</DialogDescription>
        </DialogHeader>
        <div class="grid gap-3">
          <div class="grid gap-1">
            <label for="record-title" class="text-sm font-medium">{{ t('aiReview.record.issueTitle') }}</label>
            <input
              id="record-title"
              v-model="recordTitle"
              maxlength="300"
              class="border-input bg-background focus-visible:ring-ring h-9 rounded-lg border px-2 text-sm focus-visible:ring-3 focus-visible:outline-hidden"
              data-testid="record-title"
            />
          </div>
          <div class="grid gap-1">
            <label for="record-criterion" class="text-sm font-medium">{{ t('aiReview.record.criterion') }}</label>
            <select
              id="record-criterion"
              v-model="recordCriterion"
              class="border-input bg-background focus-visible:ring-ring h-9 rounded-lg border px-2 text-sm focus-visible:ring-3 focus-visible:outline-hidden"
            >
              <option v-for="criterion in recording ? criteriaByKind[recording.kind] : []" :key="criterion" :value="criterion">
                {{ criterion }}
              </option>
            </select>
          </div>
          <div class="grid gap-1">
            <label for="record-impact" class="text-sm font-medium">{{ t('aiReview.record.impact') }}</label>
            <select
              id="record-impact"
              v-model="recordImpact"
              class="border-input bg-background focus-visible:ring-ring h-9 rounded-lg border px-2 text-sm focus-visible:ring-3 focus-visible:outline-hidden"
            >
              <option v-for="impact in ['critical', 'serious', 'moderate', 'minor']" :key="impact" :value="impact">
                {{ t(`aiReview.impact.${impact}`) }}
              </option>
            </select>
          </div>
        </div>
        <Alert v-if="recordError" variant="destructive" role="alert" data-testid="record-error">
          <AlertDescription>{{ recordError }}</AlertDescription>
        </Alert>
        <DialogFooter>
          <Button type="button" variant="outline" @click="recordOpen = false">{{ t('common.cancel') }}</Button>
          <Button type="button" :disabled="recording ? busy[recording.id] : true" data-testid="record-confirm" @click="record">
            {{ t('aiReview.record.confirm') }}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  </div>
</template>
