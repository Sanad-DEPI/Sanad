import { useMemo, useSyncExternalStore } from 'react'
import { buildLanguageValue } from './languageContext'
import { getLanguage, setLanguage, subscribeToLanguage } from './languageStore'

export function useLanguage() {
  const language = useSyncExternalStore(subscribeToLanguage, getLanguage)
  return useMemo(() => buildLanguageValue(language, setLanguage), [language])
}
