<script setup lang="ts">
import { ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, ConflictError, NotFoundError } from '@/api'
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

const props = defineProps<{ scanId: string }>()
const open = defineModel<boolean>('open', { required: true })
const emit = defineEmits<{ deleted: [] }>()

const { t } = useI18n()

const deleting = ref(false)
const error = ref('')

watch(open, (value) => {
  if (value) {
    error.value = ''
  }
})

async function confirm() {
  error.value = ''
  deleting.value = true

  try {
    await api.deleteScan(props.scanId)
    open.value = false
    emit('deleted')
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      // Already gone; the outcome is the same.
      open.value = false
      emit('deleted')
    } else if (failure instanceof ConflictError) {
      error.value = t('results.delete.auditLocked')
    } else {
      error.value = commonErrorMessage(failure, t, 'results.delete.failed')
    }
  } finally {
    deleting.value = false
  }
}
</script>

<template>
  <Dialog v-model:open="open">
    <DialogContent class="sm:max-w-md" role="alertdialog">
      <DialogHeader>
        <DialogTitle>{{ t('results.delete.title') }}</DialogTitle>
        <DialogDescription>
          {{ t('results.delete.body') }}
        </DialogDescription>
      </DialogHeader>

      <Alert v-if="error" variant="destructive" role="alert">
        <AlertDescription>{{ error }}</AlertDescription>
      </Alert>

      <DialogFooter>
        <Button type="button" variant="outline" data-testid="delete-cancel" @click="open = false">{{ t('common.cancel') }}</Button>
        <Button type="button" variant="destructive" data-testid="delete-confirm" :disabled="deleting" @click="confirm">
          {{ deleting ? t('results.delete.deleting') : t('results.delete.confirm') }}
        </Button>
      </DialogFooter>
    </DialogContent>
  </Dialog>
</template>
