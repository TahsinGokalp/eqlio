<script setup lang="ts">
import { ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import { api, type NotificationSettings } from '@/api'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { commonErrorMessage } from '@/lib/errors'

/** The signed-in user's e-mails about issues: on or off, and their language. */
const open = defineModel<boolean>('open', { required: true })
const emit = defineEmits<{ closed: [] }>()

const { t } = useI18n()

const issues = ref(true)
const language = ref<NotificationSettings['language']>('en')
const loaded = ref(false)
const saving = ref(false)
const failure = ref('')

const languages: { value: NotificationSettings['language']; label: string }[] = [
  { value: 'en', label: 'English' },
  { value: 'tr', label: 'Türkçe' },
  { value: 'de', label: 'Deutsch' },
]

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
    loaded.value = true
  } catch (error) {
    failure.value = commonErrorMessage(error, t, 'shell.notificationSettings.loadFailed')
  }
})

async function save() {
  if (saving.value || !loaded.value) {
    return
  }
  saving.value = true
  failure.value = ''
  try {
    await api.setNotificationSettings({ issues: issues.value, language: language.value })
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
    <DialogContent class="sm:max-w-md" data-testid="notification-settings" @close-auto-focus="closeAutoFocus">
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
            <select id="notify-language" v-model="language" :class="selectClass" :disabled="!issues">
              <option v-for="option in languages" :key="option.value" :value="option.value" :lang="option.value">{{ option.label }}</option>
            </select>
          </div>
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
