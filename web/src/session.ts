import { reactive, readonly } from 'vue'
import { api, type AccountUser } from './api'
import { resetAiStatus } from './composables/useAiStatus'

interface State {
  loaded: boolean
  setupRequired: boolean
  user: AccountUser | null
}

const state = reactive<State>({ loaded: false, setupRequired: false, user: null })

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
    resetAiStatus()
  }
}

/** Forgets the user locally, for example after the API reported that the session has ended. */
export function clearSession() {
  state.user = null
  resetAiStatus()
}
