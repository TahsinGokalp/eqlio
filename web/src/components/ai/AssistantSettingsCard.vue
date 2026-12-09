<script setup lang="ts">
import { nextTick, onMounted, ref } from 'vue'
import { toast } from 'vue-sonner'
import { api, ValidationError } from '@/api'
import FormField from '@/components/form/FormField.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { commonErrorMessage } from '@/lib/errors'
import { useLocaleFormats } from '@/lib/localeFormats'

/** How long assistant conversations are kept and the daily request limit per person. */
const { t } = useLocaleFormats()

const minDays = 1
const maxDays = 3650
const maxDaily = 100000

const keepDays = ref('90')
const daily = ref('')
const errors = ref<{ keepDays?: string; daily?: string }>({})
const formError = ref('')
const loaded = ref(false)
const saving = ref(false)

onMounted(async () => {
  try {
    const settings = await api.getAssistantSettings()
    keepDays.value = String(settings.keepDays)
    daily.value = settings.dailyRequestsPerUser === null ? '' : String(settings.dailyRequestsPerUser)
    loaded.value = true
  } catch (failure) {
    formError.value = commonErrorMessage(failure, t, 'ai.assistant.loadFailed')
  }
})

function whole(value: string, min: number, max: number): number | null {
  if (!/^\d+$/.test(value.trim())) {
    return null
  }
  const number = Number(value.trim())
  return number >= min && number <= max ? number : null
}

async function save() {
  formError.value = ''
  const days = whole(keepDays.value, minDays, maxDays)
  const limit = daily.value.trim() === '' ? undefined : whole(daily.value, 1, maxDaily)
  errors.value = {
    keepDays: days === null ? t('ai.assistant.keepDaysError', { min: minDays, max: maxDays }) : undefined,
    daily: limit === null ? t('ai.assistant.dailyError', { max: maxDaily }) : undefined,
  }
  if (errors.value.keepDays || errors.value.daily) {
    await nextTick()
    document.getElementById(errors.value.keepDays ? 'assistant-keep-days' : 'assistant-daily')?.focus()
    return
  }

  saving.value = true
  try {
    await api.saveAssistantSettings({ keepDays: days!, dailyRequestsPerUser: limit ?? null })
    toast.success(t('ai.assistant.saved'))
  } catch (failure) {
    formError.value = failure instanceof ValidationError ? t('ai.assistant.failed') : commonErrorMessage(failure, t, 'ai.assistant.failed')
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <section aria-labelledby="ai-assistant-heading">
    <Card>
      <CardHeader>
        <CardTitle id="ai-assistant-heading" as="h2" class="text-lg font-semibold">{{ t('ai.assistant.title') }}</CardTitle>
        <CardDescription>{{ t('ai.assistant.hint') }}</CardDescription>
      </CardHeader>
      <CardContent>
        <form class="grid gap-4" novalidate data-testid="assistant-settings" @submit.prevent="save">
          <Alert v-if="formError" variant="destructive" role="alert">
            <AlertDescription>{{ formError }}</AlertDescription>
          </Alert>
          <div v-if="loaded" class="grid gap-4 sm:grid-cols-2">
            <FormField
              id="assistant-keep-days"
              v-slot="field"
              :label="t('ai.assistant.keepDays')"
              :hint="t('ai.assistant.keepDaysHint', { min: minDays, max: maxDays })"
              :error="errors.keepDays"
            >
              <Input v-bind="field" v-model="keepDays" inputmode="numeric" autocomplete="off" class="h-9" />
            </FormField>
            <FormField
              id="assistant-daily"
              v-slot="field"
              :label="t('ai.assistant.daily')"
              :hint="t('ai.assistant.dailyHint')"
              :error="errors.daily"
            >
              <Input v-bind="field" v-model="daily" inputmode="numeric" autocomplete="off" class="h-9" />
            </FormField>
          </div>
          <div v-if="loaded">
            <Button type="submit" :disabled="saving">{{ saving ? t('ai.tasks.saving') : t('ai.assistant.save') }}</Button>
          </div>
        </form>
      </CardContent>
    </Card>
  </section>
</template>
