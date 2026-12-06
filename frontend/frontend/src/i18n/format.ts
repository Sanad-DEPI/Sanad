export type Language = 'ar' | 'en'

const locales: Record<Language, string> = {
  ar: 'ar-EG-u-nu-arab',
  en: 'en-US-u-nu-latn',
}

const dateLocales: Record<Language, string> = {
  ar: 'ar-EG-u-ca-gregory-nu-arab',
  en: 'en-US-u-ca-gregory-nu-latn',
}

export function formatNumber(value: number, language: Language, options?: Intl.NumberFormatOptions): string {
  return new Intl.NumberFormat(locales[language], options).format(value)
}

export function formatDate(
  value: string | number | Date,
  language: Language,
  options: Intl.DateTimeFormatOptions = { dateStyle: 'medium', timeStyle: 'short' },
): string {
  return new Intl.DateTimeFormat(dateLocales[language], options).format(new Date(value))
}
