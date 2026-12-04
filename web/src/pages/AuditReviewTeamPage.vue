<script setup lang="ts">
import { ArrowLeftIcon, LockIcon, PlusIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { toast } from 'vue-sonner'
import {
  api,
  disabilityGroups,
  reviewStages,
  UnauthorizedError,
  ValidationError,
  type DisabilityGroup,
  type ReviewStage,
  type ReviewTest,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { useReview } from '@/composables/useReview'
import { formatAuditDate, selectClass, today } from '@/lib/audits'
import { useDocumentTitle } from '@/lib/documentTitle'
import { commonErrorMessage } from '@/lib/errors'

/**
 * The review commission and the tests of the three stages the directive names, with what it asks for and is still
 * missing: at least three members, one of them from the web and mobile unit, and user tests with the required groups.
 */
const { t, locale } = useI18n()
const route = useRoute()

const projectId = computed(() => String(route.params.id))
const auditId = computed(() => String(route.params.auditId))
const { review, error, locked } = useReview(projectId, auditId)
useDocumentTitle(() => (review.value ? `${t('review.team.title')}: ${review.value.auditName}` : undefined))

const announcement = ref('')

// Commission

interface MemberForm {
  key: number
  name: string
  title: string
  unit: string
  webMobileUnit: boolean
}

let nextKey = 0
const members = ref<MemberForm[]>([])
const memberErrors = ref<Record<number, Partial<Record<'name' | 'title' | 'unit', string>>>>({})
const commissionError = ref('')
const savingCommission = ref(false)
let filled = false

watch(review, (current) => {
  if (current && !filled) {
    filled = true
    showMembers()
  }
})

function showMembers() {
  members.value = (review.value?.commission ?? []).map((member) => ({
    key: nextKey++,
    name: member.name,
    title: member.title ?? '',
    unit: member.unit ?? '',
    webMobileUnit: member.webMobileUnit,
  }))
}

async function addMember() {
  members.value.push({ key: nextKey++, name: '', title: '', unit: '', webMobileUnit: false })
  await nextTick()
  document.getElementById(`member-${members.value.length - 1}-name`)?.focus()
}

async function removeMember(index: number) {
  members.value.splice(index, 1)
  memberErrors.value = {}
  announcement.value = t('review.team.commission.removed', { number: index + 1 })
  await nextTick()
  document.getElementById('commission-heading')?.focus()
}

async function saveCommission() {
  commissionError.value = ''
  const found: typeof memberErrors.value = {}
  members.value.forEach((member, index) => {
    const errors: Partial<Record<'name' | 'title' | 'unit', string>> = {}
    const name = member.name.trim()
    if (!name || name.length > 200) {
      errors.name = t('review.team.commission.errors.name')
    }
    if (member.title.trim().length > 200) {
      errors.title = t('review.team.commission.errors.length')
    }
    if (member.unit.trim().length > 200) {
      errors.unit = t('review.team.commission.errors.length')
    }
    if (Object.keys(errors).length > 0) {
      found[index] = errors
    }
  })
  memberErrors.value = found
  const first = Object.keys(found).map(Number)[0]
  if (first !== undefined) {
    const field = (['name', 'title', 'unit'] as const).find((name) => found[first]?.[name])
    await nextTick()
    document.getElementById(`member-${first}-${field}`)?.focus()
    return
  }

  savingCommission.value = true
  try {
    review.value = await api.saveReviewCommission(
      projectId.value,
      auditId.value,
      members.value.map((member) => ({
        name: member.name.trim(),
        title: member.title.trim() || null,
        unit: member.unit.trim() || null,
        webMobileUnit: member.webMobileUnit,
      })),
    )
    showMembers()
    toast.success(t('review.team.commission.saved'))
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      commissionError.value = commonErrorMessage(failure, t, 'review.team.commission.saveFailed')
    }
  } finally {
    savingCommission.value = false
  }
}

// Tests

const testForm = ref<{
  stage: ReviewStage
  date: string
  performedBy: string
  disabilityGroup: '' | DisabilityGroup
  assistiveTechnology: string
  tools: string
  result: string
}>({ stage: 'automated', date: today(), performedBy: '', disabilityGroup: '', assistiveTechnology: '', tools: '', result: '' })
type TestField = 'date' | 'performedBy' | 'disabilityGroup' | 'assistiveTechnology' | 'tools' | 'result'
const testFields: TestField[] = ['date', 'performedBy', 'disabilityGroup', 'assistiveTechnology', 'tools', 'result']
const testErrors = ref<Partial<Record<TestField, string>>>({})
const testError = ref('')
const addingTest = ref(false)
const userTest = computed(() => testForm.value.stage === 'user')

const stage = computed({
  get: () => testForm.value.stage as string,
  set: (value: string) => {
    testForm.value.stage = value as ReviewStage
  },
})
const stageOptions = computed(() => reviewStages.map((value) => ({ value, label: t(`review.team.stageTitle.${value}`) })))

async function addTest() {
  testError.value = ''
  const form = testForm.value
  const found: Partial<Record<TestField, string>> = {}
  if (!form.date) {
    found.date = t('review.team.tests.errors.date')
  }
  const by = form.performedBy.trim()
  if (!by || by.length > 200) {
    found.performedBy = t('review.team.tests.errors.performedBy')
  }
  if (userTest.value && !form.disabilityGroup) {
    found.disabilityGroup = t('review.team.tests.errors.disabilityGroup')
  }
  if (userTest.value && form.assistiveTechnology.trim().length > 200) {
    found.assistiveTechnology = t('review.team.tests.errors.length')
  }
  if (form.tools.trim().length > 200) {
    found.tools = t('review.team.tests.errors.length')
  }
  if (form.result.trim().length > 4000) {
    found.result = t('review.team.tests.errors.result')
  }
  testErrors.value = found
  if (await focusTestError()) {
    return
  }

  addingTest.value = true
  try {
    review.value = await api.addReviewTest(projectId.value, auditId.value, {
      stage: form.stage,
      date: form.date,
      performedBy: by,
      disabilityGroup: userTest.value && form.disabilityGroup ? form.disabilityGroup : null,
      assistiveTechnology: userTest.value ? form.assistiveTechnology.trim() : '',
      tools: form.tools.trim(),
      result: form.result.trim(),
    })
    testForm.value = { ...testForm.value, performedBy: '', disabilityGroup: '', assistiveTechnology: '', result: '' }
    announcement.value = t('review.team.tests.added')
    toast.success(t('review.team.tests.added'))
  } catch (failure) {
    if (failure instanceof ValidationError) {
      for (const field of testFields) {
        if (failure.has(field)) {
          testErrors.value[field] = t(
            field === 'date' || field === 'performedBy' || field === 'disabilityGroup'
              ? `review.team.tests.errors.${field}`
              : field === 'result'
                ? 'review.team.tests.errors.result'
                : 'review.team.tests.errors.length',
          )
        }
      }
    }
    if (!(await focusTestError()) && !(failure instanceof UnauthorizedError)) {
      testError.value = commonErrorMessage(failure, t, 'review.team.tests.addFailed')
    }
  } finally {
    addingTest.value = false
  }
}

async function focusTestError() {
  const field = testFields.find((name) => testErrors.value[name])
  if (!field) {
    return false
  }
  await nextTick()
  document.getElementById(`test-${field}`)?.focus()
  return true
}

async function deleteTest(test: ReviewTest) {
  try {
    review.value = await api.deleteReviewTest(projectId.value, auditId.value, test.id)
    announcement.value = t('review.team.tests.deleted')
    await nextTick()
    document.getElementById('tests-heading')?.focus()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      toast.error(commonErrorMessage(failure, t, 'review.team.tests.deleteFailed'))
    }
  }
}

function testDate(test: ReviewTest) {
  return formatAuditDate(test.date, locale.value)
}

const warnings = computed(() => {
  const checks = review.value?.checks
  if (!checks) {
    return []
  }
  return [
    ...checks.commissionWarnings.map((warning) => t(`review.team.warnings.${warning}`)),
    ...checks.missingStages.map((value) => t('review.team.warnings.missingStage', { stage: t(`review.team.stageTitle.${value}`) })),
    ...(checks.missingGroups.length > 0
      ? [
          t('review.team.warnings.missingGroups', {
            groups: checks.missingGroups.map((group) => t(`review.team.groupName.${group}`)).join(', '),
          }),
        ]
      : []),
  ]
})
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'audit-review', params: { id: projectId, auditId } }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('review.backToReview') }}
    </RouterLink>

    <div class="grid min-w-0 gap-1">
      <PageHeading>
        {{ t('review.team.title') }}<template v-if="review">: {{ review.auditName }}</template>
      </PageHeading>
      <p class="max-w-3xl text-sm">{{ t('review.team.intro') }}</p>
    </div>

    <Alert v-if="error" variant="destructive">
      <AlertDescription>{{ error === 'notFound' ? t('review.notFound') : t('review.loadFailed') }}</AlertDescription>
    </Alert>

    <p v-if="!review && !error" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <p class="sr-only" role="status">{{ announcement }}</p>

    <template v-if="review">
      <p v-if="locked" class="flex max-w-3xl items-start gap-2 text-sm" data-testid="review-locked">
        <LockIcon class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
        <span>{{ t('review.locked') }}</span>
      </p>

      <section v-if="warnings.length > 0" aria-labelledby="warnings-heading" class="grid max-w-3xl gap-1 text-sm" data-testid="review-warnings">
        <h2 id="warnings-heading" class="text-lg font-semibold">{{ t('review.team.warnings.heading') }}</h2>
        <ul class="grid list-disc gap-1 pl-5">
          <li v-for="warning in warnings" :key="warning">{{ warning }}</li>
        </ul>
      </section>

      <section aria-labelledby="commission-heading" class="grid max-w-3xl gap-3" data-testid="commission">
        <h2 id="commission-heading" tabindex="-1" class="text-lg font-semibold outline-hidden">{{ t('review.team.commission.heading') }}</h2>
        <p class="text-sm">{{ t('review.team.commission.intro') }}</p>
        <template v-if="locked">
          <p v-if="review.commission.length === 0" class="text-muted-foreground text-sm">{{ t('review.team.commission.empty') }}</p>
          <ul v-else class="grid gap-2 text-sm">
            <li v-for="member in review.commission" :key="member.id" class="rounded-md border p-3">
              <span class="font-medium">{{ member.name }}</span>
              <span v-if="member.title"> · {{ member.title }}</span>
              <span v-if="member.unit"> · {{ member.unit }}</span>
              <span v-if="member.webMobileUnit" class="block">{{ t('review.team.commission.webMobileUnit') }}</span>
            </li>
          </ul>
        </template>
        <form v-else class="grid gap-4" novalidate data-testid="commission-form" @submit.prevent="saveCommission">
          <p v-if="members.length === 0" class="text-muted-foreground text-sm">{{ t('review.team.commission.empty') }}</p>
          <fieldset
            v-for="(member, index) in members"
            :key="member.key"
            class="grid gap-3 rounded-xl border p-4"
            :data-testid="`member-${index}`"
          >
            <legend class="px-1 text-sm font-semibold">{{ t('review.team.commission.member', { number: index + 1 }) }}</legend>
            <FormField :id="`member-${index}-name`" v-slot="field" :label="t('review.team.commission.name')" :error="memberErrors[index]?.name">
              <Input v-bind="field" v-model="member.name" autocomplete="off" maxlength="200" class="h-9" />
            </FormField>
            <div class="grid gap-3 sm:grid-cols-2">
              <FormField :id="`member-${index}-title`" v-slot="field" :label="t('review.team.commission.memberTitle')" :error="memberErrors[index]?.title">
                <Input v-bind="field" v-model="member.title" autocomplete="off" maxlength="200" class="h-9" />
              </FormField>
              <FormField :id="`member-${index}-unit`" v-slot="field" :label="t('review.team.commission.unit')" :error="memberErrors[index]?.unit">
                <Input v-bind="field" v-model="member.unit" autocomplete="off" maxlength="200" class="h-9" />
              </FormField>
            </div>
            <label :for="`member-${index}-web`" class="flex min-h-6 cursor-pointer items-center gap-2 text-sm">
              <input :id="`member-${index}-web`" v-model="member.webMobileUnit" type="checkbox" class="accent-primary size-4" />
              {{ t('review.team.commission.webMobileUnit') }}
            </label>
            <Button type="button" variant="outline" size="sm" class="w-fit" @click="removeMember(index)">
              <Trash2Icon aria-hidden="true" />
              {{ t('review.team.commission.remove') }}
              <span class="sr-only">{{ t('review.team.commission.removeLabel', { number: index + 1 }) }}</span>
            </Button>
          </fieldset>
          <Alert v-if="commissionError" variant="destructive" role="alert">
            <AlertDescription>{{ commissionError }}</AlertDescription>
          </Alert>
          <div class="flex flex-wrap gap-3">
            <Button type="button" variant="outline" data-testid="member-add" @click="addMember">
              <PlusIcon aria-hidden="true" />
              {{ t('review.team.commission.add') }}
            </Button>
            <Button type="submit" :disabled="savingCommission" data-testid="commission-save">
              {{ savingCommission ? t('review.team.commission.saving') : t('review.team.commission.save') }}
            </Button>
          </div>
        </form>
      </section>

      <section aria-labelledby="tests-heading" class="grid max-w-3xl gap-3" data-testid="tests">
        <h2 id="tests-heading" tabindex="-1" class="text-lg font-semibold outline-hidden">{{ t('review.team.tests.heading') }}</h2>
        <p class="text-sm">{{ t('review.team.tests.intro') }}</p>
        <template v-for="value in reviewStages" :key="value">
          <h3 class="text-base font-semibold">{{ t(`review.team.stageTitle.${value}`) }}</h3>
          <p v-if="!review.tests.some((test) => test.stage === value)" class="text-muted-foreground text-sm">
            {{ t('review.team.tests.empty') }}
          </p>
          <ul v-else class="grid gap-2" :aria-label="t(`review.team.stageTitle.${value}`)">
            <li
              v-for="test in review.tests.filter((item) => item.stage === value)"
              :key="test.id"
              class="grid gap-1 rounded-md border p-3 text-sm"
              data-testid="review-test"
            >
              <p class="font-medium">{{ testDate(test) }} · {{ test.performedBy }}</p>
              <p v-if="test.disabilityGroup">{{ t('review.team.tests.disabilityGroup') }}: {{ t(`review.team.group.${test.disabilityGroup}`) }}</p>
              <p v-if="test.assistiveTechnology">{{ t('review.team.tests.assistiveTechnology') }}: {{ test.assistiveTechnology }}</p>
              <p v-if="test.tools">{{ t('review.team.tests.tools') }}: {{ test.tools }}</p>
              <p v-if="test.result" class="wrap-anywhere whitespace-pre-line">{{ t('review.team.tests.result') }}: {{ test.result }}</p>
              <p v-if="!locked">
                <Button type="button" variant="outline" size="sm" @click="deleteTest(test)">
                  <Trash2Icon aria-hidden="true" />
                  {{ t('review.team.tests.delete') }}
                  <span class="sr-only">{{ t('review.team.tests.deleteLabel', { stage: t(`review.team.stage.${test.stage}`), date: testDate(test) }) }}</span>
                </Button>
              </p>
            </li>
          </ul>
        </template>

        <Card v-if="!locked">
          <CardHeader>
            <CardTitle as="h3" class="text-base font-semibold">{{ t('review.team.tests.newHeading') }}</CardTitle>
          </CardHeader>
          <CardContent>
            <form class="grid gap-4" novalidate data-testid="test-form" @submit.prevent="addTest">
              <ChoiceGroup id="test-stage" v-model="stage" type="radio" :legend="t('review.team.tests.stage')" :options="stageOptions" />
              <div class="grid gap-4 sm:grid-cols-2">
                <FormField id="test-date" v-slot="field" :label="t('review.team.tests.date')" :error="testErrors.date">
                  <Input v-bind="field" v-model="testForm.date" type="date" class="h-9" />
                </FormField>
                <FormField
                  id="test-performedBy"
                  v-slot="field"
                  :label="t('review.team.tests.performedBy')"
                  :hint="userTest ? t('review.team.tests.performedByHint') : undefined"
                  :error="testErrors.performedBy"
                >
                  <Input v-bind="field" v-model="testForm.performedBy" autocomplete="off" maxlength="200" class="h-9" />
                </FormField>
              </div>
              <template v-if="userTest">
                <FormField id="test-disabilityGroup" v-slot="field" :label="t('review.team.tests.disabilityGroup')" :error="testErrors.disabilityGroup">
                  <select v-bind="field" v-model="testForm.disabilityGroup" :class="selectClass">
                    <option value="" disabled>—</option>
                    <option v-for="group in disabilityGroups" :key="group" :value="group">{{ t(`review.team.group.${group}`) }}</option>
                  </select>
                </FormField>
                <FormField
                  id="test-assistiveTechnology"
                  v-slot="field"
                  :label="t('review.team.tests.assistiveTechnology')"
                  :error="testErrors.assistiveTechnology"
                >
                  <Input v-bind="field" v-model="testForm.assistiveTechnology" autocomplete="off" maxlength="200" class="h-9" />
                </FormField>
              </template>
              <FormField id="test-tools" v-slot="field" :label="t('review.team.tests.tools')" :error="testErrors.tools">
                <Input v-bind="field" v-model="testForm.tools" autocomplete="off" maxlength="200" class="h-9" />
              </FormField>
              <FormField id="test-result" v-slot="field" :label="t('review.team.tests.result')" :error="testErrors.result">
                <Textarea v-bind="field" v-model="testForm.result" maxlength="4000" class="font-sans" />
              </FormField>
              <Alert v-if="testError" variant="destructive" role="alert">
                <AlertDescription>{{ testError }}</AlertDescription>
              </Alert>
              <Button type="submit" class="w-full sm:w-fit" :disabled="addingTest" data-testid="test-add">
                {{ addingTest ? t('review.team.tests.adding') : t('review.team.tests.add') }}
              </Button>
            </form>
          </CardContent>
        </Card>
      </section>
    </template>
  </div>
</template>
