import type { TranslationKey } from '../i18n/translations/types'

type Translate = (key: TranslationKey) => string

/** Translates a backend value through a key; unknown values are shown exactly as returned. */
export function labelOr(t: Translate, key: string, raw: string | null): string {
  if (!raw) return '—'
  const text = t(key as TranslationKey)
  return text === key ? raw : text
}
