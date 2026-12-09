import { useCallback, useEffect, useMemo, useSyncExternalStore, type ReactNode } from 'react'
import { getLanguage, setLanguage as setStoredLanguage, subscribeToLanguage } from '../app/i18n/languageStore'
import { formatDate, formatNumber, type Language } from './format'
import { LanguageContext, type LanguageContextValue } from './languageContext'
import { translate, type TranslationParams } from './translate'
import type { TranslationKey } from './translations/types'

// One language source for the whole app: the homepage's store (key "sanad-language").
// The store applies lang/dir to <html> and persists the choice; this provider adds
// translations and formatting on top of it so every page follows the same switch.
export function LanguageProvider({ children }: { children: ReactNode }) {
  const language: Language = useSyncExternalStore(subscribeToLanguage, getLanguage)
  const direction = language === 'ar' ? 'rtl' : 'ltr'

  const setLanguage = useCallback((next: Language) => setStoredLanguage(next), [])
  const toggleLanguage = useCallback(() => setStoredLanguage(language === 'ar' ? 'en' : 'ar'), [language])

  useEffect(() => {
    document.title = translate(language, 'meta.title')
    document
      .querySelector('meta[name="description"]')
      ?.setAttribute('content', translate(language, 'meta.description'))
  }, [language])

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
