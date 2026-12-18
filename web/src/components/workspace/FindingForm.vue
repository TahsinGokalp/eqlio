<script setup lang="ts">
import { computed, nextTick, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import {
  api,
  ConflictError,
  findingSeverities,
  findingUserGroups,
  UnauthorizedError,
  ValidationError,
  type AuditFinding,
  type FindingSeverity,
  type FindingUserGroup,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { selectClass } from '@/lib/audits'
import { commonErrorMessage } from '@/lib/errors'

/**
 * Records a finding of a criterion, or changes one: how severe it is, whom it affects, the sample pages it is on, how
 * to see it and how to fix it. A change made after someone else changed the finding is not saved over theirs; both are
 * shown and the person chooses.
 */
const props = defineProps<{
  projectId: string
  auditId: string
  criterion: string
  pages: { url: string; title: string | null }[]
  /** The finding to change; a new one when left out. */
  finding?: AuditFinding
  /** The page shown in the workspace, ticked for a new finding. */
  pageUrl?: string | null
  idPrefix: string
}>()

const emit = defineEmits<{ saved: [finding: AuditFinding]; cancel: [] }>()
const { t } = useI18n()

const form = ref({
  title: props.finding?.title ?? '',
  severity: (props.finding?.severity ?? 'serious') as FindingSeverity,
  affectedUsers: [...(props.finding?.affectedUsers ?? [])] as string[],
  pages: props.finding ? [...props.finding.pages] : props.pageUrl ? [props.pageUrl] : ([] as string[]),
  stepsToReproduce: props.finding?.stepsToReproduce ?? '',
  recommendation: props.finding?.recommendation ?? '',
})
const version = ref(props.finding?.version)
const errors = ref<Partial<Record<'title' | 'stepsToReproduce' | 'recommendation', string>>>({})
const error = ref('')
const conflict = ref<AuditFinding | null>(null)
const saving = ref(false)

const userOptions = computed(() => findingUserGroups.map((value) => ({ value, label: t(`workspace.users.${value}`) })))
const pageOptions = computed(() => props.pages.map((page) => ({ value: page.url, label: page.title?.trim() || page.url })))

async function submit() {
  errors.value = {}
  error.value = ''
  const title = form.value.title.trim()
  if (title.length === 0 || title.length > 300) errors.value.title = t('workspace.finding.errors.title')
  if (form.value.stepsToReproduce.trim().length > 4000) errors.value.stepsToReproduce = t('workspace.finding.errors.text')
  if (form.value.recommendation.trim().length > 4000) errors.value.recommendation = t('workspace.finding.errors.text')
  const first = Object.keys(errors.value)[0]
  if (first) {
    await nextTick()
    document.getElementById(`${props.idPrefix}-${first}`)?.focus()
    return
  }

  saving.value = true
  const body = {
    title,
    severity: form.value.severity,
    affectedUsers: form.value.affectedUsers as FindingUserGroup[],
    pages: form.value.pages,
    stepsToReproduce: form.value.stepsToReproduce.trim(),
    recommendation: form.value.recommendation.trim(),
    version: version.value,
  }
  try {
    const saved = props.finding
      ? await api.updateFinding(props.projectId, props.auditId, props.finding.id, body)
      : await api.createFinding(props.projectId, props.auditId, props.criterion, body)
    emit('saved', saved)
  } catch (failure) {
    if (failure instanceof ConflictError && failure.code === 'conflict' && failure.problem.current) {
      conflict.value = failure.problem.current as AuditFinding
    } else if (failure instanceof ValidationError) {
      error.value = t('workspace.finding.errors.invalid')
    } else if (failure instanceof ConflictError) {
      error.value = t('checklist.criterion.lockedNow')
    } else if (!(failure instanceof UnauthorizedError)) {
      error.value = commonErrorMessage(failure, t, 'workspace.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

/** Saves this version over the other person's, which they have now seen. */
async function keepMine() {
  if (!conflict.value) return
  version.value = conflict.value.version
  conflict.value = null
  await submit()
}

function useTheirs() {
  if (!conflict.value) return
  const theirs = conflict.value
  conflict.value = null
  emit('saved', theirs)
}
</script>

<template>
  <form class="grid gap-4" novalidate data-testid="finding-form" @submit.prevent="submit">
    <FormField :id="`${idPrefix}-title`" v-slot="field" :label="t('workspace.finding.title')" :error="errors.title">
      <Input v-bind="field" v-model="form.title" autocomplete="off" maxlength="300" class="h-9" data-testid="finding-title" />
    </FormField>
    <FormField :id="`${idPrefix}-severity`" v-slot="field" :label="t('workspace.finding.severity')">
      <select v-bind="field" v-model="form.severity" :class="selectClass" data-testid="finding-severity">
        <option v-for="severity in findingSeverities" :key="severity" :value="severity">{{ t(`results.impact.${severity}`) }}</option>
      </select>
    </FormField>
    <ChoiceGroup :id="`${idPrefix}-users`" v-model="form.affectedUsers" type="checkbox" :legend="t('workspace.finding.users')" :options="userOptions" />
    <ChoiceGroup
      v-if="pageOptions.length > 0"
      :id="`${idPrefix}-pages`"
      v-model="form.pages"
      type="checkbox"
      :legend="t('workspace.finding.pages')"
      :hint="t('workspace.finding.pagesHint')"
      :options="pageOptions"
    />
    <FormField :id="`${idPrefix}-stepsToReproduce`" v-slot="field" :label="t('workspace.finding.steps')" :error="errors.stepsToReproduce">
      <Textarea v-bind="field" v-model="form.stepsToReproduce" maxlength="4000" rows="3" class="font-sans" />
    </FormField>
    <FormField :id="`${idPrefix}-recommendation`" v-slot="field" :label="t('workspace.finding.recommendation')" :error="errors.recommendation">
      <Textarea v-bind="field" v-model="form.recommendation" maxlength="4000" rows="3" class="font-sans" />
    </FormField>
    <Alert v-if="error" variant="destructive" role="alert">
      <AlertDescription>{{ error }}</AlertDescription>
    </Alert>
    <Alert v-if="conflict" variant="destructive" role="alert" data-testid="finding-conflict">
      <AlertDescription class="grid gap-2">
        <p>{{ t('workspace.conflict.text', { user: conflict.updatedBy ?? t('checklist.unknownUser') }) }}</p>
        <p><span class="font-medium">{{ t('workspace.conflict.theirs') }}:</span> {{ conflict.title }} ({{ t(`results.impact.${conflict.severity}`) }})</p>
        <p><span class="font-medium">{{ t('workspace.conflict.mine') }}:</span> {{ form.title }} ({{ t(`results.impact.${form.severity}`) }})</p>
        <div class="flex flex-wrap gap-2">
          <Button type="button" variant="outline" @click="keepMine">{{ t('workspace.conflict.keepMine') }}</Button>
          <Button type="button" variant="outline" @click="useTheirs">{{ t('workspace.conflict.useTheirs') }}</Button>
        </div>
      </AlertDescription>
    </Alert>
    <div class="flex flex-wrap gap-2">
      <Button type="submit" class="w-full sm:w-fit" :disabled="saving" data-testid="finding-save">
        {{ saving ? t('workspace.saving') : finding ? t('workspace.finding.save') : t('workspace.finding.add') }}
      </Button>
      <Button v-if="finding" type="button" variant="outline" class="w-full sm:w-fit" @click="emit('cancel')">{{ t('common.cancel') }}</Button>
    </div>
  </form>
</template>
