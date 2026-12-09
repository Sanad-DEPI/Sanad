import { useTranslation } from '../i18n/languageContext'

/** Amount with the backend currency; EGP uses the localized currency word. */
export function Money({ value, currency }: { value: number | null; currency?: string | null }) {
  const { formatNumber, t } = useTranslation()
  if (value === null) return <>—</>
  const unit = !currency || currency.toUpperCase() === 'EGP' ? t('currency.egp') : currency
  return <>{`${formatNumber(value, { minimumFractionDigits: 0, maximumFractionDigits: 2 })} ${unit}`}</>
}
