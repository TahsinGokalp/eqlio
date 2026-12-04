<script setup lang="ts">
import { ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api, NotFoundError } from '@/api'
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

/** Asks before a report is deleted with its files; the scan or audit stays. */
const props = defineProps<{ reportId: string; language: string; date: string; audit?: boolean }>()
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
    await (props.audit ? api.deleteAuditReport(props.reportId) : api.deleteReport(props.reportId))
    open.value = false
    emit('deleted')
  } catch (failure) {
    if (failure instanceof NotFoundError) {
      // Already gone; the outcome is the same.
      open.value = false
      emit('deleted')
    } else {
      error.value = commonErrorMessage(failure, t, 'reports.delete.failed')
    }
  } finally {
    deleting.value = false
  }
}
</script>

<template>
  <Dialog v-model:open="open">
    <DialogContent class="sm:max-w-md" role="alertdialog" data-testid="delete-report-dialog">
      <DialogHeader>
        <DialogTitle>{{ t('reports.delete.title') }}</DialogTitle>
        <DialogDescription>
          {{ t(audit ? 'auditResults.reports.deleteBody' : 'reports.delete.body', { language, date }) }}
        </DialogDescription>
      </DialogHeader>

      <Alert v-if="error" variant="destructive" role="alert">
        <AlertDescription>{{ error }}</AlertDescription>
      </Alert>

      <DialogFooter>
        <Button type="button" variant="outline" data-testid="delete-report-cancel" @click="open = false">{{ t('common.cancel') }}</Button>
        <Button type="button" variant="destructive" data-testid="delete-report-confirm" :disabled="deleting" @click="confirm">
          {{ deleting ? t('reports.delete.deleting') : t('reports.delete.confirm') }}
        </Button>
      </DialogFooter>
    </DialogContent>
  </Dialog>
</template>
