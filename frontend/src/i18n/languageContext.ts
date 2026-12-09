import { createContext, useContext } from 'react'
import type { Language } from './format'
import type { TranslationParams } from './translate'
import type { TranslationKey } from './translations/types'

export interface LanguageContextValue {
  language: Language
  direction: 'rtl' | 'ltr'
  setLanguage: (language: Language) => void
  toggleLanguage: () => void
  t: (key: TranslationKey, params?: TranslationParams) => string
  formatNumber: (value: number, options?: Intl.NumberFormatOptions) => string
  formatCurrency: (amount: number) => string
  formatDate: (value: string | number | Date, options?: Intl.DateTimeFormatOptions) => string
}

export const LanguageContext = createContext<LanguageContextValue | null>(null)

export function useTranslation(): LanguageContextValue {
  const value = useContext(LanguageContext)
  if (!value) {
    throw new Error('useTranslation must be used within a LanguageProvider')
  }
  return value
}
