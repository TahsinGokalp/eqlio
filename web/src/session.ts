import { reactive, readonly } from 'vue'
import { api, type AccountUser, type SignInMethods, type UserRole } from './api'
import { resetAiStatus } from './composables/useAiStatus'

interface State {
  loaded: boolean
  setupRequired: boolean
  user: AccountUser | null
  signIn: SignInMethods
  /** The user's role in the project the current page is about, when it differs by team; null elsewhere. */
  projectRole: UserRole | null
}

const state = reactive<State>({
  loaded: false,
  setupRequired: false,
  user: null,
  signIn: { local: true, singleSignOn: false, saml: false, ldap: false },
  projectRole: null,
})

let loading: Promise<void> | undefined

/** The signed-in user and whether first-run setup is still open, as last reported by the API. */
export const session = readonly(state)

/** Loads the session once; later calls reuse it unless `force` is set. Also refreshes the request token. */
export function loadSession(force = false): Promise<void> {
  if (state.loaded && !force) {
    return Promise.resolve()
  }

  loading ??= api
    .session()
    .then((result) => {
      state.setupRequired = result.setupRequired
      state.user = result.user
      state.signIn = result.signIn ?? { local: true, singleSignOn: false, saml: false, ldap: false }
      state.loaded = true
    })
    .finally(() => {
      loading = undefined
    })

  return loading
}

export async function signIn(email: string, password: string) {
  state.user = await api.login(email, password)
  state.setupRequired = false
  state.loaded = true
}

export async function signInWithDirectory(userName: string, password: string) {
  state.user = await api.loginWithDirectory(userName, password)
  state.setupRequired = false
  state.loaded = true
}

export async function acceptInvitation(token: string, password: string) {
  state.user = await api.acceptInvitation(token, password)
  state.setupRequired = false
  state.loaded = true
}

const rank: Record<UserRole, number> = { viewer: 1, member: 2, admin: 3, owner: 4 }

/**
 * Whether the signed-in user's role is `minimum` or above: on a page about a project, their role in that project
 * (in a team's project, what their team role stands for). This only decides what the interface shows; the server
 * checks every request itself.
 */
export function hasRole(minimum: UserRole): boolean {
  const role = state.projectRole ?? state.user?.role
  return role !== undefined && role !== null && rank[role] >= rank[minimum]
}

/** Whether the signed-in user's role in the installation is `minimum` or above, whatever page is shown. */
export function hasInstallationRole(minimum: UserRole): boolean {
  const role = state.user?.role
  return role !== undefined && rank[role] >= rank[minimum]
}

/** Sets the user's role in the project the page is about, or clears it with null. */
export function setProjectRole(role: UserRole | null) {
  state.projectRole = role
}

export async function completeSetup(email: string, password: string) {
  state.user = await api.setup(email, password)
  state.setupRequired = false
  state.loaded = true
}

export async function signOut() {
  try {
    await api.logout()
  } finally {
    state.user = null
    state.projectRole = null
    resetAiStatus()
  }
}

/** Forgets the user locally, for example after the API reported that the session has ended. */
export function clearSession() {
  state.user = null
  resetAiStatus()
}
