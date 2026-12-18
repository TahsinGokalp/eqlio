<script setup lang="ts">
import { PlusIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, onMounted, ref } from 'vue'
import { toast } from 'vue-sonner'
import {
  api,
  ConflictError,
  singleSignOnSignUps,
  UnauthorizedError,
  ValidationError,
  type SamlSettings,
  type SamlSettingsInput,
  type SingleSignOnRoleMapping,
  type SingleSignOnSignUp,
} from '@/api'
import ChoiceGroup from '@/components/form/ChoiceGroup.vue'
import FormField from '@/components/form/FormField.vue'
import Textarea from '@/components/form/Textarea.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { commonErrorMessage } from '@/lib/errors'
import { useLocaleFormats } from '@/lib/localeFormats'
import { loadSession } from '@/session'

/** The SAML 2.0 identity provider users may sign in with, next to the OpenID Connect provider. Owners only. */
const { t, d } = useLocaleFormats()

const fields = [
  'metadataUrl',
  'metadataXml',
  'emailAttribute',
  'nameAttribute',
  'roleAttribute',
  'signUp',
  'allowedDomains',
  'roleMappings',
  'localSignInDisabled',
] as const
type Field = (typeof fields)[number]

const mappingRoles = ['viewer', 'member', 'admin'] as const

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'

const stored = ref<SamlSettings | null>(null)
const loadState = ref<'loading' | 'ready' | 'loadFailed'>('loading')

interface Form {
  source: 'url' | 'file'
  metadataUrl: string
  metadataXml: string
  emailAttribute: string
  nameAttribute: string
  roleAttribute: string
  trustEmail: string[]
  signUp: SingleSignOnSignUp
  allowedDomains: string
  roleMappings: SingleSignOnRoleMapping[]
  enabled: string[]
  localSignInDisabled: string[]
}

const form = ref<Form>(formOf(null))
const errors = ref<Partial<Record<Field, string>>>({})
const formError = ref('')
const saving = ref(false)

function formOf(settings: SamlSettings | null): Form {
  return {
    source: settings?.configured && !settings.metadataUrl ? 'file' : 'url',
    metadataUrl: settings?.metadataUrl ?? '',
    metadataXml: '',
    emailAttribute: settings?.emailAttribute ?? 'email',
    nameAttribute: settings?.nameAttribute ?? '',
    roleAttribute: settings?.roleAttribute ?? '',
    trustEmail: (settings?.trustEmail ?? true) ? ['on'] : [],
    signUp: settings?.signUp ?? 'closed',
    allowedDomains: (settings?.allowedDomains ?? []).join('\n'),
    roleMappings: (settings?.roleMappings ?? []).map((mapping) => ({ ...mapping })),
    enabled: settings?.enabled ? ['on'] : [],
    localSignInDisabled: settings?.localSignInDisabled ? ['on'] : [],
  }
}

onMounted(load)

async function load() {
  loadState.value = 'loading'
  try {
    stored.value = await api.getSamlSettings()
    form.value = formOf(stored.value)
    loadState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

function listModel(key: 'enabled' | 'trustEmail' | 'localSignInDisabled') {
  return computed({
    get: () => form.value[key],
    set: (value: string[]) => {
      form.value[key] = value
    },
  })
}
const enabled = listModel('enabled')
const trustEmail = listModel('trustEmail')
const localSignInDisabled = listModel('localSignInDisabled')
const signUp = computed({
  get: () => form.value.signUp as string,
  set: (value: string) => {
    form.value.signUp = value as SingleSignOnSignUp
  },
})
const source = computed({
  get: () => form.value.source as string,
  set: (value: string) => {
    form.value.source = value as 'url' | 'file'
  },
})
const signUpOptions = computed(() => singleSignOnSignUps.map((value) => ({ value, label: t(`sso.signUp.${value}`) })))
const sourceOptions = computed(() => [
  { value: 'url', label: t('saml.source.url') },
  { value: 'file', label: t('saml.source.file') },
])

function domains(): string[] {
  return form.value.allowedDomains
    .split(/[\s,]+/)
    .map((domain) => domain.trim())
    .filter(Boolean)
}

async function readFile(event: Event) {
  const file = (event.target as HTMLInputElement).files?.[0]
  if (!file) {
    return
  }
  try {
    form.value.metadataXml = await file.text()
    errors.value.metadataXml = undefined
  } catch {
    errors.value.metadataXml = t('saml.errors.fileUnreadable')
  }
}

function addMapping() {
  form.value.roleMappings.push({ value: '', role: 'member' })
  const index = form.value.roleMappings.length - 1
  void nextTick(() => document.getElementById(`saml-mapping-${index}-value`)?.focus())
}

function removeMapping(index: number) {
  form.value.roleMappings.splice(index, 1)
  void nextTick(() => document.getElementById(index > 0 ? `saml-mapping-${index - 1}-value` : 'saml-add-mapping')?.focus())
}

function validate(): Partial<Record<Field, string>> {
  const result: Partial<Record<Field, string>> = {}
  if (form.value.source === 'url') {
    if (!/^https?:\/\/\S+$/i.test(form.value.metadataUrl.trim())) {
      result.metadataUrl = t(stored.value?.configured || form.value.metadataUrl.trim() ? 'saml.errors.metadataUrl' : 'saml.errors.metadataRequired')
    }
  } else if (!form.value.metadataXml.trim() && !(stored.value?.configured && !stored.value.metadataUrl)) {
    result.metadataXml = t('saml.errors.metadataRequired')
  }
  if (form.value.signUp === 'allowedDomains' && domains().length === 0) {
    result.allowedDomains = t('sso.errors.allowedDomainsRequired')
  }
  if (form.value.roleMappings.some((mapping) => !mapping.value.trim())) {
    result.roleMappings = t('sso.errors.roleMappings')
  } else if (form.value.roleMappings.length > 0 && !form.value.roleAttribute.trim()) {
    result.roleAttribute = t('saml.errors.roleAttributeRequired')
  }
  return result
}

function toInput(): SamlSettingsInput {
  const input: SamlSettingsInput = {
    enabled: form.value.enabled.length > 0,
    emailAttribute: form.value.emailAttribute.trim(),
    nameAttribute: form.value.nameAttribute.trim(),
    roleAttribute: form.value.roleAttribute.trim(),
    trustEmail: form.value.trustEmail.length > 0,
    signUp: form.value.signUp,
    allowedDomains: domains(),
    roleMappings: form.value.roleMappings.map((mapping) => ({ value: mapping.value.trim(), role: mapping.role })),
    localSignInDisabled: form.value.localSignInDisabled.length > 0,
  }
  if (form.value.source === 'url') {
    input.metadataUrl = form.value.metadataUrl.trim()
  } else if (form.value.metadataXml.trim()) {
    input.metadataXml = form.value.metadataXml
  }
  return input
}

const conflictCodes = ['linkFirst', 'notEnabled'] as const

async function save() {
  formError.value = ''
  errors.value = validate()
  if (await focusFirstError()) {
    return
  }

  saving.value = true
  try {
    stored.value = await api.updateSamlSettings(toInput())
    form.value = formOf(stored.value)
    toast.success(t('saml.saved'))
    await loadSession(true).catch(() => undefined)
  } catch (failure) {
    if (failure instanceof ValidationError) {
      for (const field of fields) {
        if (failure.has(field)) {
          errors.value[field] = (['signUp', 'allowedDomains', 'roleMappings'] as Field[]).includes(field)
            ? t(`sso.errors.${field}`)
            : t(`saml.errors.${field}`)
        }
      }
    } else if (failure instanceof ConflictError && (conflictCodes as readonly string[]).includes(failure.code ?? '')) {
      errors.value.localSignInDisabled = t(`saml.errors.localSignIn.${failure.code}`)
    }
    if (!(await focusFirstError()) && !(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'saml.saveFailed')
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
  const target = field === 'roleMappings' ? (document.querySelector('[data-saml-mapping-invalid]') as HTMLElement | null) : null
  ;(target ?? document.getElementById(`saml-${field}`))?.focus()
  return true
}

const removing = ref(false)
async function remove() {
  removing.value = true
  try {
    await api.deleteSamlSettings()
    stored.value = await api.getSamlSettings()
    form.value = formOf(null)
    toast.success(t('saml.removed'))
    await loadSession(true).catch(() => undefined)
  } catch (failure) {
    formError.value = commonErrorMessage(failure, t, 'saml.removeFailed')
  } finally {
    removing.value = false
  }
}

const refreshing = ref(false)
const refreshResult = ref<{ ok: boolean; message: string } | null>(null)
const refreshCodes = ['provider', 'entityIdChanged', 'noAddress', 'notConfigured'] as const

async function refresh() {
  refreshResult.value = null
  refreshing.value = true
  try {
    stored.value = await api.refreshSamlMetadata()
    refreshResult.value = { ok: true, message: t('saml.provider.refreshed') }
  } catch (failure) {
    const code = failure instanceof ConflictError ? failure.code : undefined
    refreshResult.value = {
      ok: false,
      message: code && (refreshCodes as readonly string[]).includes(code) ? t(`saml.provider.refreshFailed.${code}`) : commonErrorMessage(failure, t, 'saml.provider.refreshFailed.other'),
    }
  } finally {
    refreshing.value = false
  }
}

function expired(notAfter: string) {
  return new Date(notAfter).getTime() < Date.now()
}
</script>

<template>
  <section aria-labelledby="saml-heading">
    <Card>
      <CardHeader>
        <CardTitle id="saml-heading" as="h2" class="text-lg font-semibold">{{ t('saml.heading') }}</CardTitle>
        <CardDescription class="max-w-prose">{{ t('saml.intro') }}</CardDescription>
      </CardHeader>
      <CardContent class="grid gap-6">
        <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
        <Alert v-else-if="loadState === 'loadFailed'" variant="destructive">
          <AlertDescription>{{ t('sso.loadFailed') }}</AlertDescription>
        </Alert>

        <template v-else-if="stored">
          <p class="text-muted-foreground max-w-prose" data-testid="saml-state">
            {{ !stored.configured ? t('saml.notConfigured') : stored.enabled ? t('saml.enabledState') : t('saml.disabledState') }}
          </p>

          <div class="grid max-w-3xl gap-4">
            <h3 class="text-base font-semibold">{{ t('saml.serviceProvider.heading') }}</h3>
            <p class="text-muted-foreground max-w-prose text-sm">{{ t('saml.serviceProvider.hint') }}</p>
            <FormField id="saml-spEntityId" v-slot="field" :label="t('saml.serviceProvider.entityId')">
              <Input
                v-bind="field"
                :model-value="stored.serviceProviderEntityId"
                readonly
                spellcheck="false"
                class="font-mono"
                data-testid="saml-sp-entity-id"
                @focus="($event.target as HTMLInputElement).select()"
              />
            </FormField>
            <FormField id="saml-acsUrl" v-slot="field" :label="t('saml.serviceProvider.acsUrl')">
              <Input
                v-bind="field"
                :model-value="stored.acsUrl"
                readonly
                spellcheck="false"
                class="font-mono"
                data-testid="saml-acs-url"
                @focus="($event.target as HTMLInputElement).select()"
              />
            </FormField>
            <p class="text-sm">
              <a :href="stored.serviceProviderMetadataUrl" class="text-primary underline underline-offset-4" data-testid="saml-sp-metadata">{{
                t('saml.serviceProvider.metadataUrl')
              }}</a>
            </p>
          </div>

          <div v-if="stored.configured" class="grid max-w-3xl gap-3" data-testid="saml-provider">
            <h3 class="text-base font-semibold">{{ t('saml.provider.heading') }}</h3>
            <Alert v-if="stored.metadataError" variant="destructive">
              <AlertDescription>{{ t('saml.provider.metadataError', { error: stored.metadataError }) }}</AlertDescription>
            </Alert>
            <dl class="grid gap-2 text-sm sm:grid-cols-[12rem_1fr]">
              <dt class="font-medium">{{ t('saml.provider.entityId') }}</dt>
              <dd class="font-mono break-all">{{ stored.idpEntityId }}</dd>
              <template v-if="stored.singleSignOnUrl">
                <dt class="font-medium">{{ t('saml.provider.ssoUrl') }}</dt>
                <dd class="font-mono break-all">{{ stored.singleSignOnUrl }}</dd>
              </template>
              <template v-if="stored.metadataReadAt">
                <dt class="font-medium">{{ t('saml.provider.readAt') }}</dt>
                <dd>{{ d(new Date(stored.metadataReadAt), { dateStyle: 'medium', timeStyle: 'short' }) }}</dd>
              </template>
              <dt class="font-medium">{{ t('saml.provider.certificates') }}</dt>
              <dd>
                <ul class="grid gap-1">
                  <li v-for="certificate in stored.certificates" :key="certificate.thumbprint" class="break-all">
                    {{ t('saml.provider.certificate', { subject: certificate.subject, date: d(new Date(certificate.notAfter), { dateStyle: 'medium' }) }) }}
                    <strong v-if="expired(certificate.notAfter)" class="text-destructive">({{ t('saml.provider.expired') }})</strong>
                  </li>
                </ul>
              </dd>
            </dl>
            <Alert v-if="stored.wantsSignedRequests" variant="destructive">
              <AlertDescription>{{ t('saml.provider.signedRequests') }}</AlertDescription>
            </Alert>
            <div v-if="stored.metadataUrl" class="grid gap-3">
              <Button type="button" variant="outline" class="w-full sm:w-fit" :disabled="refreshing" data-testid="saml-refresh" @click="refresh">
                {{ refreshing ? t('saml.provider.refreshing') : t('saml.provider.refresh') }}
              </Button>
              <div role="status" aria-live="polite" data-testid="saml-refresh-result">
                <Alert v-if="refreshResult" :variant="refreshResult.ok ? 'default' : 'destructive'">
                  <AlertDescription>{{ refreshResult.message }}</AlertDescription>
                </Alert>
              </div>
            </div>
          </div>

          <form class="grid max-w-3xl gap-5" novalidate data-testid="saml-form" @submit.prevent="save">
            <Alert v-if="formError" variant="destructive" role="alert">
              <AlertDescription>{{ formError }}</AlertDescription>
            </Alert>

            <ChoiceGroup id="saml-source" v-model="source" type="radio" :legend="t('saml.source.legend')" :hint="t('saml.source.hint')" :options="sourceOptions" />
            <FormField
              v-if="form.source === 'url'"
              id="saml-metadataUrl"
              v-slot="field"
              :label="t('saml.metadataUrl')"
              :hint="t('saml.metadataUrlHint')"
              :error="errors.metadataUrl"
            >
              <Input v-bind="field" v-model="form.metadataUrl" type="url" autocomplete="off" spellcheck="false" maxlength="2000" />
            </FormField>
            <template v-else>
              <FormField id="saml-metadataFile" v-slot="field" :label="t('saml.metadataFile')">
                <input
                  v-bind="field"
                  type="file"
                  accept=".xml,application/xml,application/samlmetadata+xml,text/xml"
                  class="text-sm file:mr-3 file:rounded-md file:border file:border-input file:bg-background file:px-3 file:py-1.5"
                  data-testid="saml-metadata-file"
                  @change="readFile"
                />
              </FormField>
              <FormField id="saml-metadataXml" v-slot="field" :label="t('saml.metadataXml')" :hint="t('saml.metadataXmlHint')" :error="errors.metadataXml">
                <Textarea v-bind="field" v-model="form.metadataXml" spellcheck="false" rows="6" class="font-mono text-xs" />
              </FormField>
            </template>

            <fieldset class="grid gap-4" aria-describedby="saml-attributes-hint">
              <legend class="text-base font-semibold">{{ t('saml.attributes.heading') }}</legend>
              <p id="saml-attributes-hint" class="text-muted-foreground max-w-prose text-sm">{{ t('saml.attributes.hint') }}</p>
              <div class="grid gap-5 sm:grid-cols-2">
                <FormField id="saml-emailAttribute" v-slot="field" :label="t('saml.attributes.email')" :hint="t('saml.attributes.emailHint')" :error="errors.emailAttribute">
                  <Input v-bind="field" v-model="form.emailAttribute" autocomplete="off" spellcheck="false" maxlength="300" />
                </FormField>
                <FormField id="saml-nameAttribute" v-slot="field" :label="t('saml.attributes.name')" :hint="t('saml.attributes.nameHint')" :error="errors.nameAttribute">
                  <Input v-bind="field" v-model="form.nameAttribute" autocomplete="off" spellcheck="false" maxlength="300" />
                </FormField>
              </div>
            </fieldset>

            <ChoiceGroup
              id="saml-trustEmail"
              v-model="trustEmail"
              type="checkbox"
              :legend="t('saml.trustEmailLegend')"
              :hint="t('saml.trustEmailHint')"
              :options="[{ value: 'on', label: t('saml.trustEmail') }]"
            />

            <ChoiceGroup
              id="saml-signUp"
              v-model="signUp"
              type="radio"
              :legend="t('sso.signUpLegend')"
              :hint="t('sso.signUpHint')"
              :options="signUpOptions"
              :error="errors.signUp"
            />
            <FormField
              v-if="form.signUp === 'allowedDomains'"
              id="saml-allowedDomains"
              v-slot="field"
              :label="t('sso.allowedDomains')"
              :hint="t('sso.allowedDomainsHint')"
              :error="errors.allowedDomains"
            >
              <Textarea v-bind="field" v-model="form.allowedDomains" spellcheck="false" rows="3" />
            </FormField>

            <fieldset class="grid gap-4" aria-describedby="saml-roles-hint">
              <legend class="text-base font-semibold">{{ t('sso.roles.heading') }}</legend>
              <p id="saml-roles-hint" class="text-muted-foreground max-w-prose text-sm">{{ t('sso.roles.hint') }}</p>
              <FormField id="saml-roleAttribute" v-slot="field" :label="t('saml.attributes.role')" :hint="t('saml.attributes.roleHint')" :error="errors.roleAttribute">
                <Input v-bind="field" v-model="form.roleAttribute" autocomplete="off" spellcheck="false" maxlength="300" />
              </FormField>
              <p v-if="errors.roleMappings" id="saml-roleMappings-error" class="text-destructive text-sm">{{ errors.roleMappings }}</p>
              <ul v-if="form.roleMappings.length" class="grid gap-3" data-testid="saml-mappings">
                <li v-for="(mapping, index) in form.roleMappings" :key="index" class="grid items-end gap-3 sm:grid-cols-[1fr_12rem_auto]">
                  <FormField :id="`saml-mapping-${index}-value`" v-slot="field" :label="t('sso.roles.value', { number: index + 1 })">
                    <Input
                      v-bind="field"
                      v-model="mapping.value"
                      autocomplete="off"
                      spellcheck="false"
                      maxlength="200"
                      :aria-invalid="errors.roleMappings && !mapping.value.trim() ? 'true' : undefined"
                      :aria-describedby="errors.roleMappings && !mapping.value.trim() ? 'saml-roleMappings-error' : undefined"
                      :data-saml-mapping-invalid="errors.roleMappings && !mapping.value.trim() ? '' : undefined"
                    />
                  </FormField>
                  <FormField :id="`saml-mapping-${index}-role`" v-slot="field" :label="t('sso.roles.role', { number: index + 1 })">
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
              <Button id="saml-add-mapping" type="button" variant="outline" class="w-fit" data-testid="saml-add-mapping" @click="addMapping">
                <PlusIcon aria-hidden="true" />
                {{ t('sso.roles.add') }}
              </Button>
            </fieldset>

            <ChoiceGroup
              id="saml-enabled"
              v-model="enabled"
              type="checkbox"
              :legend="t('sso.enabledLegend')"
              :options="[{ value: 'on', label: t('saml.enabled') }]"
            />
            <ChoiceGroup
              id="saml-localSignInDisabled"
              v-model="localSignInDisabled"
              type="checkbox"
              :legend="t('sso.localSignInLegend')"
              :hint="t('saml.localSignInHint')"
              :options="[{ value: 'on', label: t('sso.localSignInDisabled') }]"
              :error="errors.localSignInDisabled"
            />

            <div class="flex flex-wrap gap-3">
              <Button type="submit" :disabled="saving" data-testid="saml-save">
                {{ saving ? t('sso.saving') : t('saml.save') }}
              </Button>
              <Button v-if="stored.configured" type="button" variant="outline" :disabled="removing" data-testid="saml-remove" @click="remove">
                {{ t('saml.remove') }}
              </Button>
            </div>
          </form>
        </template>
      </CardContent>
    </Card>
  </section>
</template>
