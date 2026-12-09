import { formatNumber, type Language } from './format'
import { ar } from './translations/ar'
import { en } from './translations/en'
import type { TranslationKey, Translations } from './translations/types'

export type TranslationParams = Record<string, string | number>

const dictionaries: Record<Language, Translations> = { ar, en }

export function translate(language: Language, key: TranslationKey, params?: TranslationParams): string {
  const value = key
    .split('.')
    .reduce<unknown>((node, part) => (node as Record<string, unknown> | undefined)?.[part], dictionaries[language])
  const text = typeof value === 'string' ? value : key

  if (!params) {
    return text
  }

  return text.replace(/\{(\w+)\}/g, (match, name: string) => {
    const param = params[name]
    if (param === undefined) {
      return match
    }
    return typeof param === 'number' ? formatNumber(param, language) : param
  })
}
