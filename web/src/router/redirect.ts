import type { RouteLocationRaw } from 'vue-router'

/** Only same-app paths are followed after sign-in, never another origin. */
export function safeRedirect(value: unknown): RouteLocationRaw {
  if (typeof value === 'string' && value.startsWith('/') && !value.startsWith('//') && !value.startsWith('/\\')) {
    return value
  }

  return { name: 'projects' }
}
