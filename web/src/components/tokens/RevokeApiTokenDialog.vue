<script setup lang="ts">
import { ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, NotFoundError, type ApiToken } from '@/api'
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
import { commonErrorMessage } from '@/lib/errors'

const props = defineProps<{ token: ApiToken }>()
const open = defineModel<boolean>('open', { required: true })
const emit = defineEmits<{ revoked: [] }>()

const { t } = useI18n()

const revoking = ref(false)
const error = ref('')

watch(open, (value) => {
  if (value) {
    error.value = ''
  }
})

async function confirm() {
  error.value = ''
  revoking.value = true

  try {
    await api.revokeApiToken(props.token.id)
    open.value = false
    emit('revoked')
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      open.value = false
      emit('revoked')
    } else {
      error.value = commonErrorMessage(failure, t, 'api.revoke.failed')
    }
  } finally {
    revoking.value = false
  }
}
</script>

<template>
  <Dialog v-model:open="open">
    <DialogContent class="sm:max-w-md" role="alertdialog">
      <DialogHeader>
        <DialogTitle>{{ t('api.revoke.title', { name: token.name }) }}</DialogTitle>
        <DialogDescription>{{ t('api.revoke.body') }}</DialogDescription>
      </DialogHeader>

      <Alert v-if="error" variant="destructive" role="alert">
        <AlertDescription>{{ error }}</AlertDescription>
      </Alert>

      <DialogFooter>
        <Button type="button" variant="outline" data-testid="revoke-cancel" @click="open = false">{{ t('common.cancel') }}</Button>
        <Button type="button" variant="destructive" data-testid="revoke-confirm" :disabled="revoking" @click="confirm">
          {{ revoking ? t('api.revoke.revoking') : t('api.revoke.confirm') }}
        </Button>
      </DialogFooter>
    </DialogContent>
  </Dialog>
</template>
