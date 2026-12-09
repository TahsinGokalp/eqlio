<script setup lang="ts">
import { PlusIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import {
  api,
  ConflictError,
  singleSignOnSignUps,
  UnauthorizedError,
  ValidationError,
  type SingleSignOnRoleMapping,
  type SingleSignOnSettings,
  type SingleSignOnSettingsInput,
  type SingleSignOnSignUp,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import LdapSettingsCard from '@/components/sso/LdapSettingsCard.vue'
import SamlSettingsCard from '@/components/sso/SamlSettingsCard.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { commonErrorMessage } from '@/lib/errors'
import { loadSession } from '@/session'

/** The OpenID Connect provider users may sign in with, for the whole installation. Owners only. */
const { t } = useI18n()

const fields = [
  'enabled',
  'discoveryUrl',
  'clientId',
  'clientSecret',
  'scopes',
  'signUp',
  'allowedDomains',
  'roleClaim',
  'roleMappings',
  'localSignInDisabled',
] as const
type Field = (typeof fields)[number]

const mappingRoles = ['viewer', 'member', 'admin'] as const

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'

const stored = ref<SingleSignOnSettings | null>(null)
const loadState = ref<'loading' | 'ready' | 'loadFailed'>('loading')

interface Form {
  enabled: string[]
  discoveryUrl: string
  clientId: string
  clientSecret: string
  removeSecret: string[]
  scopes: string
  signUp: SingleSignOnSignUp
  allowedDomains: string
  roleClaim: string
  roleMappings: SingleSignOnRoleMapping[]
  localSignInDisabled: string[]
}

const form = ref<Form>(formOf(null))
const errors = ref<Partial<Record<Field, string>>>({})
const formError = ref('')
const saving = ref(false)

function formOf(settings: SingleSignOnSettings | null): Form {
  return {
    enabled: settings?.enabled ? ['on'] : [],
    discoveryUrl: settings?.discoveryUrl ?? '',
    clientId: settings?.clientId ?? '',
    clientSecret: '',
    removeSecret: [],
    scopes: settings?.scopes ?? 'openid profile email',
    signUp: settings?.signUp ?? 'closed',
    allowedDomains: (settings?.allowedDomains ?? []).join('\n'),
    roleClaim: settings?.roleClaim ?? '',
    roleMappings: (settings?.roleMappings ?? []).map((mapping) => ({ ...mapping })),
    localSignInDisabled: settings?.localSignInDisabled ? ['on'] : [],
  }
}

onMounted(load)

async function load() {
  loadState.value = 'loading'
  try {
    stored.value = await api.getSingleSignOnSettings()
    form.value = formOf(stored.value)
    loadState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

/** A list field bound to the checkbox groups below. */
function listModel(key: 'enabled' | 'removeSecret' | 'localSignInDisabled') {
  return computed({
    get: () => form.value[key],
    set: (value: string[]) => {
      form.value[key] = value
    },
  })
}
const enabled = listModel('enabled')
const removeSecret = listModel('removeSecret')
const localSignInDisabled = listModel('localSignInDisabled')
const signUp = computed({
  get: () => form.value.signUp as string,
  set: (value: string) => {
    form.value.signUp = value as SingleSignOnSignUp
  },
})
const signUpOptions = computed(() => singleSignOnSignUps.map((value) => ({ value, label: t(`sso.signUp.${value}`) })))

const secretHint = computed(() => {
  if (stored.value?.clientSecretUnreadable) {
    return t('sso.clientSecretHintUnreadable')
  }
  return stored.value?.hasClientSecret ? t('sso.clientSecretHintStored') : t('sso.clientSecretHint')
})

function domains(): string[] {
  return form.value.allowedDomains
    .split(/[\s,]+/)
    .map((domain) => domain.trim())
    .filter(Boolean)
}

function addMapping() {
  form.value.roleMappings.push({ value: '', role: 'member' })
  const index = form.value.roleMappings.length - 1
  void nextTick(() => document.getElementById(`sso-mapping-${index}-value`)?.focus())
}

function removeMapping(index: number) {
  form.value.roleMappings.splice(index, 1)
  void nextTick(() => document.getElementById(index > 0 ? `sso-mapping-${index - 1}-value` : 'sso-add-mapping')?.focus())
}

function validate(): Partial<Record<Field, string>> {
  const result: Partial<Record<Field, string>> = {}
  if (!/^https?:\/\/\S+$/i.test(form.value.discoveryUrl.trim())) {
    result.discoveryUrl = t('sso.errors.discoveryUrl')
  }
  if (!form.value.clientId.trim()) {
    result.clientId = t('sso.errors.clientId')
  }
  if (form.value.signUp === 'allowedDomains' && domains().length === 0) {
    result.allowedDomains = t('sso.errors.allowedDomainsRequired')
  }
  if (form.value.roleMappings.some((mapping) => !mapping.value.trim())) {
    result.roleMappings = t('sso.errors.roleMappings')
  } else if (form.value.roleMappings.length > 0 && !form.value.roleClaim.trim()) {
    result.roleClaim = t('sso.errors.roleClaimRequired')
  }
  return result
}

function toInput(): SingleSignOnSettingsInput {
  const input: SingleSignOnSettingsInput = {
    enabled: form.value.enabled.length > 0,
    discoveryUrl: form.value.discoveryUrl.trim(),
    clientId: form.value.clientId.trim(),
    scopes: form.value.scopes.trim(),
    signUp: form.value.signUp,
    allowedDomains: domains(),
    roleClaim: form.value.roleClaim.trim(),
    roleMappings: form.value.roleMappings.map((mapping) => ({ value: mapping.value.trim(), role: mapping.role })),
    localSignInDisabled: form.value.localSignInDisabled.length > 0,
  }
  if (form.value.clientSecret) {
    input.clientSecret = form.value.clientSecret
  } else if (form.value.removeSecret.length) {
    input.clientSecret = ''
  }
  return input
}

const conflictCodes = ['linkFirst', 'notEnabled', 'provider'] as const

async function save() {
  formError.value = ''
  errors.value = validate()
  if (await focusFirstError()) {
    return
  }

  saving.value = true
  try {
    stored.value = await api.updateSingleSignOnSettings(toInput())
    // The secret is gone from the page as soon as it is saved.
    form.value = formOf(stored.value)
    toast.success(t('sso.saved'))
    // The sign-in page and the account menu follow the new settings.
    await loadSession(true).catch(() => undefined)
  } catch (failure) {
    if (failure instanceof ValidationError) {
      for (const field of fields) {
        if (failure.has(field)) {
          errors.value[field] =
            field === 'clientSecret' && failure.fields.clientSecret?.some((m) => m.startsWith('Enter the client secret again'))
              ? t('sso.errors.clientSecretAgain')
              : t(`sso.errors.${field}`)
        }
      }
    } else if (failure instanceof ConflictError && (conflictCodes as readonly string[]).includes(failure.code ?? '')) {
      errors.value.localSignInDisabled = t(`sso.errors.localSignIn.${failure.code}`)
    }
    if (!(await focusFirstError()) && !(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'sso.saveFailed')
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
  const target = field === 'roleMappings' ? (document.querySelector('[data-mapping-invalid]') as HTMLElement | null) : null
  ;(target ?? document.getElementById(`sso-${field}`))?.focus()
  return true
}

const removing = ref(false)
async function remove() {
  removing.value = true
  try {
    await api.deleteSingleSignOnSettings()
    stored.value = await api.getSingleSignOnSettings()
    form.value = formOf(null)
    toast.success(t('sso.removed'))
    await loadSession(true).catch(() => undefined)
  } catch (failure) {
    formError.value = commonErrorMessage(failure, t, 'sso.removeFailed')
  } finally {
    removing.value = false
  }
}

const testResult = ref<{ ok: boolean; message: string } | null>(null)
const testing = ref(false)

async function test() {
  testResult.value = null
  testing.value = true
  try {
    const result = await api.testSingleSignOnSettings()
    testResult.value = result.ok
      ? { ok: true, message: t('sso.test.ok', { issuer: result.issuer ?? '' }) }
      : { ok: false, message: t('sso.test.failed', { error: result.error ?? '' }) }
  } catch (failure) {
    testResult.value = {
      ok: false,
      message: failure instanceof ConflictError ? t('sso.test.notConfigured') : commonErrorMessage(failure, t, 'sso.test.error'),
    }
  } finally {
    testing.value = false
  }
}
</script>

<template>
  <div class="grid grid-cols-1 gap-6">
    <PageHeading>{{ t('sso.title') }}</PageHeading>
    <p class="text-muted-foreground max-w-prose">{{ t('sso.intro') }}</p>

    <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
    <Alert v-else-if="loadState === 'loadFailed'" variant="destructive">
      <AlertDescription>{{ t('sso.loadFailed') }}</AlertDescription>
    </Alert>

    <template v-else>
      <section aria-labelledby="sso-provider-heading">
        <Card>
          <CardHeader>
            <CardTitle id="sso-provider-heading" as="h2" class="text-lg font-semibold">{{ t('sso.provider.heading') }}</CardTitle>
            <CardDescription class="max-w-prose" data-testid="sso-state">
              {{
                !stored?.configured
                  ? t('sso.provider.notConfigured')
                  : stored.enabled
                    ? t('sso.provider.enabled')
                    : t('sso.provider.disabled')
              }}
            </CardDescription>
          </CardHeader>
          <CardContent>
            <form class="grid max-w-3xl gap-5" novalidate data-testid="sso-form" @submit.prevent="save">
              <Alert v-if="formError" variant="destructive" role="alert">
                <AlertDescription>{{ formError }}</AlertDescription>
              </Alert>

              <FormField id="sso-redirectUri" v-slot="field" :label="t('sso.redirectUri')" :hint="t('sso.redirectUriHint')">
                <Input
                  v-bind="field"
                  :model-value="stored?.redirectUri ?? ''"
                  readonly
                  spellcheck="false"
                  class="font-mono"
                  data-testid="sso-redirect-uri"
                  @focus="($event.target as HTMLInputElement).select()"
                />
              </FormField>

              <FormField id="sso-discoveryUrl" v-slot="field" :label="t('sso.discoveryUrl')" :hint="t('sso.discoveryUrlHint')" :error="errors.discoveryUrl">
                <Input v-bind="field" v-model="form.discoveryUrl" type="url" autocomplete="off" spellcheck="false" maxlength="2000" />
              </FormField>

              <div class="grid gap-5 sm:grid-cols-2">
                <FormField id="sso-clientId" v-slot="field" :label="t('sso.clientId')" :error="errors.clientId">
                  <Input v-bind="field" v-model="form.clientId" autocomplete="off" spellcheck="false" maxlength="500" />
                </FormField>
                <FormField id="sso-clientSecret" v-slot="field" :label="t('sso.clientSecret')" :hint="secretHint" :error="errors.clientSecret">
                  <Input
                    v-bind="field"
                    v-model="form.clientSecret"
                    type="password"
                    autocomplete="new-password"
                    maxlength="2000"
                    :disabled="form.removeSecret.length > 0"
                  />
                </FormField>
              </div>
              <ChoiceGroup
                v-if="stored?.hasClientSecret"
                id="sso-remove-secret"
                v-model="removeSecret"
                type="checkbox"
                :legend="t('sso.storedSecret')"
                :options="[{ value: 'remove', label: t('sso.removeSecret') }]"
              />

              <FormField id="sso-scopes" v-slot="field" :label="t('sso.scopes')" :hint="t('sso.scopesHint')" :error="errors.scopes">
                <Input v-bind="field" v-model="form.scopes" autocomplete="off" spellcheck="false" maxlength="500" />
              </FormField>

              <ChoiceGroup
                id="sso-signUp"
                v-model="signUp"
                type="radio"
                :legend="t('sso.signUpLegend')"
                :hint="t('sso.signUpHint')"
                :options="signUpOptions"
                :error="errors.signUp"
              />
              <FormField
                v-if="form.signUp === 'allowedDomains'"
                id="sso-allowedDomains"
                v-slot="field"
                :label="t('sso.allowedDomains')"
                :hint="t('sso.allowedDomainsHint')"
                :error="errors.allowedDomains"
              >
                <Textarea v-bind="field" v-model="form.allowedDomains" spellcheck="false" rows="3" />
              </FormField>

              <fieldset class="grid gap-4" aria-describedby="sso-roles-hint">
                <legend class="text-base font-semibold">{{ t('sso.roles.heading') }}</legend>
                <p id="sso-roles-hint" class="text-muted-foreground max-w-prose text-sm">{{ t('sso.roles.hint') }}</p>
                <FormField id="sso-roleClaim" v-slot="field" :label="t('sso.roles.claim')" :hint="t('sso.roles.claimHint')" :error="errors.roleClaim">
                  <Input v-bind="field" v-model="form.roleClaim" autocomplete="off" spellcheck="false" maxlength="200" class="sm:w-80" />
                </FormField>
                <p v-if="errors.roleMappings" id="sso-roleMappings-error" class="text-destructive text-sm">{{ errors.roleMappings }}</p>
                <ul v-if="form.roleMappings.length" class="grid gap-3" data-testid="sso-mappings">
                  <li
                    v-for="(mapping, index) in form.roleMappings"
                    :key="index"
                    class="grid items-end gap-3 sm:grid-cols-[1fr_12rem_auto]"
                  >
                    <FormField :id="`sso-mapping-${index}-value`" v-slot="field" :label="t('sso.roles.value', { number: index + 1 })">
                      <Input
                        v-bind="field"
                        v-model="mapping.value"
                        autocomplete="off"
                        spellcheck="false"
                        maxlength="200"
                        :aria-invalid="errors.roleMappings && !mapping.value.trim() ? 'true' : undefined"
                        :aria-describedby="errors.roleMappings && !mapping.value.trim() ? 'sso-roleMappings-error' : undefined"
                        :data-mapping-invalid="errors.roleMappings && !mapping.value.trim() ? '' : undefined"
                      />
                    </FormField>
                    <FormField :id="`sso-mapping-${index}-role`" v-slot="field" :label="t('sso.roles.role', { number: index + 1 })">
                      <select v-bind="field" v-model="mapping.role" :class="selectClass">
                        <option v-for="role in mappingRoles" :key="role" :value="role">{{ t(`users.roles.${role}`) }}</option>
                      </select>
                    </FormField>
                    <Button type="button" variant="outline" class="w-fit" @click="removeMapping(index)">
                      <Trash2Icon aria-hidden="true" />
                      {{ t('sso.roles.remove') }}
                      <span class="sr-only">{{ t('sso.roles.removeLabel', { number: index + 1 }) }}</span>
                    </Button>
                  </li>
                </ul>
                <Button id="sso-add-mapping" type="button" variant="outline" class="w-fit" data-testid="sso-add-mapping" @click="addMapping">
                  <PlusIcon aria-hidden="true" />
                  {{ t('sso.roles.add') }}
                </Button>
              </fieldset>

              <ChoiceGroup
                id="sso-enabled"
                v-model="enabled"
                type="checkbox"
                :legend="t('sso.enabledLegend')"
                :options="[{ value: 'on', label: t('sso.enabled') }]"
              />
              <ChoiceGroup
                id="sso-localSignInDisabled"
                v-model="localSignInDisabled"
                type="checkbox"
                :legend="t('sso.localSignInLegend')"
                :hint="t('sso.localSignInHint')"
                :options="[{ value: 'on', label: t('sso.localSignInDisabled') }]"
                :error="errors.localSignInDisabled"
              />

              <div class="flex flex-wrap gap-3">
                <Button type="submit" :disabled="saving" data-testid="sso-save">
                  {{ saving ? t('sso.saving') : t('sso.save') }}
                </Button>
                <Button v-if="stored?.configured" type="button" variant="outline" :disabled="removing" data-testid="sso-remove" @click="remove">
                  {{ t('sso.remove') }}
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>
      </section>

      <section v-if="stored?.configured" aria-labelledby="sso-test-heading">
        <Card>
          <CardHeader>
            <CardTitle id="sso-test-heading" as="h2" class="text-lg font-semibold">{{ t('sso.test.heading') }}</CardTitle>
            <CardDescription class="max-w-prose">{{ t('sso.test.intro') }}</CardDescription>
          </CardHeader>
          <CardContent class="grid gap-4">
            <Button type="button" class="w-full sm:w-fit" :disabled="testing" data-testid="sso-test" @click="test">
              {{ testing ? t('sso.test.running') : t('sso.test.run') }}
            </Button>
            <div role="status" aria-live="polite" data-testid="sso-test-result">
              <Alert v-if="testResult" :variant="testResult.ok ? 'default' : 'destructive'">
                <AlertDescription>{{ testResult.message }}</AlertDescription>
              </Alert>
            </div>
          </CardContent>
        </Card>
      </section>
    </template>

    <SamlSettingsCard />
    <LdapSettingsCard />
  </div>
</template>
