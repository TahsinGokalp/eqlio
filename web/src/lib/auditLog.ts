import type { AuditLogEntry, SecurityEvent } from '@/api'
import { userRoles } from '@/api'

type Translate = (key: string, values?: Record<string, unknown>) => string

/** The English reasons and ways of signing in the server writes, with their message keys. */
const signInDetails: Record<string, string> = {
  'wrong password': 'wrongPassword',
  'unknown account': 'unknownAccount',
  'account disabled': 'accountDisabled',
  'invitation not accepted': 'invitationNotAccepted',
  'account locked': 'accountLocked',
  'too many attempts': 'tooManyAttempts',
  password: 'password',
  'single sign-on': 'singleSignOn',
  'first-run setup': 'setup',
}

/** The parts of a project a change names after its name (`Shop: schedule`). */
const projectParts = ['settings', 'toolbar', 'schedule', 'retention']

function role(value: string, t: Translate): string {
  return (userRoles as readonly string[]).includes(value) ? t(`users.roles.${value}`) : value
}

function signInDetail(detail: string, t: Translate): string {
  if (signInDetails[detail]) {
    return t(`auditLog.signIn.${signInDetails[detail]}`)
  }
  const refused = /^single sign-on: (.+)$/.exec(detail)
  return refused ? t('auditLog.signIn.singleSignOnRefused', { code: refused[1] }) : detail
}

/** What an entry says happened, in the interface language. */
export function auditLogText(event: SecurityEvent, t: Translate): string {
  let detail = event.detail ?? ''
  const target = event.targetEmail ?? t('users.events.unknown')
  switch (event.kind) {
    case 'userInvited':
      detail = role(detail, t)
      break
    case 'roleChanged':
    case 'singleSignOnRoleChanged':
      detail = detail
        .split(' → ')
        .map((part) => role(part, t))
        .join(' → ')
      break
    case 'signedIn':
      detail = signInDetail(detail, t)
      break
    case 'signInFailed':
      detail = signInDetail(detail, t)
      if (!event.targetEmail) {
        return t('auditLog.signInFailedNoAddress', { detail })
      }
      break
    case 'projectChanged': {
      const at = detail.lastIndexOf(': ')
      const part = at >= 0 ? detail.slice(at + 2) : ''
      if (projectParts.includes(part)) {
        return t(`auditLog.projectChanged.${part}`, { project: detail.slice(0, at) })
      }
      break
    }
  }
  return t(`users.events.kinds.${event.kind}`, { target, detail })
}

export interface ChangedField {
  field: string
  before: string | null
  after: string | null
}

function parse(text: string | null): Record<string, unknown> {
  if (!text) return {}
  try {
    const value: unknown = JSON.parse(text)
    return value && typeof value === 'object' && !Array.isArray(value) ? (value as Record<string, unknown>) : {}
  } catch {
    return {}
  }
}

function show(value: unknown): string | null {
  if (value === undefined || value === null) return null
  return typeof value === 'string' ? value : JSON.stringify(value)
}

/** The fields an entry's before and after summaries name, each with its two values as text. */
export function changedFields(entry: Pick<AuditLogEntry, 'before' | 'after'>): ChangedField[] {
  const before = parse(entry.before)
  const after = parse(entry.after)
  const fields = [...new Set([...Object.keys(before), ...Object.keys(after)])]
  return fields.map((field) => ({ field, before: show(before[field]), after: show(after[field]) }))
}
