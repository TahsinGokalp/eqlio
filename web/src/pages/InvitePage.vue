<script setup lang="ts">
import { nextTick, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { api, ConflictError, NotFoundError, ValidationError, type UserRole } from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader } from '@/components/ui/card'
import { FieldGroup } from '@/components/ui/field'
import { Input } from '@/components/ui/input'
import { commonErrorMessage, minimumPasswordLength } from '@/lib/errors'
import { acceptInvitation, loadSession, session } from '@/session'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()

// The secret is in the fragment, so it never reaches a server log.
const token = route.hash.replace(/^#/, '')

const state = ref<'checking' | 'ready' | 'invalid' | 'failed'>('checking')
const invited = ref<{ email: string; role: UserRole } | null>(null)
const password = ref('')
const confirmation = ref('')
const errors = ref<{ password?: string; confirmation?: string; form?: string }>({})
const submitting = ref(false)

onMounted(async () => {
  if (!token) {
    state.value = 'invalid'
    return
  }

  try {
    invited.value = await api.lookupInvitation(token)
    state.value = 'ready'
  } catch (error) {
    state.value = error instanceof NotFoundError ? 'invalid' : 'failed'
  }
})

async function focusFirstError() {
  await nextTick()
  const first = (['password', 'confirmation'] as const).find((field) => errors.value[field])
  if (first) {
    document.getElementById(`invite-${first}`)?.focus()
  }
}

async function submit() {
  errors.value = {}
  if (password.value.length < minimumPasswordLength) {
    errors.value.password = t('auth.passwordTooShort')
  } else if (confirmation.value !== password.value) {
    errors.value.confirmation = t('auth.setup.mismatch')
  }
  if (Object.keys(errors.value).length > 0) {
    await focusFirstError()
    return
  }

  submitting.value = true
  try {
    await acceptInvitation(token, password.value)
    // Drop the used link from the address bar and the history.
    await router.replace({ name: 'projects' })
  } catch (error) {
    if (error instanceof NotFoundError) {
      state.value = 'invalid'
    } else if (error instanceof ConflictError && error.code === 'localSignInDisabled') {
      await loadSession(true).catch(() => undefined)
    } else if (error instanceof ValidationError && error.has('password')) {
      errors.value = { password: t('auth.passwordRejected') }
      await focusFirstError()
    } else {
      errors.value = { form: commonErrorMessage(error, t) }
    }
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <Card class="w-full max-w-md">
    <CardHeader>
      <PageHeading>{{ t('users.accept.title') }}</PageHeading>
      <CardDescription v-if="state === 'ready' && invited" data-testid="invite-intro">
        {{
          session.signIn.local
            ? t('users.accept.intro', { email: invited.email, role: t(`users.roles.${invited.role}`) })
            : t('users.accept.ssoIntro', { email: invited.email, role: t(`users.roles.${invited.role}`) })
        }}
      </CardDescription>
    </CardHeader>
    <CardContent>
      <p v-if="state === 'checking'" class="text-muted-foreground" role="status">{{ t('users.accept.checking') }}</p>
      <div v-else-if="state === 'invalid' || state === 'failed'" class="grid gap-4">
        <Alert variant="destructive" role="alert" data-testid="invite-invalid">
          <AlertDescription>{{ state === 'invalid' ? t('users.accept.invalid') : t('common.errors.generic') }}</AlertDescription>
        </Alert>
        <RouterLink :to="{ name: 'login' }" class="text-primary w-fit underline underline-offset-4">{{ t('users.accept.toLogin') }}</RouterLink>
      </div>
      <div v-else-if="!session.signIn.local" class="grid gap-4">
        <Button v-if="session.signIn.singleSignOn" as-child size="lg" class="w-full">
          <a :href="api.singleSignOnUrl()" data-testid="invite-sso">{{ t('auth.sso.button') }}</a>
        </Button>
        <Button v-if="session.signIn.saml" as-child size="lg" class="w-full">
          <a :href="api.samlUrl()" data-testid="invite-saml">{{ session.signIn.singleSignOn ? t('auth.sso.samlButton') : t('auth.sso.button') }}</a>
        </Button>
        <template v-if="session.signIn.ldap">
          <p class="text-muted-foreground text-sm">{{ t('auth.ldap.invitation', { email: invited?.email }) }}</p>
          <Button as-child size="lg" class="w-full" :variant="session.signIn.singleSignOn || session.signIn.saml ? 'outline' : 'default'">
            <RouterLink :to="{ name: 'login' }" data-testid="invite-ldap">{{ t('auth.ldap.button') }}</RouterLink>
          </Button>
        </template>
        <p v-if="!session.signIn.singleSignOn && !session.signIn.saml && !session.signIn.ldap" class="text-muted-foreground">{{ t('auth.sso.unavailable') }}</p>
      </div>
      <form v-else class="grid gap-4" novalidate @submit.prevent="submit">
        <Alert v-if="errors.form" variant="destructive" role="alert">
          <AlertDescription>{{ errors.form }}</AlertDescription>
        </Alert>
        <!-- Lets password managers store the password with the right account. -->
        <input type="text" class="sr-only" :value="invited?.email" autocomplete="username" readonly tabindex="-1" aria-hidden="true" />
        <FieldGroup>
          <FormField id="invite-password" v-slot="field" :label="t('auth.password')" :hint="t('auth.passwordHint')" :error="errors.password">
            <Input v-bind="field" v-model="password" type="password" autocomplete="new-password" required />
          </FormField>
          <FormField id="invite-confirmation" v-slot="field" :label="t('auth.setup.confirmPassword')" :error="errors.confirmation">
            <Input v-bind="field" v-model="confirmation" type="password" autocomplete="new-password" required />
          </FormField>
        </FieldGroup>
        <Button type="submit" size="lg" class="w-full" :disabled="submitting" data-testid="invite-submit">
          {{ submitting ? t('users.accept.submitting') : t('users.accept.submit') }}
        </Button>
        <template v-if="session.signIn.singleSignOn || session.signIn.saml">
          <p class="text-muted-foreground text-center text-sm">{{ t('users.accept.ssoAlternative', { email: invited?.email }) }}</p>
          <Button v-if="session.signIn.singleSignOn" as-child size="lg" variant="outline" class="w-full">
            <a :href="api.singleSignOnUrl()" data-testid="invite-sso">{{ t('auth.sso.button') }}</a>
          </Button>
          <Button v-if="session.signIn.saml" as-child size="lg" variant="outline" class="w-full">
            <a :href="api.samlUrl()" data-testid="invite-saml">{{ session.signIn.singleSignOn ? t('auth.sso.samlButton') : t('auth.sso.button') }}</a>
          </Button>
        </template>
        <template v-if="session.signIn.ldap">
          <p class="text-muted-foreground text-center text-sm">{{ t('auth.ldap.invitation', { email: invited?.email }) }}</p>
          <Button as-child size="lg" variant="outline" class="w-full">
            <RouterLink :to="{ name: 'login' }" data-testid="invite-ldap">{{ t('auth.ldap.button') }}</RouterLink>
          </Button>
        </template>
      </form>
    </CardContent>
  </Card>
</template>
