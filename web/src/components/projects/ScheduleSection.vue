<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import {
  api,
  scheduleDays,
  scheduleFrequencies,
  ValidationError,
  type ProjectDetail,
  type ProjectSchedule,
  type ScheduleInput,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { commonErrorMessage } from '@/lib/errors'

/** When the project's site is scanned on its own: the next and last run, and the form that sets it. */
const props = defineProps<{ project: ProjectDetail }>()
const emit = defineEmits<{ saved: [schedule: ProjectSchedule] }>()

const { t, locale } = useI18n()

const status = computed<ProjectSchedule>(
  () => props.project.schedule ?? { schedule: null, nextRunAt: null, lastRunAt: null, lastOutcome: null, lastScanId: null },
)

function browserTimeZone() {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC'
  } catch {
    return 'UTC'
  }
}

function formOf(saved: ProjectSchedule['schedule']): ScheduleInput {
  return saved
    ? { ...saved, days: [...saved.days] }
    : { frequency: 'off', days: ['monday'], dayOfMonth: 1, time: '03:00', timeZone: browserTimeZone() }
}

const form = ref<ScheduleInput>(formOf(status.value.schedule))
// The project page reloads the project now and then; only a real change of the saved schedule replaces the form.
watch(
  () => JSON.stringify(status.value.schedule),
  () => {
    form.value = formOf(status.value.schedule)
  },
)

const timeZones = computed(() => {
  let zones: string[] = []
  try {
    zones = Intl.supportedValuesOf('timeZone')
  } catch {
    zones = []
  }
  return [...new Set(['UTC', form.value.timeZone, browserTimeZone(), ...zones])].sort((a, b) =>
    a === 'UTC' ? -1 : b === 'UTC' ? 1 : a.localeCompare(b),
  )
})

const frequency = computed({
  get: () => form.value.frequency as string,
  set: (value: string) => {
    form.value.frequency = value as ScheduleInput['frequency']
    errors.value = {}
  },
})
const days = computed({
  get: () => form.value.days as string[],
  set: (value: string[]) => {
    form.value.days = value as ScheduleInput['days']
    errors.value.days = ''
  },
})

const frequencyOptions = computed(() =>
  ['off', ...scheduleFrequencies].map((value) => ({ value, label: t(`projects.schedule.frequency.${value}`) })),
)
const dayOptions = computed(() => scheduleDays.map((value) => ({ value, label: t(`projects.schedule.day.${value}`) })))
const monthDays = Array.from({ length: 28 }, (_, index) => index + 1)

/** A moment in the schedule's own time zone, which the schedule is set in, with the zone's name. */
function inZone(iso: string, timeZone: string) {
  const text = new Intl.DateTimeFormat(locale.value, { dateStyle: 'full', timeStyle: 'short', timeZone }).format(new Date(iso))
  return `${text} (${timeZone})`
}

const summary = computed(() => {
  const schedule = status.value.schedule
  if (!schedule) {
    return t('projects.schedule.off')
  }
  const values = { time: schedule.time, zone: schedule.timeZone }
  if (schedule.frequency === 'weekly') {
    return t('projects.schedule.summary.weekly', {
      ...values,
      days: schedule.days.map((day) => t(`projects.schedule.day.${day}`)).join(', '),
    })
  }
  if (schedule.frequency === 'monthly') {
    return schedule.dayOfMonth === 0
      ? t('projects.schedule.summary.monthlyLast', values)
      : t('projects.schedule.summary.monthly', { ...values, day: schedule.dayOfMonth })
  }
  return t('projects.schedule.summary.daily', values)
})

const saving = ref(false)
const formError = ref('')
const errors = ref<Partial<Record<'days' | 'time' | 'timeZone' | 'dayOfMonth', string>>>({})

async function save() {
  formError.value = ''
  errors.value = {}
  if (form.value.frequency === 'weekly' && form.value.days.length === 0) {
    errors.value.days = t('projects.schedule.daysRequired')
  }
  if (form.value.frequency !== 'off' && !/^([01]\d|2[0-3]):[0-5]\d$/.test(form.value.time)) {
    errors.value.time = t('projects.schedule.timeInvalid')
  }
  if (await focusFirstError()) {
    return
  }

  saving.value = true
  try {
    const saved = await api.updateProjectSchedule(props.project.id, form.value)
    form.value = formOf(saved.schedule)
    emit('saved', saved)
    toast.success(saved.schedule ? t('projects.schedule.saved') : t('projects.schedule.turnedOff'))
  } catch (failure) {
    if (failure instanceof ValidationError) {
      for (const field of ['days', 'dayOfMonth', 'time', 'timeZone'] as const) {
        if (failure.has(field)) {
          errors.value[field] = t(`projects.schedule.invalid.${field}`)
        }
      }
    }
    if (!(await focusFirstError())) {
      formError.value = commonErrorMessage(failure, t, 'projects.schedule.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

/** Moves focus to the first field with an error; false when there is none. */
async function focusFirstError() {
  const field = (['days', 'dayOfMonth', 'time', 'timeZone'] as const).find((name) => errors.value[name])
  if (!field) {
    return false
  }
  await nextTick()
  document.getElementById(`schedule-${field === 'dayOfMonth' ? 'day-of-month' : field === 'timeZone' ? 'time-zone' : field}`)?.focus()
  return true
}

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 sm:w-64'
</script>

<template>
  <section aria-labelledby="schedule-heading" data-testid="schedule-section">
    <Card>
      <CardHeader>
        <CardTitle id="schedule-heading" as="h2" class="text-lg font-semibold">{{ t('projects.schedule.heading') }}</CardTitle>
        <CardDescription class="max-w-3xl">{{ t('projects.schedule.intro') }}</CardDescription>
      </CardHeader>
      <CardContent class="grid gap-6">
        <dl class="grid gap-x-6 gap-y-3 text-sm sm:grid-cols-[max-content_1fr]" data-testid="schedule-status">
          <dt class="text-muted-foreground">{{ t('projects.schedule.current') }}</dt>
          <dd data-testid="schedule-summary">{{ summary }}</dd>
          <template v-if="status.schedule && status.nextRunAt">
            <dt class="text-muted-foreground">{{ t('projects.schedule.next') }}</dt>
            <dd data-testid="schedule-next">{{ inZone(status.nextRunAt, status.schedule.timeZone) }}</dd>
          </template>
          <dt class="text-muted-foreground">{{ t('projects.schedule.last') }}</dt>
          <dd data-testid="schedule-last">
            <template v-if="status.lastRunAt">
              {{ inZone(status.lastRunAt, status.schedule?.timeZone ?? browserTimeZone()) }}:
              {{ status.lastOutcome === 'skipped' ? t('projects.schedule.skipped') : t('projects.schedule.started') }}
              <RouterLink
                v-if="status.lastScanId"
                :to="{ name: 'scan', params: { id: status.lastScanId } }"
                class="text-primary underline underline-offset-4"
                data-testid="schedule-last-scan"
              >
                {{ status.lastOutcome === 'skipped' ? t('projects.schedule.openRunning') : t('projects.schedule.openScan') }}
              </RouterLink>
            </template>
            <template v-else>{{ t('projects.schedule.never') }}</template>
          </dd>
        </dl>

        <form class="grid max-w-3xl gap-5" novalidate aria-labelledby="schedule-form-heading" @submit.prevent="save">
          <h3 id="schedule-form-heading" class="font-medium">{{ t('projects.schedule.formHeading') }}</h3>
          <ChoiceGroup
            id="schedule-frequency"
            v-model="frequency"
            type="radio"
            :legend="t('projects.schedule.frequencyLegend')"
            :options="frequencyOptions"
          />

          <ChoiceGroup
            v-if="form.frequency === 'weekly'"
            id="schedule-days"
            v-model="days"
            type="checkbox"
            :legend="t('projects.schedule.days')"
            :options="dayOptions"
            :error="errors.days"
          />

          <FormField
            v-if="form.frequency === 'monthly'"
            id="schedule-day-of-month"
            v-slot="field"
            :label="t('projects.schedule.dayOfMonth')"
            :hint="t('projects.schedule.dayOfMonthHint')"
            :error="errors.dayOfMonth"
          >
            <select v-bind="field" v-model.number="form.dayOfMonth" :class="selectClass">
              <option v-for="day in monthDays" :key="day" :value="day">{{ day }}</option>
              <option :value="0">{{ t('projects.schedule.lastDay') }}</option>
            </select>
          </FormField>

          <template v-if="form.frequency !== 'off'">
            <FormField id="schedule-time" v-slot="field" :label="t('projects.schedule.time')" :error="errors.time">
              <Input v-bind="field" v-model="form.time" type="time" step="60" class="h-9 w-36" />
            </FormField>

            <FormField
              id="schedule-time-zone"
              v-slot="field"
              :label="t('projects.schedule.timeZone')"
              :hint="t('projects.schedule.timeZoneHint')"
              :error="errors.timeZone"
            >
              <select v-bind="field" v-model="form.timeZone" :class="selectClass.replace('sm:w-64', 'sm:w-96')">
                <option v-for="zone in timeZones" :key="zone" :value="zone">{{ zone }}</option>
              </select>
            </FormField>

            <p class="text-muted-foreground text-sm">{{ t('projects.schedule.overlapNote') }}</p>
          </template>

          <Alert v-if="formError" variant="destructive" role="alert">
            <AlertDescription>{{ formError }}</AlertDescription>
          </Alert>
          <Button type="submit" class="w-full sm:w-fit" :disabled="saving" data-testid="schedule-save">
            {{ saving ? t('projects.form.saving') : t('projects.schedule.save') }}
          </Button>
        </form>
      </CardContent>
    </Card>
  </section>
</template>
