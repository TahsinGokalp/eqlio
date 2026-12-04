<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import { alertSeverities, api, UnauthorizedError, ValidationError, type ProjectAlerts } from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { commonErrorMessage, isEmail } from '@/lib/errors'

/**
 * Who is told about the project's scans by e-mail, and when. Shown only once a mail server is set for the
 * installation; without one nothing is sent by e-mail, so there is nothing to set here.
 */
const props = defineProps<{ projectId: string }>()

const { t } = useI18n()

const maxRecipients = 20

const alerts = ref<ProjectAlerts | null>(null)

interface Form {
  recipients: string
  newIssues: string
  scanFailed: string[]
  scoreDrop: string
}

const form = ref<Form>(formOf(null))
const errors = ref<Partial<Record<'recipients' | 'newIssues' | 'scoreDrop', string>>>({})
const formError = ref('')
const saving = ref(false)

function formOf(saved: ProjectAlerts | null): Form {
  return {
    recipients: (saved?.recipients ?? []).join('\n'),
    newIssues: saved?.newIssues ?? 'off',
    scanFailed: saved?.scanFailed === false ? [] : ['on'],
    scoreDrop: saved?.scoreDrop ? String(saved.scoreDrop) : '',
  }
}

onMounted(async () => {
  try {
    alerts.value = await api.getProjectAlerts(props.projectId)
    form.value = formOf(alerts.value)
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      alerts.value = null
    }
  }
})

const newIssues = computed({
  get: () => form.value.newIssues,
  set: (value: string) => {
    form.value.newIssues = value
  },
})
const scanFailed = computed({
  get: () => form.value.scanFailed,
  set: (value: string[]) => {
    form.value.scanFailed = value
  },
})
const newIssueOptions = computed(() =>
  ['off', ...alertSeverities].map((value) => ({ value, label: t(`alerts.mail.newIssues.${value}`) })),
)

function recipientList() {
  return form.value.recipients
    .split(/[\s,;]+/)
    .map((address) => address.trim())
    .filter(Boolean)
}

async function save() {
  formError.value = ''
  errors.value = {}
  const recipients = recipientList()
  const wrong = recipients.find((address) => !isEmail(address))
  if (wrong) {
    errors.value.recipients = t('alerts.mail.errors.recipient', { address: wrong })
  } else if (recipients.length > maxRecipients) {
    errors.value.recipients = t('alerts.mail.errors.tooMany', { max: maxRecipients })
  }
  const drop = form.value.scoreDrop.trim()
  if (drop && !/^\d+$/.test(drop)) {
    errors.value.scoreDrop = t('alerts.mail.errors.scoreDrop')
  } else if (drop && (Number(drop) < 1 || Number(drop) > 100)) {
    errors.value.scoreDrop = t('alerts.mail.errors.scoreDrop')
  }
  if (await focusFirstError()) {
    return
  }

  saving.value = true
  try {
    alerts.value = await api.updateProjectAlerts(props.projectId, {
      recipients,
      newIssues: form.value.newIssues === 'off' ? null : (form.value.newIssues as ProjectAlerts['newIssues']),
      scanFailed: form.value.scanFailed.length > 0,
      scoreDrop: drop ? Number(drop) : null,
    })
    form.value = formOf(alerts.value)
    toast.success(t('alerts.mail.saved'))
  } catch (failure) {
    if (failure instanceof ValidationError) {
      for (const field of ['recipients', 'newIssues', 'scoreDrop'] as const) {
        if (failure.has(field)) {
          errors.value[field] = t(`alerts.mail.errors.${field}`, { max: maxRecipients })
        }
      }
    }
    if (!(await focusFirstError()) && !(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'alerts.mail.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

async function focusFirstError() {
  const field = (['recipients', 'newIssues', 'scoreDrop'] as const).find((name) => errors.value[name])
  if (!field) {
    return false
  }
  await nextTick()
  document.getElementById(`alerts-${field === 'newIssues' ? 'new-issues' : field === 'scoreDrop' ? 'score-drop' : field}`)?.focus()
  return true
}
</script>

<template>
  <section v-if="alerts?.mailConfigured" aria-labelledby="alerts-mail-heading" data-testid="alerts-mail-section">
    <Card>
      <CardHeader>
        <CardTitle id="alerts-mail-heading" as="h2" class="text-lg font-semibold">{{ t('alerts.mail.heading') }}</CardTitle>
        <CardDescription class="max-w-3xl">{{ t('alerts.mail.intro') }}</CardDescription>
      </CardHeader>
      <CardContent>
        <form class="grid max-w-3xl gap-5" novalidate data-testid="alerts-mail-form" @submit.prevent="save">
          <p v-if="!alerts.saved" class="text-muted-foreground text-sm" data-testid="alerts-mail-unsaved">
            {{ t('alerts.mail.unsaved') }}
          </p>
          <FormField
            id="alerts-recipients"
            v-slot="field"
            :label="t('alerts.mail.recipients')"
            :hint="t('alerts.mail.recipientsHint', { max: maxRecipients })"
            :error="errors.recipients"
          >
            <Textarea v-bind="field" v-model="form.recipients" rows="3" autocomplete="off" spellcheck="false" class="font-mono text-sm" />
          </FormField>

          <ChoiceGroup
            id="alerts-new-issues"
            v-model="newIssues"
            type="radio"
            :legend="t('alerts.mail.newIssues.legend')"
            :hint="t('alerts.mail.newIssues.hint')"
            :options="newIssueOptions"
            :error="errors.newIssues"
          />

          <ChoiceGroup
            id="alerts-scan-failed"
            v-model="scanFailed"
            type="checkbox"
            :legend="t('alerts.mail.scanFailed.legend')"
            :options="[{ value: 'on', label: t('alerts.mail.scanFailed.label') }]"
          />

          <FormField
            id="alerts-score-drop"
            v-slot="field"
            :label="t('alerts.mail.scoreDrop')"
            :hint="t('alerts.mail.scoreDropHint')"
            :error="errors.scoreDrop"
          >
            <Input v-bind="field" v-model="form.scoreDrop" inputmode="numeric" autocomplete="off" class="h-9 w-28" />
          </FormField>

          <Alert v-if="formError" variant="destructive" role="alert">
            <AlertDescription>{{ formError }}</AlertDescription>
          </Alert>
          <Button type="submit" class="w-full sm:w-fit" :disabled="saving" data-testid="alerts-mail-save">
            {{ saving ? t('alerts.saving') : t('alerts.mail.save') }}
          </Button>
        </form>
      </CardContent>
    </Card>
  </section>
</template>
