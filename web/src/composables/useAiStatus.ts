import { readonly, ref } from 'vue'
import { api, type AiStatus, type AiTaskName } from '@/api'

const status = ref<AiStatus | null>(null)
let loading: Promise<void> | null = null

/** Loads which AI tasks have a model; failures count as switched off. */
export function refreshAiStatus(): Promise<void> {
  loading = api
    .getAiStatus()
    .then((value) => {
      status.value = value
    })
    .catch(() => {
      status.value = null
    })
  return loading
}

/**
 * Whether an AI task is switched on. Features built on a task show only when this is true, so without a provider
 * nothing of them appears in the interface.
 */
export function useAiStatus() {
  if (!loading) {
    void refreshAiStatus()
  }

  return {
    status: readonly(status),
    enabled: (task: AiTaskName) => status.value?.tasks[task] === true,
  }
}

/** Forgets the loaded status, for example after signing out. */
export function resetAiStatus() {
  status.value = null
  loading = null
}
