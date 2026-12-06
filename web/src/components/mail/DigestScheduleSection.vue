<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import { api, scheduleDays, UnauthorizedError, ValidationError, type DigestSchedule } from '@/api'
import FormField from '@/components/form/FormField.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { commonErrorMessage } from '@/lib/errors'
import { timeZoneOptions } from '@/lib/timeZones'

/** When the installation sends the weekly digest to the users who turned it on. */
const { t } = useI18n()

type Field = 'day' | 'time' | 'timeZone'

const form = ref<DigestSchedule | null>(null)
const loadFailed = ref(false)
const errors = ref<Partial<Record<Field, string>>>({})
const formError = ref('')
const saving = ref(false)

onMounted(async () => {
  try {
    form.value = await api.getDigestSchedule()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadFailed.value = true
    }
  }
})

const timeZones = computed(() => timeZoneOptions(form.value?.timeZone ?? 'UTC'))

async function save() {
  if (!form.value) {
    return
  }
  formError.value = ''
  errors.value = {}
  if (!/^([01]\d|2[0-3]):[0-5]\d$/.test(form.value.time)) {
    errors.value.time = t('mail.digest.timeInvalid')
    await focus('time')
    return
  }

  saving.value = true
  try {
    form.value = await api.setDigestSchedule(form.value)
    toast.success(t('mail.digest.saved'))
  } catch (failure) {
    if (failure instanceof ValidationError) {
      if (failure.has('time')) errors.value.time = t('mail.digest.timeInvalid')
      if (failure.has('timeZone')) errors.value.timeZone = t('mail.digest.timeZoneInvalid')
      if (failure.has('day')) errors.value.day = t('mail.digest.dayInvalid')
    }
    const field = (['day', 'time', 'timeZone'] as const).find((name) => errors.value[name])
    if (field) {
      await focus(field)
    } else if (!(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'mail.digest.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

async function focus(field: Field) {
  await nextTick()
  document.getElementById(`digest-${field === 'timeZone' ? 'time-zone' : field}`)?.focus()
}

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2'
</script>

<template>
  <section aria-labelledby="mail-digest-heading" data-testid="digest-schedule">
    <Card>
      <CardHeader>
        <CardTitle id="mail-digest-heading" as="h2" class="text-lg font-semibold">{{ t('mail.digest.heading') }}</CardTitle>
        <CardDescription class="max-w-prose">{{ t('mail.digest.intro') }}</CardDescription>
      </CardHeader>
      <CardContent>
        <Alert v-if="loadFailed" variant="destructive">
          <AlertDescription>{{ t('mail.digest.loadFailed') }}</AlertDescription>
        </Alert>
        <p v-else-if="!form" class="text-muted-foreground">{{ t('common.loading') }}</p>
        <form v-else class="grid max-w-3xl gap-5" novalidate data-testid="digest-form" @submit.prevent="save">
          <Alert v-if="formError" variant="destructive" role="alert">
            <AlertDescription>{{ formError }}</AlertDescription>
          </Alert>
          <div class="grid gap-5 sm:grid-cols-[12rem_9rem_1fr]">
            <FormField id="digest-day" v-slot="field" :label="t('mail.digest.day')" :error="errors.day">
              <select v-bind="field" v-model="form.day" :class="selectClass">
                <option v-for="day in scheduleDays" :key="day" :value="day">{{ t(`projects.schedule.day.${day}`) }}</option>
              </select>
            </FormField>
            <FormField id="digest-time" v-slot="field" :label="t('mail.digest.time')" :error="errors.time">
              <Input v-bind="field" v-model="form.time" type="time" step="60" class="h-9 w-36" />
            </FormField>
            <FormField id="digest-time-zone" v-slot="field" :label="t('mail.digest.timeZone')" :error="errors.timeZone">
              <select v-bind="field" v-model="form.timeZone" :class="selectClass">
                <option v-for="zone in timeZones" :key="zone" :value="zone">{{ zone }}</option>
              </select>
            </FormField>
          </div>
          <p class="text-muted-foreground max-w-prose text-sm">{{ t('mail.digest.note') }}</p>
          <Button type="submit" class="w-full sm:w-fit" :disabled="saving" data-testid="digest-save">
            {{ saving ? t('mail.saving') : t('mail.digest.save') }}
          </Button>
        </form>
      </CardContent>
    </Card>
  </section>
</template>
