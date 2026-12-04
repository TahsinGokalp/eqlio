import { ConflictError, ForbiddenError, RequestTokenError, TooManyRequestsError } from '@/api'

type Translate = (key: string) => string

/** A message for failures every form can run into; `fallback` covers the rest. */
export function commonErrorMessage(error: unknown, t: Translate, fallback = 'common.errors.generic'): string {
  if (error instanceof TooManyRequestsError) {
    return t('common.errors.tooManyAttempts')
  }

  if (error instanceof RequestTokenError) {
    return t('common.errors.requestToken')
  }

  if (error instanceof ForbiddenError) {
    return t('common.errors.forbidden')
  }

  if (error instanceof ConflictError) {
    return t('auth.setup.alreadyDone')
  }

  return t(fallback)
}

export const minimumPasswordLength = 12

export function isEmail(value: string): boolean {
  return /^[^\s@]+@[^\s@]+$/.test(value.trim())
}
