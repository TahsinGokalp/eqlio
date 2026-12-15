<script setup lang="ts">
import { CopyIcon } from '@lucide/vue'
import { computed, nextTick, ref, useId, watch } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { toast } from 'vue-sonner'
import { api, ConflictError, ValidationError, type CreatedReportShare, type SharedTarget } from '@/api'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { commonErrorMessage } from '@/lib/errors'

/**
 * Creates a read-only link to one ready report (or the listening page of a confirmed audio version) for someone
 * without an account, with a lifetime and an optional password, and shows the link once.
 */
const props = defineProps<{
  report: SharedTarget
  language: string
  date: string
  defaultDays: number
  maxDays: number
}>()
const open = defineModel<boolean>('open', { required: true })
const emit = defineEmits<{ created: [share: CreatedReportShare] }>()

const { t, d } = useLocaleFormats()
const id = useId()

const days = ref(props.defaultDays)
const password = ref('')
const creating = ref(false)
const error = ref('')
const daysError = ref('')
const passwordError = ref('')
const created = ref<CreatedReportShare | null>(null)

/** The dialog's texts: an audio version's, or a report's. */
const texts = computed(() => ('audioVersionId' in props.report ? 'audioVersions.share' : 'reports.share'))

const link = computed(() => (created.value ? (created.value.url ?? window.location.origin + created.value.path) : ''))

watch(open, (value) => {
  if (value) {
    days.value = props.defaultDays
    password.value = ''
    error.value = ''
    daysError.value = ''
    passwordError.value = ''
    created.value = null
  }
})

async function create() {
  error.value = ''
  daysError.value = ''
  passwordError.value = ''
  const lifetime = Number(days.value)
  if (!Number.isInteger(lifetime) || lifetime < 1 || lifetime > props.maxDays) {
    daysError.value = t('reports.share.daysInvalid', { max: props.maxDays })
  }
  if (password.value !== '' && password.value.length < 8) {
    passwordError.value = t('reports.share.passwordTooShort')
  }
  if (daysError.value || passwordError.value) {
    await nextTick()
    document.getElementById(daysError.value ? `${id}-days` : `${id}-password`)?.focus()
    return
  }

  creating.value = true
  try {
    created.value = await api.createReportShare(props.report, lifetime, password.value)
    emit('created', created.value)
    await nextTick()
    document.getElementById(`${id}-link`)?.focus()
  } catch (failure) {
    if (failure instanceof ConflictError) {
      error.value = t(
        failure.problem.code === 'sharingDisabled'
          ? 'reports.share.disabled'
          : failure.problem.code === 'notConfirmed'
            ? 'audioVersions.share.notConfirmed'
            : 'reports.share.notReady',
      )
    } else if (failure instanceof ValidationError) {
      error.value = t('reports.share.createFailed')
    } else {
      error.value = commonErrorMessage(failure, t, 'reports.share.createFailed')
    }
  } finally {
    creating.value = false
  }
}

async function copy() {
  try {
    await navigator.clipboard.writeText(link.value)
    toast.success(t('reports.share.copied'))
  } catch {
    toast.error(t('reports.share.copyFailed'))
  }
}
</script>

<template>
  <Dialog v-model:open="open">
    <DialogContent class="sm:max-w-lg" data-testid="share-report-dialog">
      <DialogHeader>
        <DialogTitle>{{ t(`${texts}.title`) }}</DialogTitle>
        <DialogDescription>{{ t(`${texts}.body`, { language, date }) }}</DialogDescription>
      </DialogHeader>

      <template v-if="created">
        <Alert data-testid="created-share">
          <AlertTitle>{{ t('reports.share.createdTitle') }}</AlertTitle>
          <AlertDescription class="grid gap-3">
            <p>{{ t('reports.share.createdBody', { date: d(new Date(created.share.expiresAt), { dateStyle: 'long' }) }) }}</p>
            <div class="grid gap-2">
              <label :for="`${id}-link`" class="text-foreground text-sm font-medium">{{ t('reports.share.link') }}</label>
              <Input
                :id="`${id}-link`"
                :model-value="link"
                readonly
                spellcheck="false"
                class="h-9 font-mono"
                data-testid="share-link"
                @focus="($event.target as HTMLInputElement).select()"
              />
            </div>
            <Button type="button" variant="outline" class="w-fit" data-testid="copy-share-link" @click="copy">
              <CopyIcon aria-hidden="true" />
              {{ t('reports.share.copy') }}
            </Button>
            <p v-if="created.share.hasPassword">{{ t('reports.share.passwordReminder') }}</p>
          </AlertDescription>
        </Alert>
        <DialogFooter>
          <Button type="button" data-testid="share-done" @click="open = false">{{ t('reports.share.done') }}</Button>
        </DialogFooter>
      </template>

      <form v-else class="grid gap-4" novalidate @submit.prevent="create">
        <p class="text-sm">{{ t(`${texts}.scope`) }}</p>
        <div class="grid gap-2">
          <label :for="`${id}-days`" class="text-sm font-medium">{{ t('reports.share.days') }}</label>
          <Input
            :id="`${id}-days`"
            v-model="days"
            type="number"
            inputmode="numeric"
            min="1"
            :max="maxDays"
            required
            class="h-9 w-32"
            :aria-invalid="daysError ? 'true' : undefined"
            :aria-describedby="daysError ? `${id}-days-hint ${id}-days-error` : `${id}-days-hint`"
            data-testid="share-days"
          />
          <p :id="`${id}-days-hint`" class="text-muted-foreground text-sm">{{ t('reports.share.daysHint', { max: maxDays }) }}</p>
          <p v-if="daysError" :id="`${id}-days-error`" class="text-destructive text-sm">{{ daysError }}</p>
        </div>
        <div class="grid gap-2">
          <label :for="`${id}-password`" class="text-sm font-medium">{{ t('reports.share.password') }}</label>
          <Input
            :id="`${id}-password`"
            v-model="password"
            type="password"
            autocomplete="new-password"
            maxlength="200"
            class="h-9"
            :aria-invalid="passwordError ? 'true' : undefined"
            :aria-describedby="passwordError ? `${id}-password-hint ${id}-password-error` : `${id}-password-hint`"
            data-testid="share-password"
          />
          <p :id="`${id}-password-hint`" class="text-muted-foreground text-sm">{{ t('reports.share.passwordHint') }}</p>
          <p v-if="passwordError" :id="`${id}-password-error`" class="text-destructive text-sm">{{ passwordError }}</p>
        </div>

        <Alert v-if="error" variant="destructive" role="alert">
          <AlertDescription>{{ error }}</AlertDescription>
        </Alert>

        <DialogFooter>
          <Button type="button" variant="outline" data-testid="share-cancel" @click="open = false">{{ t('common.cancel') }}</Button>
          <Button type="submit" :disabled="creating" data-testid="share-create">
            {{ creating ? t('reports.share.creating') : t('reports.share.create') }}
          </Button>
        </DialogFooter>
      </form>
    </DialogContent>
  </Dialog>
</template>
