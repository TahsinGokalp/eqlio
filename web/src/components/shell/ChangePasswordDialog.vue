<script setup lang="ts">
import { nextTick, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { toast } from 'vue-sonner'
import { api, ValidationError } from '@/api'
import FormField from '@/components/form/FormField.vue'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { FieldGroup } from '@/components/ui/field'
import { Input } from '@/components/ui/input'
import { commonErrorMessage, minimumPasswordLength } from '@/lib/errors'

const open = defineModel<boolean>('open', { required: true })
const emit = defineEmits<{ closed: [] }>()

const { t } = useI18n()

const current = ref('')
const next = ref('')
const errors = ref<{ current?: string; next?: string; form?: string }>({})
const saving = ref(false)

watch(open, (value) => {
  if (value) {
    current.value = ''
    next.value = ''
    errors.value = {}
  }
})

async function focusFirstError() {
  await nextTick()
  const field = errors.value.current ? 'password-current' : errors.value.next ? 'password-new' : undefined
  if (field) {
    document.getElementById(field)?.focus()
  }
}

async function submit() {
  errors.value = {}

  if (!current.value) {
    errors.value.current = t('auth.passwordRequired')
  }
  if (next.value.length < minimumPasswordLength) {
    errors.value.next = t('auth.passwordTooShort')
  }
  if (errors.value.current || errors.value.next) {
    await focusFirstError()
    return
  }

  saving.value = true
  try {
    await api.changePassword(current.value, next.value)
    open.value = false
    toast.success(t('auth.changePassword.done'))
  } catch (error) {
    if (error instanceof ValidationError && (error.has('currentPassword') || error.has('newPassword'))) {
      errors.value = {
        current: error.has('currentPassword') ? t('auth.changePassword.wrongCurrent') : undefined,
        next: error.has('newPassword') ? t('auth.passwordRejected') : undefined,
      }
      await focusFirstError()
    } else {
      errors.value = { form: commonErrorMessage(error, t) }
    }
  } finally {
    saving.value = false
  }
}

function closeAutoFocus(event: Event) {
  event.preventDefault()
  emit('closed')
}
</script>

<template>
  <Dialog v-model:open="open">
    <DialogContent class="sm:max-w-md" @close-auto-focus="closeAutoFocus">
      <form class="grid gap-4" novalidate @submit.prevent="submit">
        <DialogHeader>
          <DialogTitle>{{ t('auth.changePassword.title') }}</DialogTitle>
          <DialogDescription>{{ t('auth.changePassword.intro') }}</DialogDescription>
        </DialogHeader>

        <Alert v-if="errors.form" variant="destructive" role="alert">
          <AlertDescription>{{ errors.form }}</AlertDescription>
        </Alert>

        <FieldGroup>
          <FormField id="password-current" v-slot="field" :label="t('auth.changePassword.current')" :error="errors.current">
            <Input v-bind="field" v-model="current" type="password" autocomplete="current-password" required />
          </FormField>
          <FormField
            id="password-new"
            v-slot="field"
            :label="t('auth.changePassword.new')"
            :hint="t('auth.passwordHint')"
            :error="errors.next"
          >
            <Input v-bind="field" v-model="next" type="password" autocomplete="new-password" required />
          </FormField>
        </FieldGroup>

        <DialogFooter>
          <Button type="button" variant="outline" @click="open = false">{{ t('common.cancel') }}</Button>
          <Button type="submit" :disabled="saving">
            {{ saving ? t('auth.changePassword.submitting') : t('auth.changePassword.submit') }}
          </Button>
        </DialogFooter>
      </form>
    </DialogContent>
  </Dialog>
</template>
