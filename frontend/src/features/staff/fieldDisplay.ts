import { useTranslation } from '../../i18n/languageContext'
import type { TranslationKey } from '../../i18n/translations/types'
import { humanizeKey, looksLikeDate, type Primitive } from '../../lib/genericFields'

/** Label and value formatting for fields whose names come from the API. Unknown names are shown humanized, never dropped. */
export function useFieldDisplay() {
  const { t, formatDate, formatNumber } = useTranslation()

  function label(key: string): string {
    const k = `staff.fields.${key}` as TranslationKey
    const text = t(k)
    return text === k ? humanizeKey(key) : text
  }

  function value(raw: Primitive): string {
    if (typeof raw === 'boolean') return raw ? t('staff.fields.yes') : t('staff.fields.no')
    if (typeof raw === 'number') return formatNumber(raw)
    if (looksLikeDate(raw)) return formatDate(raw, { dateStyle: 'medium' })
    return raw
  }

  return { label, value }
}
