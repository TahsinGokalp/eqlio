<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import {
  api,
  ConflictError,
  mailSecurities,
  UnauthorizedError,
  ValidationError,
  type MailSecurity,
  type MailSettings,
  type MailSettingsInput,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import DigestScheduleSection from '@/components/mail/DigestScheduleSection.vue'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { commonErrorMessage, isEmail } from '@/lib/errors'

/** The mail server alerts are sent through, for the whole installation. */
const { t, locale } = useI18n()

const fields = ['host', 'port', 'security', 'userName', 'password', 'fromAddress', 'fromName'] as const
type Field = (typeof fields)[number]

const stored = ref<MailSettings | null>(null)
const loadState = ref<'loading' | 'ready' | 'loadFailed'>('loading')

interface Form {
  host: string
  port: string
  security: MailSecurity
  userName: string
  password: string
  removePassword: string[]
  fromAddress: string
  fromName: string
}

const form = ref<Form>(formOf(null))
const errors = ref<Partial<Record<Field, string>>>({})
const formError = ref('')
const saving = ref(false)

function formOf(settings: MailSettings | null): Form {
  return {
    host: settings?.host ?? '',
    port: String(settings?.port ?? 587),
    security: settings?.security ?? 'startTls',
    userName: settings?.userName ?? '',
    password: '',
    removePassword: [],
    fromAddress: settings?.fromAddress ?? '',
    fromName: settings?.fromName ?? '',
  }
}

onMounted(load)

async function load() {
  loadState.value = 'loading'
  try {
    stored.value = await api.getMailSettings()
    form.value = formOf(stored.value)
    loadState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

const securityOptions = computed(() =>
  mailSecurities.map((value) => ({ value, label: t(`mail.security.${value}`) })),
)
const security = computed({
  get: () => form.value.security as string,
  set: (value: string) => {
    form.value.security = value as MailSecurity
    // The usual port of each choice, unless one was entered on purpose.
    if (['587', '465', '25'].includes(form.value.port)) {
      form.value.port = value === 'tls' ? '465' : '587'
    }
  },
})
const removePassword = computed({
  get: () => form.value.removePassword,
  set: (value: string[]) => {
    form.value.removePassword = value
  },
})

/** Whether the stored password would be sent to another server or user, which the API refuses. */
const passwordNeededAgain = computed(
  () =>
    !!stored.value?.hasPassword &&
    !form.value.password &&
    !form.value.removePassword.length &&
    form.value.userName.trim() !== '' &&
    (form.value.host.trim().toLowerCase() !== (stored.value.host ?? '').toLowerCase() ||
      form.value.userName.trim() !== (stored.value.userName ?? '')),
)

const passwordHint = computed(() => {
  if (stored.value?.passwordUnreadable) {
    return t('mail.passwordHintUnreadable')
  }
  return stored.value?.hasPassword ? t('mail.passwordHintStored') : t('mail.passwordHint')
})

function validate(): Partial<Record<Field, string>> {
  const result: Partial<Record<Field, string>> = {}
  if (!form.value.host.trim()) {
    result.host = t('mail.errors.host')
  }
  const port = Number(form.value.port)
  if (!Number.isInteger(port) || port < 1 || port > 65535) {
    result.port = t('mail.errors.port')
  }
  if (form.value.password && !form.value.userName.trim()) {
    result.userName = t('mail.errors.userNameForPassword')
  }
  if (passwordNeededAgain.value) {
    result.password = t('mail.errors.passwordAgain')
  }
  if (!isEmail(form.value.fromAddress)) {
    result.fromAddress = t('mail.errors.fromAddress')
  }
  return result
}

function toInput(): MailSettingsInput {
  const input: MailSettingsInput = {
    host: form.value.host.trim(),
    port: Number(form.value.port),
    security: form.value.security,
    userName: form.value.userName.trim(),
    fromAddress: form.value.fromAddress.trim(),
    fromName: form.value.fromName.trim(),
  }
  if (form.value.password) {
    input.password = form.value.password
  } else if (form.value.removePassword.length) {
    input.password = ''
  }
  return input
}

async function save() {
  formError.value = ''
  errors.value = validate()
  if (await focusFirstError()) {
    return
  }

  saving.value = true
  try {
    stored.value = await api.updateMailSettings(toInput())
    // The password is gone from the page as soon as it is saved.
    form.value = formOf(stored.value)
    toast.success(t('mail.saved'))
  } catch (failure) {
    if (failure instanceof ValidationError) {
      for (const field of fields) {
        if (failure.has(field)) {
          errors.value[field] =
            field === 'password' && failure.fields.password?.some((m) => m.startsWith('Enter the password again'))
              ? t('mail.errors.passwordAgain')
              : t(`mail.errors.${field}`)
        }
      }
    }
    if (!(await focusFirstError()) && !(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'mail.saveFailed')
    }
  } finally {
    saving.value = false
  }
}

async function focusFirstError() {
  const field = fields.find((name) => errors.value[name])
  if (!field) {
    return false
  }
  await nextTick()
  document.getElementById(`mail-${field}`)?.focus()
  return true
}

const removing = ref(false)
async function remove() {
  removing.value = true
  try {
    await api.deleteMailSettings()
    stored.value = await api.getMailSettings()
    form.value = formOf(null)
    toast.success(t('mail.removed'))
  } catch (failure) {
    formError.value = commonErrorMessage(failure, t, 'mail.removeFailed')
  } finally {
    removing.value = false
  }
}

const testTo = ref('')
const testError = ref('')
const testResult = ref<{ ok: boolean; message: string } | null>(null)
const testing = ref(false)

async function sendTest() {
  testError.value = ''
  testResult.value = null
  if (!isEmail(testTo.value)) {
    testError.value = t('mail.test.invalid')
    await nextTick()
    document.getElementById('mail-test-to')?.focus()
    return
  }

  testing.value = true
  try {
    const result = await api.testMailSettings(testTo.value.trim(), locale.value)
    testResult.value = result.sent
      ? { ok: true, message: t('mail.test.sent', { to: testTo.value.trim() }) }
      : { ok: false, message: t('mail.test.failed', { error: result.error ?? '' }) }
  } catch (failure) {
    testResult.value = {
      ok: false,
      message: failure instanceof ConflictError ? t('mail.test.notConfigured') : commonErrorMessage(failure, t, 'mail.test.error'),
    }
  } finally {
    testing.value = false
  }
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeading>{{ t('mail.title') }}</PageHeading>
    <p class="text-muted-foreground max-w-prose">{{ t('mail.intro') }}</p>

    <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <Alert v-else-if="loadState === 'loadFailed'" variant="destructive">
      <AlertDescription>{{ t('mail.loadFailed') }}</AlertDescription>
    </Alert>

    <template v-else>
      <section aria-labelledby="mail-server-heading">
        <Card>
          <CardHeader>
            <CardTitle id="mail-server-heading" as="h2" class="text-lg font-semibold">{{ t('mail.server.heading') }}</CardTitle>
            <CardDescription class="max-w-prose" data-testid="mail-state">
              {{ stored?.configured ? t('mail.server.configured') : t('mail.server.notConfigured') }}
            </CardDescription>
          </CardHeader>
          <CardContent>
            <form class="grid max-w-3xl gap-5" novalidate data-testid="mail-form" @submit.prevent="save">
              <Alert v-if="formError" variant="destructive" role="alert">
                <AlertDescription>{{ formError }}</AlertDescription>
              </Alert>

              <div class="grid gap-5 sm:grid-cols-[1fr_8rem]">
                <FormField id="mail-host" v-slot="field" :label="t('mail.host')" :hint="t('mail.hostHint')" :error="errors.host">
                  <Input v-bind="field" v-model="form.host" autocomplete="off" spellcheck="false" maxlength="255" />
                </FormField>
                <FormField id="mail-port" v-slot="field" :label="t('mail.port')" :error="errors.port">
                  <Input v-bind="field" v-model="form.port" inputmode="numeric" autocomplete="off" class="w-28" />
                </FormField>
              </div>

              <ChoiceGroup
                id="mail-security"
                v-model="security"
                type="radio"
                :legend="t('mail.securityLegend')"
                :options="securityOptions"
                :error="errors.security"
              />

              <FormField id="mail-userName" v-slot="field" :label="t('mail.userName')" :hint="t('mail.userNameHint')" :error="errors.userName">
                <Input v-bind="field" v-model="form.userName" autocomplete="off" spellcheck="false" maxlength="320" />
              </FormField>

              <FormField id="mail-password" v-slot="field" :label="t('mail.password')" :hint="passwordHint" :error="errors.password">
                <Input
                  v-bind="field"
                  v-model="form.password"
                  type="password"
                  autocomplete="new-password"
                  maxlength="1024"
                  :disabled="form.removePassword.length > 0"
                />
              </FormField>
              <ChoiceGroup
                v-if="stored?.hasPassword"
                id="mail-remove-password"
                v-model="removePassword"
                type="checkbox"
                :legend="t('mail.storedPassword')"
                :options="[{ value: 'remove', label: t('mail.removePassword') }]"
              />

              <div class="grid gap-5 sm:grid-cols-2">
                <FormField id="mail-fromAddress" v-slot="field" :label="t('mail.fromAddress')" :error="errors.fromAddress">
                  <Input v-bind="field" v-model="form.fromAddress" type="email" autocomplete="off" maxlength="320" />
                </FormField>
                <FormField id="mail-fromName" v-slot="field" :label="t('mail.fromName')" :hint="t('mail.fromNameHint')" :error="errors.fromName">
                  <Input v-bind="field" v-model="form.fromName" autocomplete="off" maxlength="100" />
                </FormField>
              </div>

              <div class="flex flex-wrap gap-3">
                <Button type="submit" :disabled="saving" data-testid="mail-save">
                  {{ saving ? t('mail.saving') : t('mail.save') }}
                </Button>
                <Button v-if="stored?.configured" type="button" variant="outline" :disabled="removing" data-testid="mail-remove" @click="remove">
                  {{ t('mail.remove') }}
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>
      </section>

      <section v-if="stored?.configured" aria-labelledby="mail-test-heading">
        <Card>
          <CardHeader>
            <CardTitle id="mail-test-heading" as="h2" class="text-lg font-semibold">{{ t('mail.test.heading') }}</CardTitle>
            <CardDescription class="max-w-prose">{{ t('mail.test.intro') }}</CardDescription>
          </CardHeader>
          <CardContent>
            <form class="grid max-w-3xl gap-4" novalidate data-testid="mail-test-form" @submit.prevent="sendTest">
              <FormField id="mail-test-to" v-slot="field" :label="t('mail.test.to')" :error="testError">
                <Input v-bind="field" v-model="testTo" type="email" autocomplete="email" class="sm:w-96" />
              </FormField>
              <Button type="submit" class="w-full sm:w-fit" :disabled="testing" data-testid="mail-test-send">
                {{ testing ? t('mail.test.sending') : t('mail.test.send') }}
              </Button>
              <div role="status" aria-live="polite" data-testid="mail-test-result">
                <Alert v-if="testResult" :variant="testResult.ok ? 'default' : 'destructive'">
                  <AlertDescription>{{ testResult.message }}</AlertDescription>
                </Alert>
              </div>
            </form>
          </CardContent>
        </Card>
      </section>

      <DigestScheduleSection v-if="stored?.configured" />
    </template>
  </div>
</template>
