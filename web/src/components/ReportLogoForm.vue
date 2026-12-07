<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue'
import { useLocaleFormats } from '@/lib/localeFormats'
import { toast } from 'vue-sonner'
import { UnauthorizedError, ValidationError, type ReportLogo } from '@/api'
import FormField from '@/components/form/FormField.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { commonErrorMessage } from '@/lib/errors'

/**
 * Uploads, replaces or removes a report logo and its text alternative: the installation's or one project's. The file
 * is sent as a data: address; the server checks it again and cleans an SVG, and the preview shows what it stored.
 */
const props = defineProps<{
  /** Prefix of the ids in the form, unique on the page. */
  idPrefix: string
  load: () => Promise<ReportLogo | null>
  save: (file: string | null, altText: string) => Promise<ReportLogo>
  remove: () => Promise<void>
}>()

const maxBytes = 256 * 1024
const maxAltText = 200
const accepted = ['image/png', 'image/svg+xml']

const { t, n } = useLocaleFormats()

const state = ref<'loading' | 'ready' | 'loadFailed'>('loading')
const logo = ref<ReportLogo | null>(null)
const altText = ref('')
const chosen = ref<string | null>(null)
const fileInput = ref<HTMLInputElement | null>(null)
const errors = ref<{ file?: string; altText?: string }>({})
const formError = ref('')
const busy = ref(false)

const fileId = computed(() => `${props.idPrefix}-file`)
const altId = computed(() => `${props.idPrefix}-alt`)

onMounted(async () => {
  try {
    logo.value = await props.load()
    altText.value = logo.value?.altText ?? ''
    state.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      state.value = 'loadFailed'
    }
  }
})

function readFile(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => resolve(String(reader.result))
    reader.onerror = () => reject(reader.error)
    reader.readAsDataURL(file)
  })
}

async function choose(event: Event) {
  const file = (event.target as HTMLInputElement).files?.[0]
  chosen.value = null
  errors.value = { ...errors.value, file: undefined }
  if (!file) {
    return
  }
  if (!accepted.includes(file.type)) {
    errors.value.file = t('appearance.logo.wrongType')
    return
  }
  if (file.size > maxBytes) {
    errors.value.file = t('appearance.logo.tooLarge', { size: n(maxBytes / 1024) })
    return
  }
  try {
    chosen.value = await readFile(file)
  } catch {
    errors.value.file = t('appearance.logo.unreadable')
  }
}

async function focusFirstError() {
  await nextTick()
  document.getElementById(errors.value.file ? fileId.value : altId.value)?.focus()
}

async function submit() {
  formError.value = ''
  const alt = altText.value.trim()
  const next: { file?: string; altText?: string } = {}
  if (errors.value.file) {
    next.file = errors.value.file
  } else if (!chosen.value && !logo.value) {
    next.file = t('appearance.logo.fileRequired')
  }
  if (!alt) {
    next.altText = t('appearance.logo.altRequired')
  } else if (alt.length > maxAltText) {
    next.altText = t('appearance.logo.altTooLong', { max: n(maxAltText) })
  }
  errors.value = next
  if (next.file || next.altText) {
    await focusFirstError()
    return
  }

  busy.value = true
  try {
    logo.value = await props.save(chosen.value, alt)
    altText.value = logo.value.altText
    chosen.value = null
    if (fileInput.value) {
      fileInput.value.value = ''
    }
    toast.success(t('appearance.logo.saved'))
  } catch (failure) {
    if (failure instanceof ValidationError && (failure.has('file') || failure.has('altText'))) {
      errors.value = {
        file: failure.has('file') ? t('appearance.logo.rejected') : undefined,
        altText: failure.has('altText') ? t('appearance.logo.altRequired') : undefined,
      }
      await focusFirstError()
    } else if (!(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'appearance.logo.saveFailed')
    }
  } finally {
    busy.value = false
  }
}

async function removeLogo() {
  formError.value = ''
  busy.value = true
  try {
    await props.remove()
    logo.value = null
    altText.value = ''
    errors.value = {}
    toast.success(t('appearance.logo.removed'))
    await nextTick()
    document.getElementById(fileId.value)?.focus()
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'appearance.logo.removeFailed')
    }
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <p v-if="state === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
  <Alert v-else-if="state === 'loadFailed'" variant="destructive">
    <AlertDescription>{{ t('appearance.logo.loadFailed') }}</AlertDescription>
  </Alert>
  <form v-else class="grid max-w-3xl gap-4" novalidate :data-testid="`${idPrefix}-form`" @submit.prevent="submit">
    <Alert v-if="formError" variant="destructive" role="alert">
      <AlertDescription>{{ formError }}</AlertDescription>
    </Alert>

    <div v-if="logo" class="grid gap-2">
      <p class="text-sm font-medium">{{ t('appearance.logo.current') }}</p>
      <!-- Reports are white, so the logo is shown on white in either theme. -->
      <div class="w-fit rounded-md border bg-white p-3">
        <img :src="logo.file" :alt="logo.altText" class="block max-h-16 w-auto max-w-64" :data-testid="`${idPrefix}-preview`" />
      </div>
    </div>
    <p v-else class="text-muted-foreground text-sm">{{ t('appearance.logo.none') }}</p>

    <FormField
      :id="fileId"
      v-slot="field"
      :label="logo ? t('appearance.logo.replace') : t('appearance.logo.file')"
      :hint="t('appearance.logo.fileHint', { size: n(maxBytes / 1024) })"
      :error="errors.file"
    >
      <input
        v-bind="field"
        ref="fileInput"
        type="file"
        accept="image/png,image/svg+xml,.png,.svg"
        class="border-input focus-visible:ring-ring file:bg-secondary file:text-secondary-foreground min-h-9 w-full rounded-md border px-2 py-1.5 text-sm outline-hidden file:mr-3 file:rounded file:border-0 file:px-2 file:py-1 focus-visible:ring-2"
        :data-testid="`${idPrefix}-file`"
        @change="choose"
      />
    </FormField>

    <FormField :id="altId" v-slot="field" :label="t('appearance.logo.alt')" :hint="t('appearance.logo.altHint')" :error="errors.altText">
      <Input v-bind="field" v-model="altText" class="h-9" autocomplete="off" :maxlength="maxAltText" />
    </FormField>

    <div class="flex flex-wrap gap-3">
      <Button type="submit" :disabled="busy" :data-testid="`${idPrefix}-save`">{{ t('appearance.logo.save') }}</Button>
      <Button v-if="logo" type="button" variant="outline" :disabled="busy" :data-testid="`${idPrefix}-remove`" @click="removeLogo">
        {{ t('appearance.logo.remove') }}
      </Button>
    </div>
  </form>
</template>
