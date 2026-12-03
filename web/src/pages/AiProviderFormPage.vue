<script setup lang="ts">
import { ArrowLeftIcon } from '@lucide/vue'
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import { api, UnauthorizedError, ValidationError, NotFoundError, type AiProvider, type AiProviderInput, type AiProviderKind } from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { FieldGroup } from '@/components/ui/field'
import { Input } from '@/components/ui/input'
import { commonErrorMessage } from '@/lib/errors'
import { useDocumentTitle } from '@/lib/documentTitle'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()

const limits = {
  nameMaxLength: 100,
  apiKeyMaxLength: 4096,
  minTimeout: 5,
  maxTimeout: 600,
  maxRetries: 5,
  maxConcurrency: 20,
} as const

const fields = ['name', 'kind', 'baseUrl', 'apiKey', 'timeoutSeconds', 'maxRetries', 'maxConcurrency'] as const
type Field = (typeof fields)[number]

interface Form {
  name: string
  kind: AiProviderKind
  baseUrl: string
  apiKey: string
  removeKey: string[]
  timeoutSeconds: string | number
  maxRetries: string | number
  maxConcurrency: string | number
}

const editing = computed(() => route.name === 'ai-provider-edit')
const providerId = computed(() => (editing.value ? String(route.params.id) : null))

const form = ref<Form>(toForm())
const existing = ref<AiProvider | null>(null)
useDocumentTitle(() => existing.value?.name)
const errors = ref<Partial<Record<Field, string>>>({})
const formError = ref('')
const saving = ref(false)
const loadState = ref<'loading' | 'ready' | 'notFound' | 'loadFailed'>(editing.value ? 'loading' : 'ready')

const kindOptions = computed(() => [
  { value: 'openAiCompatible', label: t('ai.kind.openAiCompatible') },
  { value: 'anthropic', label: t('ai.kind.anthropic') },
])
const removeKeyOptions = computed(() => [{ value: 'remove', label: t('ai.form.removeKey') }])

function toForm(provider?: AiProvider): Form {
  return {
    name: provider?.name ?? '',
    kind: provider?.kind ?? 'openAiCompatible',
    baseUrl: provider?.baseUrl ?? '',
    apiKey: '',
    removeKey: [],
    timeoutSeconds: String(provider?.timeoutSeconds ?? 60),
    maxRetries: String(provider?.maxRetries ?? 2),
    maxConcurrency: String(provider?.maxConcurrency ?? 2),
  }
}

async function load() {
  if (!providerId.value) {
    form.value = toForm()
    existing.value = null
    loadState.value = 'ready'
    return
  }

  loadState.value = 'loading'
  try {
    const settings = await api.getAiSettings()
    const provider = settings.providers.find((p) => p.id === providerId.value)
    if (!provider) {
      loadState.value = 'notFound'
      return
    }
    existing.value = provider
    form.value = toForm(provider)
    loadState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

watch(() => route.fullPath, load, { immediate: true })

function wholeNumber(input: string | number, min: number, max: number): number | null {
  const value = String(input)
  if (!/^\d+$/.test(value.trim())) {
    return null
  }
  const number = Number(value)
  return number >= min && number <= max ? number : null
}

function validate(): Partial<Record<Field, string>> {
  const result: Partial<Record<Field, string>> = {}
  const name = form.value.name.trim()
  if (!name) {
    result.name = t('ai.form.errors.nameRequired')
  } else if (name.length > limits.nameMaxLength) {
    result.name = t('ai.form.errors.nameTooLong', { max: limits.nameMaxLength })
  }

  const baseUrl = form.value.baseUrl.trim()
  const needsUrl = form.value.kind === 'openAiCompatible'
  if ((needsUrl || baseUrl) && !/^https?:\/\/[^\s?#@]+$/i.test(baseUrl)) {
    result.baseUrl = t('ai.form.errors.baseUrl')
  }

  const key = form.value.apiKey.trim()
  if (key.length > limits.apiKeyMaxLength || /[\u0000-\u001f\u007f]/.test(key)) {
    result.apiKey = t('ai.form.errors.apiKey', { max: limits.apiKeyMaxLength })
  } else if (keyNeededAgain()) {
    result.apiKey = t('ai.form.errors.apiKeyAgain')
  }

  if (wholeNumber(form.value.timeoutSeconds, limits.minTimeout, limits.maxTimeout) === null) {
    result.timeoutSeconds = t('ai.form.errors.timeout', { min: limits.minTimeout, max: limits.maxTimeout })
  }
  if (wholeNumber(form.value.maxRetries, 0, limits.maxRetries) === null) {
    result.maxRetries = t('ai.form.errors.retries', { max: limits.maxRetries })
  }
  if (wholeNumber(form.value.maxConcurrency, 1, limits.maxConcurrency) === null) {
    result.maxConcurrency = t('ai.form.errors.concurrency', { max: limits.maxConcurrency })
  }
  return result
}

/** A stored key is only sent to the address and type it was entered for (the API refuses to keep it otherwise). */
function keyNeededAgain(): boolean {
  const stored = existing.value
  if (!stored?.hasApiKey || form.value.apiKey.trim() || form.value.removeKey.includes('remove')) {
    return false
  }
  const address = form.value.baseUrl.trim().replace(/\/+$/, '')
  return form.value.kind !== stored.kind || (address !== '' && address.toLowerCase() !== stored.baseUrl.toLowerCase())
}

function fromServer(fieldErrors: Record<string, string[]>): Partial<Record<Field, string>> {
  const result: Partial<Record<Field, string>> = {}
  for (const [field, messages] of Object.entries(fieldErrors)) {
    switch (field) {
      case 'name':
        result.name = messages.some((m) => m.includes('Another provider'))
          ? t('ai.form.errors.nameTaken')
          : t('ai.form.errors.nameRequired')
        break
      case 'kind':
        result.kind = t('ai.form.errors.kind')
        break
      case 'baseUrl':
        result.baseUrl = t('ai.form.errors.baseUrl')
        break
      case 'apiKey':
        result.apiKey = messages.some((m) => m.startsWith('Enter the key again'))
          ? t('ai.form.errors.apiKeyAgain')
          : t('ai.form.errors.apiKey', { max: limits.apiKeyMaxLength })
        break
      case 'timeoutSeconds':
        result.timeoutSeconds = t('ai.form.errors.timeout', { min: limits.minTimeout, max: limits.maxTimeout })
        break
      case 'maxRetries':
        result.maxRetries = t('ai.form.errors.retries', { max: limits.maxRetries })
        break
      case 'maxConcurrency':
        result.maxConcurrency = t('ai.form.errors.concurrency', { max: limits.maxConcurrency })
        break
    }
  }
  return result
}

async function focusFirstError() {
  await nextTick()
  const first = fields.find((field) => errors.value[field])
  if (first) {
    document.getElementById(`ai-provider-${first}`)?.focus()
  }
}

function toInput(): AiProviderInput {
  const input: AiProviderInput = {
    name: form.value.name.trim(),
    kind: form.value.kind,
    baseUrl: form.value.baseUrl.trim(),
    timeoutSeconds: Number(form.value.timeoutSeconds),
    maxRetries: Number(form.value.maxRetries),
    maxConcurrency: Number(form.value.maxConcurrency),
  }
  const key = form.value.apiKey.trim()
  if (key) {
    input.apiKey = key
  } else if (form.value.removeKey.includes('remove')) {
    input.apiKey = ''
  }
  return input
}

async function submit() {
  formError.value = ''
  errors.value = validate()
  if (Object.keys(errors.value).length > 0) {
    await focusFirstError()
    return
  }

  saving.value = true
  try {
    const input = toInput()
    if (providerId.value) {
      await api.updateAiProvider(providerId.value, input)
    } else {
      await api.createAiProvider(input)
    }
    // The key is gone from the page as soon as it is saved.
    form.value.apiKey = ''
    toast.success(t(providerId.value ? 'ai.form.saved' : 'ai.form.created'))
    await router.push({ name: 'ai-settings' })
  } catch (failure) {
    if (failure instanceof ValidationError) {
      errors.value = fromServer(failure.fields)
      if (Object.keys(errors.value).length === 0) {
        formError.value = t('ai.form.failed')
      }
      await focusFirstError()
    } else if (failure instanceof NotFoundError) {
      loadState.value = 'notFound'
    } else {
      formError.value = commonErrorMessage(failure, t, 'ai.form.failed')
    }
  } finally {
    saving.value = false
  }
}

const apiKeyHint = computed(() => {
  if (existing.value?.apiKeyUnreadable) {
    return t('ai.form.apiKeyHintUnreadable')
  }
  return existing.value?.hasApiKey ? t('ai.form.apiKeyHintStored') : t('ai.form.apiKeyHint')
})
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <RouterLink
      :to="{ name: 'ai-settings' }"
      class="text-primary inline-flex min-h-6 w-fit items-center gap-1 text-sm underline underline-offset-4"
    >
      <ArrowLeftIcon class="size-4" aria-hidden="true" />
      {{ t('ai.form.back') }}
    </RouterLink>

    <PageHeading>{{ editing ? t('ai.form.editTitle') : t('ai.form.createTitle') }}</PageHeading>

    <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <Alert v-else-if="loadState === 'notFound' || loadState === 'loadFailed'" variant="destructive">
      <AlertDescription>{{ loadState === 'notFound' ? t('ai.form.notFound') : t('ai.loadFailed') }}</AlertDescription>
    </Alert>

    <form v-else class="grid gap-6" novalidate autocomplete="off" @submit.prevent="submit">
      <Alert v-if="formError" variant="destructive" role="alert" data-testid="form-error">
        <AlertDescription>{{ formError }}</AlertDescription>
      </Alert>

      <section aria-labelledby="ai-provider-heading">
        <Card>
          <CardHeader>
            <CardTitle id="ai-provider-heading" as="h2" class="text-lg font-semibold">{{ t('ai.form.connection') }}</CardTitle>
          </CardHeader>
          <CardContent>
            <FieldGroup>
              <FormField id="ai-provider-name" v-slot="field" :label="t('ai.form.name')" :hint="t('ai.form.nameHint')" :error="errors.name">
                <Input v-bind="field" v-model="form.name" autocomplete="off" required class="h-9" />
              </FormField>
              <ChoiceGroup
                id="ai-provider-kind"
                v-model="form.kind"
                type="radio"
                :legend="t('ai.form.kind')"
                :hint="t('ai.form.kindHint')"
                :options="kindOptions"
                :error="errors.kind"
              />
              <FormField
                id="ai-provider-baseUrl"
                v-slot="field"
                :label="t('ai.form.baseUrl')"
                :hint="form.kind === 'anthropic' ? t('ai.form.baseUrlHintAnthropic') : t('ai.form.baseUrlHintOpenAi')"
                :error="errors.baseUrl"
              >
                <Input
                  v-bind="field"
                  v-model="form.baseUrl"
                  type="url"
                  inputmode="url"
                  autocomplete="off"
                  spellcheck="false"
                  :required="form.kind === 'openAiCompatible'"
                  class="h-9"
                />
              </FormField>
              <FormField id="ai-provider-apiKey" v-slot="field" :label="t('ai.form.apiKey')" :hint="apiKeyHint" :error="errors.apiKey">
                <Input
                  v-bind="field"
                  v-model="form.apiKey"
                  type="password"
                  autocomplete="new-password"
                  spellcheck="false"
                  autocapitalize="off"
                  class="h-9"
                />
              </FormField>
              <ChoiceGroup
                v-if="existing?.hasApiKey"
                id="ai-provider-removeKey"
                v-model="form.removeKey"
                type="checkbox"
                :legend="t('ai.form.storedKey')"
                :options="removeKeyOptions"
              />
            </FieldGroup>
          </CardContent>
        </Card>
      </section>

      <section aria-labelledby="ai-provider-limits-heading">
        <Card>
          <CardHeader>
            <CardTitle id="ai-provider-limits-heading" as="h2" class="text-lg font-semibold">{{ t('ai.form.limits') }}</CardTitle>
          </CardHeader>
          <CardContent>
            <div class="grid gap-6 sm:grid-cols-3">
              <FormField
                id="ai-provider-timeoutSeconds"
                v-slot="field"
                :label="t('ai.form.timeout')"
                :hint="t('ai.form.timeoutHint', { min: limits.minTimeout, max: limits.maxTimeout })"
                :error="errors.timeoutSeconds"
              >
                <Input v-bind="field" v-model="form.timeoutSeconds" type="number" inputmode="numeric" :min="limits.minTimeout" :max="limits.maxTimeout" required class="h-9" />
              </FormField>
              <FormField
                id="ai-provider-maxRetries"
                v-slot="field"
                :label="t('ai.form.retries')"
                :hint="t('ai.form.retriesHint', { max: limits.maxRetries })"
                :error="errors.maxRetries"
              >
                <Input v-bind="field" v-model="form.maxRetries" type="number" inputmode="numeric" min="0" :max="limits.maxRetries" required class="h-9" />
              </FormField>
              <FormField
                id="ai-provider-maxConcurrency"
                v-slot="field"
                :label="t('ai.form.concurrency')"
                :hint="t('ai.form.concurrencyHint', { max: limits.maxConcurrency })"
                :error="errors.maxConcurrency"
              >
                <Input v-bind="field" v-model="form.maxConcurrency" type="number" inputmode="numeric" min="1" :max="limits.maxConcurrency" required class="h-9" />
              </FormField>
            </div>
          </CardContent>
        </Card>
      </section>

      <div class="flex flex-wrap gap-3">
        <Button type="submit" size="lg" :disabled="saving">
          {{ saving ? t('ai.form.saving') : editing ? t('ai.form.save') : t('ai.form.create') }}
        </Button>
        <Button as-child variant="outline" size="lg">
          <RouterLink :to="{ name: 'ai-settings' }">{{ t('common.cancel') }}</RouterLink>
        </Button>
      </div>
    </form>
  </div>
</template>
