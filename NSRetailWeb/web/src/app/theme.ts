import { useSyncExternalStore } from 'react'

export type Theme = 'light' | 'dark'

const key = 'nsretail-theme'
const listeners = new Set<() => void>()
let theme: Theme = localStorage.getItem(key) === 'dark' ? 'dark' : 'light'

const apply = () => document.documentElement.classList.toggle('dark', theme === 'dark')
apply()

export function toggleTheme() {
  theme = theme === 'dark' ? 'light' : 'dark'
  localStorage.setItem(key, theme)
  apply()
  listeners.forEach((listener) => listener())
}

const subscribe = (listener: () => void) => {
  listeners.add(listener)
  return () => { listeners.delete(listener) }
}

export const useTheme = () => useSyncExternalStore(subscribe, () => theme)
