import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { formatDate, formatNumber, type Language } from './format'
import { LanguageContext, type LanguageContextValue } from './languageContext'
import { translate, type TranslationParams } from './translate'
import type { TranslationKey } from './translations/types'

const storageKey = 'sanad.language'
const defaultLanguage: Language = 'ar'

function readStoredLanguage(): Language {
  try {
    const stored = window.localStorage.getItem(storageKey)
    return stored === 'ar' || stored === 'en' ? stored : defaultLanguage
  } catch {
    return defaultLanguage
  }
}

export function LanguageProvider({ children }: { children: ReactNode }) {
  const [language, setLanguageState] = useState<Language>(readStoredLanguage)
  const direction = language === 'ar' ? 'rtl' : 'ltr'

  const setLanguage = useCallback((next: Language) => {
    setLanguageState(next)
    try {
      window.localStorage.setItem(storageKey, next)
    } catch {
      return
    }
  }, [])

  const toggleLanguage = useCallback(() => {
    setLanguage(language === 'ar' ? 'en' : 'ar')
  }, [language, setLanguage])

  useEffect(() => {
    const root = document.documentElement
    root.lang = language
    root.dir = direction
    document.title = translate(language, 'meta.title')
    document
      .querySelector('meta[name="description"]')
      ?.setAttribute('content', translate(language, 'meta.description'))
  }, [language, direction])

  const value = useMemo<LanguageContextValue>(() => {
    const t = (key: TranslationKey, params?: TranslationParams) => translate(language, key, params)
    return {
      language,
      direction,
      setLanguage,
      toggleLanguage,
      t,
      formatNumber: (amount, options) => formatNumber(amount, language, options),
      formatCurrency: (amount) =>
        `${formatNumber(amount, language, { minimumFractionDigits: 0, maximumFractionDigits: 2 })} ${t('currency.egp')}`,
      formatDate: (date, options) => formatDate(date, language, options),
    }
  }, [language, direction, setLanguage, toggleLanguage])

  return <LanguageContext.Provider value={value}>{children}</LanguageContext.Provider>
}
