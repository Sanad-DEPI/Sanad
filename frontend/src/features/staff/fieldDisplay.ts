import { useTranslation } from '../../i18n/languageContext'
import type { TranslationKey } from '../../i18n/translations/types'
import { humanizeKey, looksLikeDate, type Primitive } from '../../lib/genericFields'

const governorateKeyByName: Record<string, string> = {
  cairo: 'cairo',
  giza: 'giza',
  alexandria: 'alexandria',
  qalyubia: 'qalyubia',
  alqalyubia: 'qalyubia',
  qalyubeya: 'qalyubia',
  portsaid: 'portSaid',
  suez: 'suez',
  damietta: 'damietta',
  dakahlia: 'dakahlia',
  sharqia: 'sharqia',
  sharkia: 'sharqia',
  alsharqia: 'sharqia',
  kafrelsheikh: 'kafrElSheikh',
  gharbia: 'gharbia',
  menoufia: 'menoufia',
  monufia: 'menoufia',
  beheira: 'beheira',
  elbeheira: 'beheira',
  ismailia: 'ismailia',
  benisuef: 'beniSuef',
  fayoum: 'fayoum',
  faiyum: 'fayoum',
  minya: 'minya',
  assiut: 'assiut',
  sohag: 'sohag',
  qena: 'qena',
  luxor: 'luxor',
  aswan: 'aswan',
  redsea: 'redSea',
  newvalley: 'newValley',
  matrouh: 'matrouh',
  northsinai: 'northSinai',
  southsinai: 'southSinai',
}

/** Label and value formatting for fields whose names come from the API. Unknown names are shown humanized, never dropped. */
export function useFieldDisplay() {
  const { t, formatDate, formatNumber } = useTranslation()

  function label(key: string): string {
    const k = `staff.fields.${key}` as TranslationKey
    const text = t(k)
    return text === k ? humanizeKey(key) : text
  }

  function value(raw: Primitive, key?: string): string {
    if (typeof raw === 'boolean') return raw ? t('staff.fields.yes') : t('staff.fields.no')
    if (typeof raw === 'number') return formatNumber(raw)
    if (looksLikeDate(raw)) return formatDate(raw, { dateStyle: 'medium' })
    if (key === 'governorate' && typeof raw === 'string') {
      const normalized = raw.trim().toLowerCase().replace(/[\s_-]+/g, '')
      const governorateKey = governorateKeyByName[normalized]
      if (governorateKey) return t(`staff.governorates.${governorateKey}` as TranslationKey)
    }
    return raw
  }

  return { label, value }
}
