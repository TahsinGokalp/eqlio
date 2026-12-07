import { ref, toValue, type MaybeRefOrGetter } from 'vue'
import { api, type IssueUser } from '@/api'

/**
 * The people issues can be assigned to, read when a page asks for them: with a project, only those who may work on
 * its issues (in a team's project, the team's members and managers). A failure leaves the list empty and is reported
 * through `failed`, so the page can say so.
 */
export function useAssignees(projectId?: MaybeRefOrGetter<string | null | undefined>) {
  const assignees = ref<IssueUser[]>([])
  const failed = ref(false)

  async function load() {
    try {
      assignees.value = await api.listAssignees(toValue(projectId) ?? undefined)
      failed.value = false
    } catch {
      failed.value = true
    }
  }

  return { assignees, failed, load }
}
