<script setup lang="ts">
import { PlusIcon, Trash2Icon } from '@lucide/vue'
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import {
  api,
  ConflictError,
  ldapGroupSources,
  ldapSecurityModes,
  singleSignOnSignUps,
  UnauthorizedError,
  ValidationError,
  type LdapGroupSource,
  type LdapSecurity,
  type LdapSettings,
  type LdapSettingsInput,
  type LdapUserTestResult,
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
import { loadSession } from '@/session'

/** The LDAP directory (Active Directory, OpenLDAP …) users may sign in with. Owners only. */
const { t } = useI18n()

const fields = [
  'host',
  'port',
  'security',
  'trustedCertificate',
  'bindDn',
  'bindPassword',
  'searchBase',
  'userFilter',
  'emailAttribute',
  'nameAttribute',
  'groupSource',
  'groupAttribute',
  'groupSearchBase',
  'groupFilter',
  'signUp',
  'allowedDomains',
  'roleMappings',
  'localSignInDisabled',
] as const
type Field = (typeof fields)[number]

const mappingRoles = ['viewer', 'member', 'admin'] as const
const defaultPort: Record<LdapSecurity, number> = { ldaps: 636, startTls: 389, none: 389 }

const selectClass =
  'border-input bg-background focus-visible:ring-ring h-9 w-full rounded-md border px-3 text-sm outline-hidden focus-visible:ring-2 aria-invalid:border-destructive'

const stored = ref<LdapSettings | null>(null)
const loadState = ref<'loading' | 'ready' | 'loadFailed'>('loading')

interface Form {
  host: string
  port: string
  security: LdapSecurity
  verifyCertificate: string[]
  trustedCertificate: string
  bindDn: string
  bindPassword: string
  searchBase: string
  userFilter: string
  emailAttribute: string
  nameAttribute: string
  trustEmail: string[]
  groupSource: LdapGroupSource
  groupAttribute: string
  groupSearchBase: string
  groupFilter: string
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

function formOf(settings: LdapSettings | null): Form {
  return {
    host: settings?.host ?? '',
    port: String(settings?.port ?? 636),
    security: settings?.security ?? 'ldaps',
    verifyCertificate: (settings?.verifyCertificate ?? true) ? ['on'] : [],
    trustedCertificate: settings?.trustedCertificate ?? '',
    bindDn: settings?.bindDn ?? '',
    bindPassword: '',
    searchBase: settings?.searchBase ?? '',
    userFilter: settings?.userFilter ?? '(&(objectClass=inetOrgPerson)(uid={username}))',
    emailAttribute: settings?.emailAttribute ?? 'mail',
    nameAttribute: settings?.nameAttribute ?? '',
    trustEmail: (settings?.trustEmail ?? true) ? ['on'] : [],
    groupSource: settings?.groupSource ?? 'none',
    groupAttribute: settings?.groupAttribute ?? 'memberOf',
    groupSearchBase: settings?.groupSearchBase ?? '',
    groupFilter: settings?.groupFilter ?? '(&(objectClass=groupOfNames)(member={dn}))',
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
    stored.value = await api.getLdapSettings()
    form.value = formOf(stored.value)
    loadState.value = 'ready'
  } catch (failure) {
    if (!(failure instanceof UnauthorizedError)) {
      loadState.value = 'loadFailed'
    }
  }
}

function listModel(key: 'enabled' | 'trustEmail' | 'verifyCertificate' | 'localSignInDisabled') {
  return computed({
    get: () => form.value[key],
    set: (value: string[]) => {
      form.value[key] = value
    },
  })
}
const enabled = listModel('enabled')
const trustEmail = listModel('trustEmail')
const verifyCertificate = listModel('verifyCertificate')
const localSignInDisabled = listModel('localSignInDisabled')

function textModel<K extends 'security' | 'groupSource' | 'signUp'>(key: K) {
  return computed({
    get: () => form.value[key] as string,
    set: (value: string) => {
      form.value[key] = value as Form[K]
    },
  })
}
const security = textModel('security')
const groupSource = textModel('groupSource')
const signUp = textModel('signUp')

// The usual port follows the connection type, unless another port was entered.
watch(
  () => form.value.security,
  (now, before) => {
    if (form.value.port.trim() === String(defaultPort[before])) {
      form.value.port = String(defaultPort[now])
    }
  },
)

const securityOptions = computed(() => ldapSecurityModes.map((value) => ({ value, label: t(`ldap.security.${value}`) })))
const groupSourceOptions = computed(() => ldapGroupSources.map((value) => ({ value, label: t(`ldap.groups.source.${value}`) })))
const signUpOptions = computed(() => singleSignOnSignUps.map((value) => ({ value, label: t(`sso.signUp.${value}`) })))

const passwordHint = computed(() => {
  if (stored.value?.bindPasswordUnreadable) {
    return t('ldap.bindPasswordHintUnreadable')
  }
  return stored.value?.hasBindPassword ? t('ldap.bindPasswordHintStored') : t('ldap.bindPasswordHint')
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
  void nextTick(() => document.getElementById(`ldap-mapping-${index}-value`)?.focus())
}

function removeMapping(index: number) {
  form.value.roleMappings.splice(index, 1)
  void nextTick(() => document.getElementById(index > 0 ? `ldap-mapping-${index - 1}-value` : 'ldap-add-mapping')?.focus())
}

function isFilter(value: string, ...placeholders: string[]) {
  const filter = value.trim()
  return filter.startsWith('(') && filter.endsWith(')') && placeholders.some((placeholder) => filter.includes(placeholder))
}

function validate(): Partial<Record<Field, string>> {
  const result: Partial<Record<Field, string>> = {}
  if (!form.value.host.trim() || /[\s/:]/.test(form.value.host.trim().replace(/^\[.*\]$/, ''))) {
    result.host = t('ldap.errors.host')
  }
  const port = Number(form.value.port)
  if (!Number.isInteger(port) || port < 1 || port > 65535) {
    result.port = t('ldap.errors.port')
  }
  if (!form.value.bindDn.trim()) {
    result.bindDn = t('ldap.errors.bindDn')
  }
  if (!form.value.bindPassword && !stored.value?.hasBindPassword) {
    result.bindPassword = t('ldap.errors.bindPassword')
  }
  if (!form.value.searchBase.trim()) {
    result.searchBase = t('ldap.errors.searchBase')
  }
  if (!isFilter(form.value.userFilter, '{username}')) {
    result.userFilter = t('ldap.errors.userFilter')
  }
  if (form.value.groupSource === 'search' && !isFilter(form.value.groupFilter, '{dn}', '{username}')) {
    result.groupFilter = t('ldap.errors.groupFilter')
  }
  if (form.value.signUp === 'allowedDomains' && domains().length === 0) {
    result.allowedDomains = t('sso.errors.allowedDomainsRequired')
  }
  if (form.value.roleMappings.some((mapping) => !mapping.value.trim())) {
    result.roleMappings = t('sso.errors.roleMappings')
  } else if (form.value.roleMappings.length > 0 && form.value.groupSource === 'none') {
    result.groupSource = t('ldap.errors.groupSourceRequired')
  }
  return result
}

function toInput(): LdapSettingsInput {
  const input: LdapSettingsInput = {
    enabled: form.value.enabled.length > 0,
    host: form.value.host.trim(),
    port: Number(form.value.port),
    security: form.value.security,
    verifyCertificate: form.value.verifyCertificate.length > 0,
    trustedCertificate: form.value.trustedCertificate.trim(),
    bindDn: form.value.bindDn.trim(),
    searchBase: form.value.searchBase.trim(),
    userFilter: form.value.userFilter.trim(),
    emailAttribute: form.value.emailAttribute.trim(),
    nameAttribute: form.value.nameAttribute.trim(),
    trustEmail: form.value.trustEmail.length > 0,
    groupSource: form.value.groupSource,
    groupAttribute: form.value.groupAttribute.trim(),
    groupSearchBase: form.value.groupSearchBase.trim(),
    groupFilter: form.value.groupFilter.trim(),
    signUp: form.value.signUp,
    allowedDomains: domains(),
    roleMappings: form.value.roleMappings.map((mapping) => ({ value: mapping.value.trim(), role: mapping.role })),
    localSignInDisabled: form.value.localSignInDisabled.length > 0,
  }
  if (form.value.bindPassword) {
    input.bindPassword = form.value.bindPassword
  }
  return input
}

const conflictCodes = ['linkFirst', 'notEnabled'] as const
const sharedErrors: Field[] = ['signUp', 'allowedDomains', 'roleMappings']

async function save() {
  formError.value = ''
  errors.value = validate()
  if (await focusFirstError()) {
    return
  }

  saving.value = true
  try {
    stored.value = await api.updateLdapSettings(toInput())
    // The password is gone from the page as soon as it is saved.
    form.value = formOf(stored.value)
    toast.success(t('ldap.saved'))
    await loadSession(true).catch(() => undefined)
  } catch (failure) {
    if (failure instanceof ValidationError) {
      for (const field of fields) {
        if (failure.has(field)) {
          errors.value[field] = sharedErrors.includes(field) ? t(`sso.errors.${field}`) : t(`ldap.errors.${field}`)
        }
      }
    } else if (failure instanceof ConflictError && (conflictCodes as readonly string[]).includes(failure.code ?? '')) {
      errors.value.localSignInDisabled = t(`ldap.errors.localSignIn.${failure.code}`)
    }
    if (!(await focusFirstError()) && !(failure instanceof UnauthorizedError)) {
      formError.value = commonErrorMessage(failure, t, 'ldap.saveFailed')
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
  const target = field === 'roleMappings' ? (document.querySelector('[data-ldap-mapping-invalid]') as HTMLElement | null) : null
  ;(target ?? document.getElementById(`ldap-${field}`))?.focus()
  return true
}

const removing = ref(false)
async function remove() {
  removing.value = true
  try {
    await api.deleteLdapSettings()
    stored.value = await api.getLdapSettings()
    form.value = formOf(null)
    toast.success(t('ldap.removed'))
    await loadSession(true).catch(() => undefined)
  } catch (failure) {
    formError.value = commonErrorMessage(failure, t, 'ldap.removeFailed')
  } finally {
    removing.value = false
  }
}

const connectionResult = ref<{ ok: boolean; message: string } | null>(null)
const testingConnection = ref(false)

async function testConnection() {
  connectionResult.value = null
  testingConnection.value = true
  try {
    const result = await api.testLdapConnection()
    connectionResult.value = result.ok
      ? { ok: true, message: t('ldap.test.connectionOk') }
      : { ok: false, message: t('ldap.test.connectionFailed', { error: result.error ?? '' }) }
  } catch (failure) {
    connectionResult.value = {
      ok: false,
      message: failure instanceof ConflictError ? t('ldap.test.notConfigured') : commonErrorMessage(failure, t, 'ldap.test.error'),
    }
  } finally {
    testingConnection.value = false
  }
}

const testUserName = ref('')
const testPassword = ref('')
const testUserError = ref('')
const userResult = ref<LdapUserTestResult | null>(null)
const userFailure = ref('')
const testingUser = ref(false)

async function testUser() {
  userResult.value = null
  userFailure.value = ''
  testUserError.value = ''
  if (!testUserName.value.trim()) {
    testUserError.value = t('ldap.test.userNameRequired')
    await nextTick()
    document.getElementById('ldap-test-userName')?.focus()
    return
  }
  testingUser.value = true
  try {
    const result = await api.testLdapUser(testUserName.value.trim(), testPassword.value)
    if (result.found) {
      userResult.value = result
    } else {
      userFailure.value = t(`ldap.test.failure.${result.failure ?? 'directory'}`, { error: result.error ?? '' })
    }
  } catch (failure) {
    userFailure.value = failure instanceof ConflictError ? t('ldap.test.notConfigured') : commonErrorMessage(failure, t, 'ldap.test.error')
  } finally {
    // The password is not kept on the page.
    testPassword.value = ''
    testingUser.value = false
  }
}
</script>

<template>
  <section aria-labelledby="ldap-heading">
    <Card>
      <CardHeader>
        <CardTitle id="ldap-heading" as="h2" class="text-lg font-semibold">{{ t('ldap.heading') }}</CardTitle>
        <CardDescription class="max-w-prose">{{ t('ldap.intro') }}</CardDescription>
      </CardHeader>
      <CardContent class="grid gap-6">
        <p v-if="loadState === 'loading'" class="text-muted-foreground">{{ t('common.loading') }}</p>
        <Alert v-else-if="loadState === 'loadFailed'" variant="destructive">
          <AlertDescription>{{ t('sso.loadFailed') }}</AlertDescription>
        </Alert>

        <template v-else-if="stored">
          <p class="text-muted-foreground max-w-prose" data-testid="ldap-state">
            {{ !stored.configured ? t('ldap.notConfigured') : stored.enabled ? t('ldap.enabledState') : t('ldap.disabledState') }}
          </p>

          <form class="grid max-w-3xl gap-5" novalidate data-testid="ldap-settings-form" @submit.prevent="save">
            <Alert v-if="formError" variant="destructive" role="alert">
              <AlertDescription>{{ formError }}</AlertDescription>
            </Alert>

            <fieldset class="grid gap-4">
              <legend class="text-base font-semibold">{{ t('ldap.connection.heading') }}</legend>
              <div class="grid gap-5 sm:grid-cols-[1fr_8rem]">
                <FormField id="ldap-host" v-slot="field" :label="t('ldap.connection.host')" :hint="t('ldap.connection.hostHint')" :error="errors.host">
                  <Input v-bind="field" v-model="form.host" autocomplete="off" spellcheck="false" maxlength="253" />
                </FormField>
                <FormField id="ldap-port" v-slot="field" :label="t('ldap.connection.port')" :error="errors.port">
                  <Input v-bind="field" v-model="form.port" inputmode="numeric" autocomplete="off" maxlength="5" />
                </FormField>
              </div>
              <ChoiceGroup
                id="ldap-security"
                v-model="security"
                type="radio"
                :legend="t('ldap.security.legend')"
                :options="securityOptions"
                :error="errors.security"
              />
              <Alert v-if="form.security === 'none'" variant="destructive" data-testid="ldap-unencrypted">
                <AlertDescription>{{ t('ldap.security.noneWarning') }}</AlertDescription>
              </Alert>
              <template v-else>
                <ChoiceGroup
                  id="ldap-verifyCertificate"
                  v-model="verifyCertificate"
                  type="checkbox"
                  :legend="t('ldap.certificate.legend')"
                  :options="[{ value: 'on', label: t('ldap.certificate.verify') }]"
                />
                <Alert v-if="form.verifyCertificate.length === 0" variant="destructive" data-testid="ldap-no-verify">
                  <AlertDescription>{{ t('ldap.certificate.verifyOffWarning') }}</AlertDescription>
                </Alert>
                <FormField
                  id="ldap-trustedCertificate"
                  v-slot="field"
                  :label="t('ldap.certificate.trusted')"
                  :hint="t('ldap.certificate.trustedHint')"
                  :error="errors.trustedCertificate"
                >
                  <Textarea v-bind="field" v-model="form.trustedCertificate" spellcheck="false" rows="4" class="font-mono text-xs" />
                </FormField>
              </template>
            </fieldset>

            <fieldset class="grid gap-4">
              <legend class="text-base font-semibold">{{ t('ldap.serviceAccount.heading') }}</legend>
              <p class="text-muted-foreground max-w-prose text-sm">{{ t('ldap.serviceAccount.hint') }}</p>
              <FormField id="ldap-bindDn" v-slot="field" :label="t('ldap.serviceAccount.bindDn')" :hint="t('ldap.serviceAccount.bindDnHint')" :error="errors.bindDn">
                <Input v-bind="field" v-model="form.bindDn" autocomplete="off" spellcheck="false" maxlength="1000" />
              </FormField>
              <FormField id="ldap-bindPassword" v-slot="field" :label="t('ldap.serviceAccount.bindPassword')" :hint="passwordHint" :error="errors.bindPassword">
                <Input v-bind="field" v-model="form.bindPassword" type="password" autocomplete="new-password" maxlength="1000" />
              </FormField>
            </fieldset>

            <fieldset class="grid gap-4">
              <legend class="text-base font-semibold">{{ t('ldap.users.heading') }}</legend>
              <FormField id="ldap-searchBase" v-slot="field" :label="t('ldap.users.searchBase')" :hint="t('ldap.users.searchBaseHint')" :error="errors.searchBase">
                <Input v-bind="field" v-model="form.searchBase" autocomplete="off" spellcheck="false" maxlength="1000" />
              </FormField>
              <FormField id="ldap-userFilter" v-slot="field" :label="t('ldap.users.filter')" :hint="t('ldap.users.filterHint')" :error="errors.userFilter">
                <Input v-bind="field" v-model="form.userFilter" autocomplete="off" spellcheck="false" maxlength="1000" class="font-mono" />
              </FormField>
              <div class="grid gap-5 sm:grid-cols-2">
                <FormField id="ldap-emailAttribute" v-slot="field" :label="t('ldap.users.email')" :error="errors.emailAttribute">
                  <Input v-bind="field" v-model="form.emailAttribute" autocomplete="off" spellcheck="false" maxlength="100" />
                </FormField>
                <FormField id="ldap-nameAttribute" v-slot="field" :label="t('ldap.users.name')" :hint="t('ldap.users.nameHint')" :error="errors.nameAttribute">
                  <Input v-bind="field" v-model="form.nameAttribute" autocomplete="off" spellcheck="false" maxlength="100" />
                </FormField>
              </div>
              <ChoiceGroup
                id="ldap-trustEmail"
                v-model="trustEmail"
                type="checkbox"
                :legend="t('ldap.trustEmailLegend')"
                :hint="t('ldap.trustEmailHint')"
                :options="[{ value: 'on', label: t('ldap.trustEmail') }]"
              />
            </fieldset>

            <ChoiceGroup
              id="ldap-signUp"
              v-model="signUp"
              type="radio"
              :legend="t('sso.signUpLegend')"
              :hint="t('sso.signUpHint')"
              :options="signUpOptions"
              :error="errors.signUp"
            />
            <FormField
              v-if="form.signUp === 'allowedDomains'"
              id="ldap-allowedDomains"
              v-slot="field"
              :label="t('sso.allowedDomains')"
              :hint="t('sso.allowedDomainsHint')"
              :error="errors.allowedDomains"
            >
              <Textarea v-bind="field" v-model="form.allowedDomains" spellcheck="false" rows="3" />
            </FormField>

            <fieldset class="grid gap-4" aria-describedby="ldap-roles-hint">
              <legend class="text-base font-semibold">{{ t('sso.roles.heading') }}</legend>
              <p id="ldap-roles-hint" class="text-muted-foreground max-w-prose text-sm">{{ t('ldap.groups.hint') }}</p>
              <ChoiceGroup
                id="ldap-groupSource"
                v-model="groupSource"
                type="radio"
                :legend="t('ldap.groups.source.legend')"
                :options="groupSourceOptions"
                :error="errors.groupSource"
              />
              <FormField
                v-if="form.groupSource === 'attribute'"
                id="ldap-groupAttribute"
                v-slot="field"
                :label="t('ldap.groups.attribute')"
                :hint="t('ldap.groups.attributeHint')"
                :error="errors.groupAttribute"
              >
                <Input v-bind="field" v-model="form.groupAttribute" autocomplete="off" spellcheck="false" maxlength="100" class="sm:w-80" />
              </FormField>
              <template v-if="form.groupSource === 'search'">
                <FormField
                  id="ldap-groupSearchBase"
                  v-slot="field"
                  :label="t('ldap.groups.searchBase')"
                  :hint="t('ldap.groups.searchBaseHint')"
                  :error="errors.groupSearchBase"
                >
                  <Input v-bind="field" v-model="form.groupSearchBase" autocomplete="off" spellcheck="false" maxlength="1000" />
                </FormField>
                <FormField id="ldap-groupFilter" v-slot="field" :label="t('ldap.groups.filter')" :hint="t('ldap.groups.filterHint')" :error="errors.groupFilter">
                  <Input v-bind="field" v-model="form.groupFilter" autocomplete="off" spellcheck="false" maxlength="1000" class="font-mono" />
                </FormField>
              </template>
              <p v-if="errors.roleMappings" id="ldap-roleMappings-error" class="text-destructive text-sm">{{ errors.roleMappings }}</p>
              <ul v-if="form.roleMappings.length" class="grid gap-3" data-testid="ldap-mappings">
                <li v-for="(mapping, index) in form.roleMappings" :key="index" class="grid items-end gap-3 sm:grid-cols-[1fr_12rem_auto]">
                  <FormField :id="`ldap-mapping-${index}-value`" v-slot="field" :label="t('ldap.groups.value', { number: index + 1 })">
                    <Input
                      v-bind="field"
                      v-model="mapping.value"
                      autocomplete="off"
                      spellcheck="false"
                      maxlength="200"
                      :aria-invalid="errors.roleMappings && !mapping.value.trim() ? 'true' : undefined"
                      :aria-describedby="errors.roleMappings && !mapping.value.trim() ? 'ldap-roleMappings-error' : undefined"
                      :data-ldap-mapping-invalid="errors.roleMappings && !mapping.value.trim() ? '' : undefined"
                    />
                  </FormField>
                  <FormField :id="`ldap-mapping-${index}-role`" v-slot="field" :label="t('sso.roles.role', { number: index + 1 })">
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
              <Button id="ldap-add-mapping" type="button" variant="outline" class="w-fit" data-testid="ldap-add-mapping" @click="addMapping">
                <PlusIcon aria-hidden="true" />
                {{ t('sso.roles.add') }}
              </Button>
            </fieldset>

            <ChoiceGroup
              id="ldap-enabled"
              v-model="enabled"
              type="checkbox"
              :legend="t('sso.enabledLegend')"
              :options="[{ value: 'on', label: t('ldap.enabled') }]"
            />
            <ChoiceGroup
              id="ldap-localSignInDisabled"
              v-model="localSignInDisabled"
              type="checkbox"
              :legend="t('sso.localSignInLegend')"
              :hint="t('ldap.localSignInHint')"
              :options="[{ value: 'on', label: t('sso.localSignInDisabled') }]"
              :error="errors.localSignInDisabled"
            />

            <div class="flex flex-wrap gap-3">
              <Button type="submit" :disabled="saving" data-testid="ldap-save">
                {{ saving ? t('sso.saving') : t('ldap.save') }}
              </Button>
              <Button v-if="stored.configured" type="button" variant="outline" :disabled="removing" data-testid="ldap-remove" @click="remove">
                {{ t('ldap.remove') }}
              </Button>
            </div>
          </form>

          <div v-if="stored.configured" class="grid max-w-3xl gap-4 border-t pt-6" data-testid="ldap-tests">
            <h3 class="text-base font-semibold">{{ t('ldap.test.heading') }}</h3>
            <p class="text-muted-foreground max-w-prose text-sm">{{ t('ldap.test.intro') }}</p>
            <Button type="button" variant="outline" class="w-full sm:w-fit" :disabled="testingConnection" data-testid="ldap-test-connection" @click="testConnection">
              {{ testingConnection ? t('ldap.test.running') : t('ldap.test.connection') }}
            </Button>
            <div role="status" aria-live="polite" data-testid="ldap-connection-result">
              <Alert v-if="connectionResult" :variant="connectionResult.ok ? 'default' : 'destructive'">
                <AlertDescription class="break-words">{{ connectionResult.message }}</AlertDescription>
              </Alert>
            </div>

            <form class="grid gap-4" novalidate data-testid="ldap-test-user-form" @submit.prevent="testUser">
              <div class="grid gap-5 sm:grid-cols-2">
                <FormField id="ldap-test-userName" v-slot="field" :label="t('ldap.test.userName')" :error="testUserError">
                  <Input v-bind="field" v-model="testUserName" autocomplete="off" autocapitalize="none" spellcheck="false" maxlength="256" />
                </FormField>
                <FormField id="ldap-test-password" v-slot="field" :label="t('ldap.test.password')" :hint="t('ldap.test.passwordHint')">
                  <Input v-bind="field" v-model="testPassword" type="password" autocomplete="off" maxlength="1000" />
                </FormField>
              </div>
              <Button type="submit" variant="outline" class="w-full sm:w-fit" :disabled="testingUser" data-testid="ldap-test-user">
                {{ testingUser ? t('ldap.test.running') : t('ldap.test.user') }}
              </Button>
            </form>
            <div role="status" aria-live="polite" data-testid="ldap-user-result">
              <Alert v-if="userFailure" variant="destructive">
                <AlertDescription class="break-words">{{ userFailure }}</AlertDescription>
              </Alert>
              <div v-else-if="userResult" class="grid gap-2">
                <p class="font-medium">{{ userResult.passwordChecked ? t('ldap.test.foundWithPassword') : t('ldap.test.found') }}</p>
                <dl class="grid gap-2 text-sm sm:grid-cols-[12rem_1fr]">
                  <dt class="font-medium">{{ t('ldap.test.dn') }}</dt>
                  <dd class="font-mono break-all">{{ userResult.dn }}</dd>
                  <dt class="font-medium">{{ t('ldap.test.email') }}</dt>
                  <dd class="break-all">{{ userResult.email ?? t('ldap.test.none') }}</dd>
                  <template v-if="userResult.name">
                    <dt class="font-medium">{{ t('ldap.test.name') }}</dt>
                    <dd class="break-all">{{ userResult.name }}</dd>
                  </template>
                  <dt class="font-medium">{{ t('ldap.test.groups') }}</dt>
                  <dd>
                    <ul v-if="userResult.groups.length" class="grid gap-1">
                      <li v-for="group in userResult.groups" :key="group" class="font-mono break-all">{{ group }}</li>
                    </ul>
                    <template v-else>{{ t('ldap.test.none') }}</template>
                  </dd>
                  <dt class="font-medium">{{ t('ldap.test.role') }}</dt>
                  <dd>{{ userResult.role ? t(`users.roles.${userResult.role}`) : t('ldap.test.roleNotMapped') }}</dd>
                  <dt class="font-medium">{{ t('ldap.test.teams') }}</dt>
                  <dd class="break-words">{{ userResult.teams.length ? userResult.teams.join(', ') : t('ldap.test.none') }}</dd>
                </dl>
              </div>
            </div>
          </div>
        </template>
      </CardContent>
    </Card>
  </section>
</template>
