import { createContext } from 'react'

export type Language = 'ar' | 'en'

export interface LanguageContextValue {
  language: Language
  direction: 'rtl' | 'ltr'
  locale: string
  setLanguage: (language: Language) => void
  toggleLanguage: () => void
  formatNumber: (value: number) => string
  formatPercent: (value: number) => string
  formatMoney: (value: number) => string
  formatDate: (isoDate: string) => string
}

export const languageStorageKey = 'sanad-language'

export function buildLanguageValue(
  language: Language,
  setLanguage: (language: Language) => void,
): LanguageContextValue {
  const locale = language === 'ar' ? 'ar-EG' : 'en-US'
  const number = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 })
  const date = new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'long', year: 'numeric' })
  const percentSign = language === 'ar' ? '٪' : '%'
  const currency = language === 'ar' ? 'ج.م' : 'EGP'

  return {
    language,
    direction: language === 'ar' ? 'rtl' : 'ltr',
    locale,
    setLanguage,
    toggleLanguage: () => setLanguage(language === 'ar' ? 'en' : 'ar'),
    formatNumber: (value) => number.format(value),
    formatPercent: (value) => `${number.format(value)}${percentSign}`,
    formatMoney: (value) =>
      language === 'ar' ? `${number.format(value)} ${currency}` : `${currency} ${number.format(value)}`,
    formatDate: (isoDate) => date.format(new Date(`${isoDate}T12:00:00Z`)),
  }
}

export const LanguageContext = createContext<LanguageContextValue>(buildLanguageValue('ar', () => {}))
