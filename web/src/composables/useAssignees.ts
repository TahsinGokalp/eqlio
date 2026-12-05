import { ref } from 'vue'
import { api, type IssueUser } from '@/api'

/**
 * The people issues can be assigned to, read when a page asks for them. A failure leaves the list empty and is
 * reported through `failed`, so the page can say so.
 */
export function useAssignees() {
  const assignees = ref<IssueUser[]>([])
  const failed = ref(false)

  async function load() {
    try {
      assignees.value = await api.listAssignees()
      failed.value = false
    } catch {
      failed.value = true
    }
  }

  return { assignees, failed, load }
}
