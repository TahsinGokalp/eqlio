<script setup lang="ts">
import { computed, nextTick, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { api, ApiError, ConflictError, ForbiddenError, UnauthorizedError } from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader } from '@/components/ui/card'
import { FieldGroup } from '@/components/ui/field'
import { Input } from '@/components/ui/input'
import { commonErrorMessage, isEmail } from '@/lib/errors'
import { safeRedirect } from '@/router/redirect'
import { loadSession, session, signIn, signInWithDirectory } from '@/session'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()

const email = ref('')
const password = ref('')
const errors = ref<{ email?: string; password?: string; form?: string }>({})
const submitting = ref(false)

const ssoErrors = [
  'notConfigured',
  'provider',
  'expired',
  'cancelled',
  'emailMissing',
  'emailNotVerified',
  'noAccount',
  'domainNotAllowed',
  'disabled',
  'linkedElsewhere',
  'invitationExpired',
] as const

/** Why the last sign-in through the identity provider did not work, from the address the API sent the browser to. */
const ssoError = computed(() => {
  const code = route.query.ssoError
  if (typeof code !== 'string' || !code) {
    return ''
  }
  return (ssoErrors as readonly string[]).includes(code) ? t(`auth.sso.errors.${code}`) : t('auth.sso.errors.unknown')
})

const ssoHref = computed(() => {
  const redirect = safeRedirect(route.query.redirect)
  return api.singleSignOnUrl(typeof redirect === 'string' ? redirect : undefined)
})

/** With both a directory and Eqlio passwords allowed, one form shows at a time; the directory's first. */
const mode = ref<'directory' | 'local'>('directory')
const showDirectory = computed(() => session.signIn.ldap && (mode.value === 'directory' || !session.signIn.local))
const showLocal = computed(() => session.signIn.local && (mode.value === 'local' || !session.signIn.ldap))
const showOtherForm = computed(() => session.signIn.ldap && session.signIn.local)

async function switchForm() {
  mode.value = showDirectory.value ? 'local' : 'directory'
  errors.value = {}
  directoryErrors.value = {}
  password.value = ''
  directoryPassword.value = ''
  await nextTick()
  document.getElementById(showDirectory.value ? 'login-userName' : 'login-email')?.focus()
}

const userName = ref('')
const directoryPassword = ref('')
const directoryErrors = ref<{ userName?: string; password?: string; form?: string }>({})
const directorySubmitting = ref(false)

const refusals = ['noAccount', 'domainNotAllowed', 'disabled', 'linkedElsewhere', 'invitationExpired']

async function submitDirectory() {
  directoryErrors.value = {}
  if (!userName.value.trim()) {
    directoryErrors.value.userName = t('auth.ldap.userNameRequired')
  }
  if (!directoryPassword.value) {
    // Never sent empty: the directory would take it as an anonymous sign-in.
    directoryErrors.value.password = t('auth.passwordRequired')
  }
  if (directoryErrors.value.userName || directoryErrors.value.password) {
    await nextTick()
    document.getElementById(directoryErrors.value.userName ? 'login-userName' : 'login-directoryPassword')?.focus()
    return
  }

  directorySubmitting.value = true
  try {
    await signInWithDirectory(userName.value.trim(), directoryPassword.value)
    await router.replace(safeRedirect(route.query.redirect))
  } catch (error) {
    directoryPassword.value = ''
    let message: string
    if (error instanceof UnauthorizedError) {
      message = t('auth.ldap.failed')
    } else if (error instanceof ForbiddenError && (error.code === 'emailMissing' || error.code === 'emailNotVerified')) {
      message = t(`auth.ldap.errors.${error.code}`)
    } else if (error instanceof ForbiddenError && error.code && refusals.includes(error.code)) {
      message = t(`auth.sso.errors.${error.code}`)
    } else if (error instanceof ConflictError && error.code === 'notConfigured') {
      message = t('auth.ldap.notConfigured')
      await loadSession(true).catch(() => undefined)
    } else if (error instanceof ApiError && error.status === 503) {
      message = t('auth.ldap.unavailable')
    } else {
      message = commonErrorMessage(error, t)
    }
    directoryErrors.value = { form: message }
  } finally {
    directorySubmitting.value = false
  }
}

const samlHref = computed(() => {
  const redirect = safeRedirect(route.query.redirect)
  return api.samlUrl(typeof redirect === 'string' ? redirect : undefined)
})

async function focusFirstError() {
  await nextTick()
  if (errors.value.email) {
    document.getElementById('login-email')?.focus()
  } else if (errors.value.password) {
    document.getElementById('login-password')?.focus()
  }
}

async function submit() {
  errors.value = {}
  if (!isEmail(email.value)) {
    errors.value.email = t('auth.invalidEmail')
  }
  if (!password.value) {
    errors.value.password = t('auth.passwordRequired')
  }
  if (errors.value.email || errors.value.password) {
    await focusFirstError()
    return
  }

  submitting.value = true
  try {
    await signIn(email.value.trim(), password.value)
    await router.replace(safeRedirect(route.query.redirect))
  } catch (error) {
    password.value = ''
    if (error instanceof ConflictError && error.code === 'localSignInDisabled') {
      // Turned off since the page was loaded: show only the identity provider.
      errors.value = { form: t('auth.sso.localDisabled') }
      await loadSession(true).catch(() => undefined)
    } else {
      errors.value = {
        form: error instanceof UnauthorizedError ? t('auth.login.failed') : commonErrorMessage(error, t),
      }
    }
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <Card class="w-full max-w-sm">
    <CardHeader>
      <PageHeading>{{ t('auth.login.title') }}</PageHeading>
      <CardDescription>{{ showDirectory ? t('auth.ldap.intro') : t('auth.login.intro') }}</CardDescription>
    </CardHeader>
    <CardContent class="grid gap-4">
      <Alert v-if="ssoError" variant="destructive" role="alert" data-testid="sso-error">
        <AlertDescription>{{ ssoError }}</AlertDescription>
      </Alert>
      <Alert v-if="errors.form && !session.signIn.local" variant="destructive" role="alert" data-testid="form-error">
        <AlertDescription>{{ errors.form }}</AlertDescription>
      </Alert>
      <template v-if="session.signIn.singleSignOn || session.signIn.saml">
        <Button
          v-if="session.signIn.singleSignOn"
          as-child
          size="lg"
          class="w-full"
          :variant="session.signIn.local || session.signIn.ldap ? 'outline' : 'default'"
        >
          <a :href="ssoHref" data-testid="sso-sign-in">{{ t('auth.sso.button') }}</a>
        </Button>
        <Button v-if="session.signIn.saml" as-child size="lg" class="w-full" :variant="session.signIn.local || session.signIn.ldap ? 'outline' : 'default'">
          <a :href="samlHref" data-testid="saml-sign-in">{{ session.signIn.singleSignOn ? t('auth.sso.samlButton') : t('auth.sso.button') }}</a>
        </Button>
        <p v-if="session.signIn.local || session.signIn.ldap" class="text-muted-foreground text-center text-sm">
          {{ showDirectory ? t('auth.ldap.or') : t('auth.sso.or') }}
        </p>
      </template>
      <p v-else-if="!session.signIn.local && !session.signIn.ldap" class="text-muted-foreground" data-testid="no-sign-in">{{ t('auth.sso.unavailable') }}</p>
      <form v-if="showDirectory" class="grid gap-4" novalidate data-testid="ldap-form" @submit.prevent="submitDirectory">
        <Alert v-if="directoryErrors.form" variant="destructive" role="alert" data-testid="ldap-error">
          <AlertDescription>{{ directoryErrors.form }}</AlertDescription>
        </Alert>
        <FieldGroup>
          <FormField id="login-userName" v-slot="field" :label="t('auth.ldap.userName')" :hint="t('auth.ldap.userNameHint')" :error="directoryErrors.userName">
            <Input v-bind="field" v-model="userName" autocomplete="username" autocapitalize="none" spellcheck="false" maxlength="256" required />
          </FormField>
          <FormField id="login-directoryPassword" v-slot="field" :label="t('auth.password')" :error="directoryErrors.password">
            <Input v-bind="field" v-model="directoryPassword" type="password" autocomplete="current-password" required />
          </FormField>
        </FieldGroup>
        <Button type="submit" size="lg" class="w-full" :disabled="directorySubmitting" data-testid="ldap-submit">
          {{ directorySubmitting ? t('auth.login.submitting') : t('auth.login.submit') }}
        </Button>
      </form>
      <form v-if="showLocal" class="grid gap-4" novalidate @submit.prevent="submit">
        <Alert v-if="errors.form" variant="destructive" role="alert" data-testid="form-error">
          <AlertDescription>{{ errors.form }}</AlertDescription>
        </Alert>
        <FieldGroup>
          <FormField id="login-email" v-slot="field" :label="t('auth.email')" :error="errors.email">
            <Input v-bind="field" v-model="email" type="email" autocomplete="username" required />
          </FormField>
          <FormField id="login-password" v-slot="field" :label="t('auth.password')" :error="errors.password">
            <Input v-bind="field" v-model="password" type="password" autocomplete="current-password" required />
          </FormField>
        </FieldGroup>
        <Button type="submit" size="lg" class="w-full" :disabled="submitting">
          {{ submitting ? t('auth.login.submitting') : t('auth.login.submit') }}
        </Button>
      </form>
      <Button
        v-if="showOtherForm"
        type="button"
        variant="link"
        class="h-auto justify-self-center whitespace-normal text-center"
        data-testid="login-switch"
        @click="switchForm"
      >
        {{ showDirectory ? t('auth.ldap.useLocal') : t('auth.ldap.useDirectory') }}
      </Button>
    </CardContent>
  </Card>
</template>
