import { ref, watch } from 'vue'

export const themes = ['light', 'dark', 'system'] as const
export type ThemeChoice = (typeof themes)[number]

const storageKey = 'eqlio.theme'

function saved(): ThemeChoice {
  const value = localStorage.getItem(storageKey)
  return themes.find((theme) => theme === value) ?? 'system'
}

const media = typeof window.matchMedia === 'function' ? window.matchMedia('(prefers-color-scheme: dark)') : undefined

export const theme = ref<ThemeChoice>(saved())

export function applyTheme(choice: ThemeChoice = theme.value) {
  const dark = choice === 'dark' || (choice === 'system' && (media?.matches ?? false))
  document.documentElement.classList.toggle('dark', dark)
}

export function setTheme(choice: ThemeChoice) {
  theme.value = choice
}

watch(theme, (choice) => {
  localStorage.setItem(storageKey, choice)
  applyTheme(choice)
})

media?.addEventListener('change', () => applyTheme())

applyTheme()
