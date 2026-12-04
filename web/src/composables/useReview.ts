import { computed, ref, watch, type Ref } from 'vue'
import { api, NotFoundError, UnauthorizedError, type TurkeyReview } from '@/api'

/** Loads the review of an audit against the Turkish checklist, again whenever the audit changes. */
export function useReview(projectId: Ref<string>, auditId: Ref<string>) {
  const review = ref<TurkeyReview | null>(null)
  const error = ref<'notFound' | 'loadFailed' | null>(null)
  let request = 0

  async function load() {
    const current = ++request
    try {
      const loaded = await api.getReview(projectId.value, auditId.value)
      if (current === request) {
        review.value = loaded
        error.value = null
      }
    } catch (failure) {
      if (current !== request) {
        return
      }
      if (failure instanceof NotFoundError) {
        error.value = 'notFound'
        review.value = null
      } else if (!(failure instanceof UnauthorizedError)) {
        error.value = 'loadFailed'
      }
    }
  }

  watch([projectId, auditId], load, { immediate: true })

  const locked = computed(() => !!review.value?.lockedAt)
  return { review, error, locked, load }
}
