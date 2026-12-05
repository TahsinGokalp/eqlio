<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import { api, type DigestSchedule, type NotificationSettings, type ProjectSummary } from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { locales } from '@/i18n'
import { commonErrorMessage } from '@/lib/errors'

/** The signed-in user's e-mails: about issues and the weekly digest, on or off, and their language. */
const open = defineModel<boolean>('open', { required: true })
const emit = defineEmits<{ closed: [] }>()

const { t } = useI18n()

const issues = ref(true)
const language = ref<NotificationSettings['language']>('en')
const digest = ref(false)
const digestWhenQuiet = ref<string[]>([])
const scope = ref<'all' | 'chosen'>('all')
const chosen = ref<string[]>([])
const projects = ref<ProjectSummary[]>([])
const mailConfigured = ref(false)
const schedule = ref<DigestSchedule | null>(null)
const projectsError = ref('')
const loaded = ref(false)
const saving = ref(false)
const failure = ref('')

const scopeModel = computed({
  get: () => scope.value as string,
  set: (value: string) => {
    scope.value = value as 'all' | 'chosen'
    projectsError.value = ''
  },
})
const scopeOptions = computed(() => [
  { value: 'all', label: t('shell.notificationSettings.digestAll') },
  { value: 'chosen', label: t('shell.notificationSettings.digestChosen') },
])
const projectOptions = computed(() => projects.value.map((project) => ({ value: project.id, label: project.name })))
const scheduleText = computed(() =>
  schedule.value
    ? t('shell.notificationSettings.digestSchedule', {
        day: t(`projects.schedule.day.${schedule.value.day}`),
        time: schedule.value.time,
        zone: schedule.value.timeZone,
      })
    : '',
)

const languages = locales.map((locale) => ({ value: locale.code, label: locale.name }))

watch(open, async (value) => {
  if (!value) {
    return
  }
  loaded.value = false
  failure.value = ''
  try {
    const settings = await api.getNotificationSettings()
    issues.value = settings.issues
    language.value = settings.language
    digest.value = settings.digest
    digestWhenQuiet.value = settings.digestWhenQuiet ? ['yes'] : []
    scope.value = settings.digestProjects.length ? 'chosen' : 'all'
    chosen.value = [...settings.digestProjects]
    mailConfigured.value = settings.mailConfigured
    schedule.value = settings.schedule
    projectsError.value = ''
    // The digest is hidden until the installation has a mail server.
    projects.value = settings.mailConfigured ? await api.listProjects() : []
    loaded.value = true
  } catch (error) {
    failure.value = commonErrorMessage(error, t, 'shell.notificationSettings.loadFailed')
  }
})

async function save() {
  if (saving.value || !loaded.value) {
    return
  }
  projectsError.value = ''
  if (mailConfigured.value && digest.value && scope.value === 'chosen' && chosen.value.length === 0) {
    projectsError.value = t('shell.notificationSettings.digestProjectsRequired')
    document.getElementById('notify-digest-projects')?.focus()
    return
  }
  saving.value = true
  failure.value = ''
  try {
    await api.setNotificationSettings(
      mailConfigured.value
        ? {
            issues: issues.value,
            language: language.value,
            digest: digest.value,
            digestWhenQuiet: digestWhenQuiet.value.length > 0,
            digestProjects: scope.value === 'chosen' ? chosen.value : [],
          }
        : { issues: issues.value, language: language.value },
    )
    open.value = false
    toast.success(t('shell.notificationSettings.saved'))
  } catch (error) {
    failure.value = commonErrorMessage(error, t, 'shell.notificationSettings.failed')
  } finally {
    saving.value = false
  }
}

function closeAutoFocus(event: Event) {
  event.preventDefault()
  emit('closed')
}

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2'
</script>

<template>
  <Dialog v-model:open="open">
    <DialogContent class="max-h-[calc(100dvh-2rem)] overflow-y-auto sm:max-w-md" data-testid="notification-settings" @close-auto-focus="closeAutoFocus">
      <form class="grid gap-4" novalidate @submit.prevent="save">
        <DialogHeader>
          <DialogTitle>{{ t('shell.notificationSettings.title') }}</DialogTitle>
          <DialogDescription>{{ t('shell.notificationSettings.intro') }}</DialogDescription>
        </DialogHeader>

        <Alert v-if="failure" variant="destructive" role="alert">
          <AlertDescription>{{ failure }}</AlertDescription>
        </Alert>

        <template v-if="loaded">
          <label class="flex min-h-6 cursor-pointer items-start gap-2 text-sm">
            <input
              v-model="issues"
              type="checkbox"
              class="accent-primary focus-visible:ring-ring mt-0.5 size-4 shrink-0 outline-hidden focus-visible:ring-3"
              data-testid="notify-issues"
            />
            <span>{{ t('shell.notificationSettings.issues') }}</span>
          </label>
          <div class="grid gap-2">
            <label for="notify-language" class="text-sm font-medium">{{ t('shell.notificationSettings.language') }}</label>
            <select id="notify-language" v-model="language" :class="selectClass" :disabled="!issues && !digest">
              <option v-for="option in languages" :key="option.value" :value="option.value" :lang="option.value">{{ option.label }}</option>
            </select>
          </div>
          <fieldset v-if="mailConfigured" class="grid gap-3" data-testid="digest-settings">
            <legend class="mb-2 text-sm font-medium">{{ t('shell.notificationSettings.digestHeading') }}</legend>
            <label class="flex min-h-6 cursor-pointer items-start gap-2 text-sm">
              <input
                v-model="digest"
                type="checkbox"
                class="accent-primary focus-visible:ring-ring mt-0.5 size-4 shrink-0 outline-hidden focus-visible:ring-3"
                aria-describedby="notify-digest-hint"
                data-testid="notify-digest"
              />
              <span>{{ t('shell.notificationSettings.digest') }}</span>
            </label>
            <p id="notify-digest-hint" class="text-muted-foreground text-sm" data-testid="digest-schedule-text">
              {{ scheduleText }} {{ t('shell.notificationSettings.digestHint') }}
            </p>
            <template v-if="digest">
              <ChoiceGroup
                id="notify-digest-quiet"
                v-model="digestWhenQuiet"
                type="checkbox"
                :legend="t('shell.notificationSettings.digestQuietLegend')"
                :options="[{ value: 'yes', label: t('shell.notificationSettings.digestWhenQuiet') }]"
              />
              <ChoiceGroup
                id="notify-digest-scope"
                v-model="scopeModel"
                type="radio"
                :legend="t('shell.notificationSettings.digestProjects')"
                :options="scopeOptions"
              />
              <div v-if="scope === 'chosen'" class="max-h-48 overflow-y-auto rounded-md border p-3">
                <ChoiceGroup
                  v-if="projectOptions.length"
                  id="notify-digest-projects"
                  v-model="chosen"
                  type="checkbox"
                  :legend="t('shell.notificationSettings.digestProjectList')"
                  :options="projectOptions"
                  :error="projectsError"
                />
                <p v-else class="text-muted-foreground text-sm">{{ t('shell.notificationSettings.digestNoProjects') }}</p>
              </div>
            </template>
          </fieldset>
        </template>
        <p v-else-if="!failure" class="text-muted-foreground text-sm">{{ t('common.loading') }}</p>

        <DialogFooter>
          <Button type="button" variant="outline" @click="open = false">{{ t('common.cancel') }}</Button>
          <Button type="submit" :disabled="saving || !loaded">{{ t('shell.notificationSettings.save') }}</Button>
        </DialogFooter>
      </form>
    </DialogContent>
  </Dialog>
</template>
