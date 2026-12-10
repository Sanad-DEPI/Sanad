import type { Language } from '../i18n/format'
import type { TranslationKey } from '../i18n/translations/types'

type Translate = (key: TranslationKey) => string

type CategoryNameSource =
  | string
  | null
  | undefined
  | { ar?: string | null; en?: string | null; plain?: string | null }

const knownKeys = new Set([
  'General',
  'Food',
  'Health',
  'Education',
  'Clothing',
  'Housing',
  'EmergencyRelief',
  'OrphanSupport',
])

/**
 * Category names come from the API in English (for example "Food").
 * This returns the translated label for the current language.
 * Unknown names are shown as they are, so no new category is hidden.
 */
export function categoryLabel(
  t: Translate,
  name: CategoryNameSource,
  language: Language,
  fallback?: string,
): string {
  const raw =
    typeof name === 'string'
      ? name
      : language === 'ar'
        ? (name?.ar ?? name?.plain ?? name?.en ?? null)
        : (name?.en ?? name?.plain ?? name?.ar ?? null)
  const value = raw?.trim()
  if (!value) return fallback ?? ''
  if (!knownKeys.has(value)) return value
  return t(`donation.categories.${value}` as TranslationKey)
}
