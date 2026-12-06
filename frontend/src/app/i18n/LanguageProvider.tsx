import { useEffect, useMemo, useState, type ReactNode } from 'react'
import { buildLanguageValue, LanguageContext, languageStorageKey, type Language } from './languageContext'

function readStoredLanguage(): Language {
  try {
    return window.localStorage.getItem(languageStorageKey) === 'en' ? 'en' : 'ar'
  } catch {
    return 'ar'
  }
}

export function LanguageProvider({ children }: { children: ReactNode }) {
  const [language, setLanguage] = useState<Language>(readStoredLanguage)

  const value = useMemo(() => buildLanguageValue(language, setLanguage), [language])

  useEffect(() => {
    document.documentElement.lang = value.language
    document.documentElement.dir = value.direction
    try {
      window.localStorage.setItem(languageStorageKey, value.language)
    } catch {
      return
    }
  }, [value])

  return <LanguageContext.Provider value={value}>{children}</LanguageContext.Provider>
}
