<script setup lang="ts">
import { nextTick, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { toast } from 'vue-sonner'
import { ConflictError, ValidationError } from '@/api'
import FormField from '@/components/form/FormField.vue'
import PageHeading from '@/components/PageHeading.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader } from '@/components/ui/card'
import { FieldGroup } from '@/components/ui/field'
import { Input } from '@/components/ui/input'
import { commonErrorMessage, isEmail, minimumPasswordLength } from '@/lib/errors'
import { completeSetup, loadSession } from '@/session'

const { t } = useI18n()
const router = useRouter()

const email = ref('')
const password = ref('')
const confirmation = ref('')
const errors = ref<{ email?: string; password?: string; confirmation?: string; form?: string }>({})
const submitting = ref(false)

const fieldOrder = ['email', 'password', 'confirmation'] as const

async function focusFirstError() {
  await nextTick()
  const first = fieldOrder.find((field) => errors.value[field])
  if (first) {
    document.getElementById(`setup-${first}`)?.focus()
  }
}

async function submit() {
  errors.value = {}
  if (!isEmail(email.value)) {
    errors.value.email = t('auth.invalidEmail')
  }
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
    await completeSetup(email.value.trim(), password.value)
    await router.replace({ name: 'projects' })
  } catch (error) {
    if (error instanceof ConflictError) {
      toast.info(t('auth.setup.alreadyDone'))
      await loadSession(true)
      await router.replace({ name: 'login' })
      return
    }

    if (error instanceof ValidationError && (error.has('email') || error.has('password'))) {
      errors.value = {
        email: error.has('email') ? t('auth.invalidEmail') : undefined,
        password: error.has('password') ? t('auth.passwordRejected') : undefined,
      }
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
      <PageHeading>{{ t('auth.setup.title') }}</PageHeading>
      <CardDescription>{{ t('auth.setup.intro') }}</CardDescription>
    </CardHeader>
    <CardContent>
      <form class="grid gap-4" novalidate @submit.prevent="submit">
        <Alert v-if="errors.form" variant="destructive" role="alert">
          <AlertDescription>{{ errors.form }}</AlertDescription>
        </Alert>
        <FieldGroup>
          <FormField id="setup-email" v-slot="field" :label="t('auth.email')" :error="errors.email">
            <Input v-bind="field" v-model="email" type="email" autocomplete="username" required />
          </FormField>
          <FormField
            id="setup-password"
            v-slot="field"
            :label="t('auth.password')"
            :hint="t('auth.passwordHint')"
            :error="errors.password"
          >
            <Input v-bind="field" v-model="password" type="password" autocomplete="new-password" required />
          </FormField>
          <FormField
            id="setup-confirmation"
            v-slot="field"
            :label="t('auth.setup.confirmPassword')"
            :error="errors.confirmation"
          >
            <Input v-bind="field" v-model="confirmation" type="password" autocomplete="new-password" required />
          </FormField>
        </FieldGroup>
        <Button type="submit" size="lg" class="w-full" :disabled="submitting">
          {{ submitting ? t('auth.setup.submitting') : t('auth.setup.submit') }}
        </Button>
      </form>
    </CardContent>
  </Card>
</template>
