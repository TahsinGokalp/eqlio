<script setup lang="ts">
import { ArrowLeftIcon, ArrowRightIcon, CheckIcon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  NotFoundError,
  UnauthorizedError,
  type Audit,
  type GuidedAnswer,
  type GuidedTestState,
  type InventoryField,
  type InventoryHeading,
  type InventoryImage,
  type InventoryMedia,
} from '@/api'
import AuditOutcomeBadge from '@/components/audits/AuditOutcomeBadge.vue'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import Textarea from '@/components/form/Textarea.vue'
import InventoryItem from '@/components/guided/InventoryItem.vue'
import InventoryView from '@/components/guided/InventoryView.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Table } from '@/components/ui/table'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'
import { findGuidedTest, type GuidedStepDefinition } from '@/lib/guided'

/**
 * One guided test on one sample page, a step at a time: what to do, what to expect, the scanned page's items to
 * judge, and an answer saved at once. The results step records what the answers add up to in the checklist.
 */
const { t, d, locale } = useLocaleFormats()
const route = useRoute()
const router = useRouter()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const testId = computed(() => String(route.params.test))
const pageUrl = computed(() => (typeof route.query.page === 'string' ? route.query.page : ''))
const definition = computed(() => findGuidedTest(testId.value))
const testName = computed(() => (definition.value ? t(`guided.tests.${testId.value}.name`) : ''))

const audit = ref<Audit | null>(null)
const state = ref<GuidedTestState | null>(null)
const error = ref<'notFound' | 'loadFailed' | null>(null)
useDocumentTitle(() =>
  audit.value && definition.value ? t('guided.testDocumentTitle', { test: testName.value, name: audit.value.name }) : undefined,
)

const locked = computed(() => Boolean(state.value?.lockedAt))
const summaryId = 'summary'

/** The step shown: the one in the address, else the first one not answered yet, else the results. */
const currentId = computed(() => {
  const asked = typeof route.query.step === 'string' ? route.query.step : null
  if (asked === summaryId || definition.value?.steps.some((s) => s.id === asked)) return asked!
  return state.value?.nextStep ?? summaryId
})
const currentIndex = computed(() => definition.value?.steps.findIndex((s) => s.id === currentId.value) ?? -1)
const current = computed<GuidedStepDefinition | null>(() => definition.value?.steps[currentIndex.value] ?? null)
const currentState = computed(() => state.value?.steps.find((s) => s.id === currentId.value) ?? null)
const stepKey = (step: string, key: string) => `guided.tests.${testId.value}.steps.${step}.${key}`

const answer = ref('')
const note = ref('')
const answerError = ref('')
const saving = ref(false)
const saveError = ref('')
const stepHeading = ref<HTMLElement | null>(null)

let request = 0

async function load() {
  if (!definition.value) {
    error.value = 'notFound'
    return
  }
  const current = ++request
  try {
    const [loadedAudit, loadedState] = await Promise.all([
      api.getAudit(projectId.value, auditId.value),
      api.getGuidedTest(projectId.value, auditId.value, testId.value, pageUrl.value, locale.value),
    ])
    if (current === request) {
      audit.value = loadedAudit
      state.value = loadedState
      error.value = null
      resetForm()
    }
  } catch (failure) {
    if (current !== request) {
      return
    }
    if (failure instanceof NotFoundError) {
      error.value = 'notFound'
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = 'loadFailed'
    }
  }
}

watch([projectId, auditId, testId, pageUrl, locale], load, { immediate: true })

function resetForm() {
  answer.value = currentState.value?.answer ?? ''
  note.value = currentState.value?.note ?? ''
  answerError.value = ''
  saveError.value = ''
}

// Moving to another step puts focus on its heading, as moving to another page does.
watch(currentId, async (_, previous) => {
  resetForm()
  if (previous !== undefined && state.value) {
    await nextTick()
    stepHeading.value?.focus()
  }
})

function goTo(step: string) {
  void router.push({ query: { ...route.query, step } })
}

/** The next step not answered yet after the one at `from`, else any not answered yet, else the results. */
function nextOpen(from: number): string {
  const steps = definition.value?.steps ?? []
  const statuses = new Map(state.value?.steps.map((s) => [s.id, s.status]))
  const after = steps.slice(from + 1).find((s) => statuses.get(s.id) === 'open')
  return after?.id ?? steps.find((s) => statuses.get(s.id) === 'open')?.id ?? summaryId
}

const answerOptions = computed(() => {
  const values: GuidedAnswer[] = current.value?.kind === 'precondition' ? ['yes', 'no'] : ['yes', 'no', 'notApplicable']
  return values.map((value) => ({ value, label: t(`guided.answer.${value}`) }))
})

async function send(body: { step: string; item?: string; answer: GuidedAnswer | null; note?: string }) {
  state.value = await api.answerGuidedTest(
    projectId.value,
    auditId.value,
    testId.value,
    { pageUrl: pageUrl.value, ...body },
    locale.value,
  )
}

async function save() {
  if (!current.value || locked.value) return
  answerError.value = ''
  saveError.value = ''
  const listed = Boolean(current.value.list)
  if (!answer.value && !(listed && currentState.value && currentState.value.status !== 'open')) {
    answerError.value = t('guided.step.chooseAnswer')
    await nextTick()
    document.getElementById('guided-answer')?.focus()
    return
  }

  // Taken before saving: without a step in the address, the step shown follows the answers.
  const from = currentIndex.value
  saving.value = true
  try {
    if (answer.value || note.value !== (currentState.value?.note ?? '')) {
      await send({ step: current.value.id, answer: (answer.value || null) as GuidedAnswer | null, note: note.value })
    }
    toast.success(t('guided.step.saved'))
    goTo(nextOpen(from))
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      saveError.value = commonErrorMessage(failure, t, 'guided.step.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

async function clearAnswer() {
  if (!current.value) return
  saveError.value = ''
  try {
    await send({ step: current.value.id, answer: null })
    resetForm()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      saveError.value = commonErrorMessage(failure, t, 'guided.step.saveFailed')
    }
  }
}

// Items of a listed step are judged one by one and each answer is saved at once.
type Item = InventoryImage | InventoryHeading | InventoryField | InventoryMedia
const items = computed<Item[]>(() => {
  const inventory = state.value?.inventory?.data
  switch (current.value?.list) {
    case 'images':
      return inventory?.images ?? []
    case 'headings':
      return inventory?.headings ?? []
    case 'fields':
      return inventory?.fields ?? []
    case 'media':
      return inventory?.media ?? []
    default:
      return []
  }
})
const itemsTruncated = computed(() => {
  const inventory = state.value?.inventory?.data
  if (!inventory || !current.value?.list) return false
  return {
    images: inventory.imagesTruncated,
    headings: inventory.headingsTruncated,
    fields: inventory.fieldsTruncated,
    media: inventory.mediaTruncated,
  }[current.value.list]
})

function itemAnswer(selector: string) {
  return currentState.value?.items.find((i) => i.item === selector)?.answer ?? ''
}

const itemError = ref('')

async function answerItem(selector: string, value: GuidedAnswer) {
  if (!current.value || locked.value) return
  itemError.value = ''
  try {
    await send({ step: current.value.id, item: selector, answer: value })
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      itemError.value = commonErrorMessage(failure, t, 'guided.step.saveFailed')
    }
  }
}

function criteriaText(step: GuidedStepDefinition) {
  return [...step.criteria, ...step.partial.map((number) => t('guided.step.partly', { number }))].join(', ')
}

// Results
const applying = ref(false)
const applyMessage = ref('')
const applyError = ref('')

async function apply() {
  applyMessage.value = ''
  applyError.value = ''
  applying.value = true
  try {
    const result = await api.applyGuidedTest(projectId.value, auditId.value, testId.value, pageUrl.value, locale.value)
    state.value = result.test
    applyMessage.value = result.applied.length > 0 ? t('guided.summary.applied', result.applied.length) : t('guided.summary.nothing')
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      applyError.value = commonErrorMessage(failure, t, 'guided.summary.applyFailed')
    }
  } finally {
    applying.value = false
  }
}

const hasPartly = computed(() => definition.value?.steps.some((s) => s.partial.length > 0) ?? false)

function dateTime(value: string) {
  return d(new Date(value), { dateStyle: 'medium', timeStyle: 'short' })
}

function itemLegend(index: number) {
  return `${index + 1}. ${t(stepKey(currentId.value, 'item'))}`
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit-guided', params: { id: projectId, auditId }, query: { page: pageUrl || undefined } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('guided.backToTests') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>{{ testName || t('guided.title') }}</PageHeading>
      <p v-if="state" class="text-muted-foreground text-sm wrap-anywhere" data-testid="guided-test-page">
        {{ state.pageUrl ? (state.pageTitle ? `${state.pageTitle} (${state.pageUrl})` : state.pageUrl) : t('guided.page.whole') }}
        <template v-if="audit"> · {{ audit.name }}</template>
      </p>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('guided.notFound') : t('guided.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!state && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>

    <template v-if="state && definition">
      <p v-if="locked" class="max-w-3xl text-sm font-medium" data-testid="guided-locked">{{ t('guided.locked') }}</p>

      <div class="grid max-w-3xl gap-2">
        <label for="guided-progress" class="text-sm" data-testid="guided-progress-text">
          {{ t('guided.list.progress', { answered: state.answered, total: state.total }) }}
        </label>
        <progress id="guided-progress" class="guided-progress h-3 w-full" :value="state.answered" :max="state.total">
          {{ state.answered }} / {{ state.total }}
        </progress>
        <p class="text-muted-foreground text-sm" data-testid="guided-scan">
          <template v-if="!state.pageUrl">{{ t('guided.scan.whole') }}</template>
          <template v-else-if="state.inventory">
            {{ t('guided.scan.from', { date: dateTime(state.inventory.scanCreatedAt) }) }}
            <RouterLink :to="{ name: 'scan', params: { id: state.inventory.scanId } }" class="text-primary underline underline-offset-4">
              {{ t('guided.scan.openScan') }}
            </RouterLink>
          </template>
          <template v-else>{{ t('guided.scan.none') }}</template>
        </p>
      </div>

      <div class="grid gap-6 lg:grid-cols-[16rem_minmax(0,1fr)] lg:items-start">
        <nav :aria-label="t('guided.step.navigation')" class="min-w-0">
          <ol class="grid gap-1 text-sm" data-testid="guided-steps">
            <li v-for="(step, index) in definition.steps" :key="step.id">
              <RouterLink
                :to="{ query: { ...route.query, step: step.id } }"
                :aria-current="step.id === currentId ? 'step' : undefined"
                class="hover:bg-muted flex min-h-6 items-start gap-2 rounded-md px-2 py-1 aria-[current=step]:font-semibold aria-[current=step]:underline"
              >
                <span class="shrink-0">{{ index + 1 }}.</span>
                <span class="min-w-0">
                  {{ t(stepKey(step.id, 'title')) }}
                  <span class="text-muted-foreground block text-xs font-normal">
                    {{ t(`guided.status.${state.steps[index]?.status ?? 'open'}`) }}
                  </span>
                </span>
              </RouterLink>
            </li>
            <li>
              <RouterLink
                :to="{ query: { ...route.query, step: summaryId } }"
                :aria-current="currentId === summaryId ? 'step' : undefined"
                class="hover:bg-muted flex min-h-6 items-center gap-2 rounded-md px-2 py-1 aria-[current=step]:font-semibold aria-[current=step]:underline"
                data-testid="guided-summary-link"
              >
                <CheckIcon class="size-4" aria-hidden="true" />
                {{ t('guided.step.summary') }}
              </RouterLink>
            </li>
          </ol>
        </nav>

        <!-- A step -->
        <section v-if="current" aria-labelledby="guided-step-heading" class="grid max-w-3xl min-w-0 gap-4" data-testid="guided-step">
          <div class="grid gap-1">
            <p class="text-muted-foreground text-sm">{{ t('guided.step.of', { current: currentIndex + 1, total: definition.steps.length }) }}</p>
            <h2 id="guided-step-heading" ref="stepHeading" tabindex="-1" class="text-lg font-semibold outline-hidden">
              {{ t(stepKey(current.id, 'title')) }}
            </h2>
            <p v-if="current.kind === 'question'" class="text-muted-foreground text-sm" data-testid="guided-step-criteria">
              {{ t('guided.step.criteria', { list: criteriaText(current) }) }}
            </p>
          </div>

          <div class="grid gap-1">
            <h3 class="font-medium">{{ t('guided.step.whatToDo') }}</h3>
            <p>{{ t(stepKey(current.id, 'do')) }}</p>
          </div>
          <div class="grid gap-1">
            <h3 class="font-medium">{{ t('guided.step.whatToExpect') }}</h3>
            <p>{{ t(stepKey(current.id, 'expect')) }}</p>
          </div>

          <p v-if="currentState?.status === 'skipped'" class="font-medium" data-testid="guided-skipped">{{ t('guided.step.skipped') }}</p>

          <template v-else>
            <template v-if="(current.show || current.list) && state.pageUrl && state.inventory">
              <InventoryView
                v-if="current.show && !current.list"
                :show="current.show"
                :inventory="state.inventory.data"
                heading-id="guided-inventory-heading"
              />

              <section v-if="current.list" aria-labelledby="guided-items-heading" class="grid gap-3" data-testid="guided-item-list">
                <h3 id="guided-items-heading" class="font-medium">{{ t('guided.scan.itemsHeading') }}</h3>
                <p v-if="items.length === 0" class="text-sm">{{ t('guided.scan.empty') }}</p>
                <Alert v-if="itemError" variant="destructive" role="alert">
                  <AlertDescription>{{ itemError }}</AlertDescription>
                </Alert>
                <ul v-if="items.length > 0" class="grid gap-3">
                  <li v-for="(item, index) in items" :key="item.selector" class="rounded-md border p-3" data-testid="guided-item">
                    <fieldset :disabled="locked" class="grid gap-2">
                      <legend class="mb-2 text-sm font-medium">{{ itemLegend(index) }}</legend>
                      <InventoryItem :kind="current.list" :item="item" />
                      <div class="flex flex-wrap gap-x-6 gap-y-2">
                        <label
                          v-for="option in ['yes', 'no', 'notApplicable'] as GuidedAnswer[]"
                          :key="option"
                          class="flex min-h-6 cursor-pointer items-center gap-2 text-sm"
                        >
                          <input
                            type="radio"
                            :name="`guided-item-${index}`"
                            :value="option"
                            :checked="itemAnswer(item.selector) === option"
                            class="accent-primary focus-visible:ring-ring size-4 shrink-0 outline-hidden focus-visible:ring-3"
                            @change="answerItem(item.selector, option)"
                          />
                          {{ t(`guided.answer.${option}`) }}
                        </label>
                      </div>
                    </fieldset>
                  </li>
                </ul>
                <p v-if="itemsTruncated" class="text-muted-foreground text-sm">{{ t('guided.scan.truncated', { count: items.length }) }}</p>
              </section>
            </template>

            <form class="grid gap-4" novalidate data-testid="guided-answer-form" @submit.prevent="save">
              <fieldset :disabled="locked" class="grid gap-4">
                <ChoiceGroup
                  id="guided-answer"
                  v-model="answer"
                  type="radio"
                  :legend="current.list ? t('guided.step.stepAnswer') : t(stepKey(current.id, 'title'))"
                  :hint="current.list ? t('guided.step.stepAnswerHint') : undefined"
                  :options="answerOptions"
                  :error="answerError || undefined"
                />
                <div class="grid gap-1">
                  <label for="guided-note" class="text-sm font-medium">{{ t('guided.step.note') }}</label>
                  <p id="guided-note-hint" class="text-muted-foreground text-sm">{{ t('guided.step.noteHint') }}</p>
                  <Textarea id="guided-note" v-model="note" rows="3" maxlength="2000" aria-describedby="guided-note-hint" />
                </div>
              </fieldset>
              <Alert v-if="saveError" variant="destructive" role="alert">
                <AlertDescription>{{ saveError }}</AlertDescription>
              </Alert>
              <div v-if="!locked" class="flex flex-wrap gap-2">
                <Button type="submit" :disabled="saving" data-testid="guided-save">
                  {{ saving ? t('guided.step.saving') : current.list ? t('guided.step.saveItems') : t('guided.step.save') }}
                </Button>
                <Button v-if="currentState?.answer" type="button" variant="outline" data-testid="guided-clear" @click="clearAnswer">
                  {{ t('guided.step.clear') }}
                </Button>
              </div>
            </form>
          </template>

          <div class="flex flex-wrap justify-between gap-2 text-sm">
            <RouterLink
              v-if="currentIndex > 0"
              :to="{ query: { ...route.query, step: definition.steps[currentIndex - 1]!.id } }"
              class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4"
            >
              <ArrowLeftIcon class="size-4" aria-hidden="true" />
              {{ t('guided.step.previous') }}
            </RouterLink>
            <span v-else />
            <RouterLink
              :to="{ query: { ...route.query, step: definition.steps[currentIndex + 1]?.id ?? summaryId } }"
              class="text-primary inline-flex min-h-6 items-center gap-1 underline underline-offset-4"
              data-testid="guided-next"
            >
              {{ definition.steps[currentIndex + 1] ? t('guided.step.next') : t('guided.step.summary') }}
              <ArrowRightIcon class="size-4" aria-hidden="true" />
            </RouterLink>
          </div>
        </section>

        <!-- Results -->
        <section v-else aria-labelledby="guided-step-heading" class="grid max-w-3xl min-w-0 gap-4" data-testid="guided-summary">
          <h2 id="guided-step-heading" ref="stepHeading" tabindex="-1" class="text-lg font-semibold outline-hidden">
            {{ t('guided.summary.heading') }}
          </h2>
          <p>{{ t('guided.summary.intro') }}</p>
          <p v-if="hasPartly" class="text-sm">{{ t('guided.summary.partly') }}</p>
          <!-- The results of this test, all tests and the checklist are read side by side, so the table scrolls on narrow screens. -->
          <div class="min-w-0 rounded-xl border">
            <Table :label="t('guided.summary.caption')" class="min-w-[34rem]" data-two-dimensional>
              <caption class="sr-only">{{ t('guided.summary.caption') }}</caption>
              <thead>
                <tr class="border-b text-start">
                  <th scope="col" class="p-2 text-start">{{ t('guided.summary.criterion') }}</th>
                  <th scope="col" class="p-2 text-start">{{ t('guided.summary.thisTest') }}</th>
                  <th scope="col" class="p-2 text-start">{{ t('guided.summary.allTests') }}</th>
                  <th scope="col" class="p-2 text-start">{{ t('guided.summary.checklist') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="criterion in state.criteria" :key="criterion.number" class="border-b" data-testid="guided-criterion">
                  <th scope="row" class="p-2 text-start font-normal">
                    <span class="font-medium">{{ criterion.number }}</span> {{ criterion.name }} ({{ criterion.level }})
                    <span v-if="!criterion.inAudit" class="text-muted-foreground block text-xs">{{ t('guided.summary.notInAudit') }}</span>
                  </th>
                  <td class="p-2"><AuditOutcomeBadge :outcome="criterion.outcome" /></td>
                  <td class="p-2"><AuditOutcomeBadge :outcome="criterion.combined" /></td>
                  <td class="p-2"><AuditOutcomeBadge :outcome="criterion.checklist" /></td>
                </tr>
              </tbody>
            </Table>
          </div>

          <template v-if="!locked">
            <p class="text-sm">{{ state.pageUrl ? t('guided.summary.applyHint') : t('guided.summary.applyHintWhole') }}</p>
            <Alert v-if="applyError" variant="destructive" role="alert">
              <AlertDescription>{{ applyError }}</AlertDescription>
            </Alert>
            <Button class="w-full sm:w-fit" :disabled="applying" data-testid="guided-apply" @click="apply">
              {{ applying ? t('guided.summary.applying') : t('guided.summary.apply') }}
            </Button>
          </template>
          <p role="status" class="text-sm font-medium" data-testid="guided-applied">{{ applyMessage }}</p>
          <p class="text-sm">
            <RouterLink :to="{ name: 'audit-checklist', params: { id: projectId, auditId } }" class="text-primary underline underline-offset-4">
              {{ t('guided.summary.openChecklist') }}
            </RouterLink>
          </p>
        </section>
      </div>
    </template>
  </div>
</template>

<style scoped>
.guided-progress {
  appearance: none;
  border: 1px solid currentColor;
  border-radius: 9999px;
  overflow: hidden;
  background-color: var(--muted);
}

.guided-progress::-webkit-progress-bar {
  background-color: var(--muted);
}

.guided-progress::-webkit-progress-value {
  background-color: var(--primary);
}

.guided-progress::-moz-progress-bar {
  background-color: var(--primary);
}
</style>
