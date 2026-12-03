<script setup lang="ts">
import { nextTick, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { UnauthorizedError } from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader } from '@/components/ui/card'
import { FieldGroup } from '@/components/ui/field'
import { Input } from '@/components/ui/input'
import { commonErrorMessage, isEmail } from '@/lib/errors'
import { safeRedirect } from '@/router/redirect'
import { signIn } from '@/session'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()

const email = ref('')
const password = ref('')
const errors = ref<{ email?: string; password?: string; form?: string }>({})
const submitting = ref(false)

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
    errors.value = {
      form: error instanceof UnauthorizedError ? t('auth.login.failed') : commonErrorMessage(error, t),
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
      <CardDescription>{{ t('auth.login.intro') }}</CardDescription>
    </CardHeader>
    <CardContent>
      <form class="grid gap-4" novalidate @submit.prevent="submit">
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
    </CardContent>
  </Card>
</template>
