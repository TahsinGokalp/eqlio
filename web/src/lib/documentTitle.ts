import { onBeforeUnmount, ref, watchEffect } from 'vue'

/** The name of what the current page shows (a project, a scan, an issue), put before the page name in the document title. */
const content = ref<{ owner: symbol; name: string } | null>(null)

export const documentContent = () => content.value?.name || ''

/**
 * Puts the name of the shown content into the document title while the calling page is mounted.
 * The getter may return nothing until the content has loaded.
 */
export function useDocumentTitle(name: () => string | null | undefined) {
  const owner = Symbol('page')
  watchEffect(() => {
    content.value = { owner, name: name()?.trim() ?? '' }
  })
  onBeforeUnmount(() => {
    // The next page may already have set its own name.
    if (content.value?.owner === owner) content.value = null
  })
}
