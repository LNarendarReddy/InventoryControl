import { useCallback, useSyncExternalStore } from 'react'

/** Room for the options of a report beside its result. */
export const wideScreen = '(width >= 80rem)'
/** Room for a list with its editor beside it. */
export const desktopScreen = '(width >= 64rem)'

export const matches = (query: string) => window.matchMedia(query).matches

export function useMedia(query: string) {
  const subscribe = useCallback((listener: () => void) => {
    const media = window.matchMedia(query)
    media.addEventListener('change', listener)
    return () => media.removeEventListener('change', listener)
  }, [query])
  return useSyncExternalStore(subscribe, () => matches(query))
}
