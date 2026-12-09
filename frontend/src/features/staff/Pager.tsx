import { Button } from '../../components/Button'
import { useTranslation } from '../../i18n/languageContext'

interface Props {
  page: number
  /** The list endpoints return a plain array without a total, so "full page" means there may be more. */
  hasMore: boolean
  onPage: (page: number) => void
}

export function Pager({ page, hasMore, onPage }: Props) {
  const { t, formatNumber } = useTranslation()
  if (page === 1 && !hasMore) return null
  return (
    <nav className="filter-row" aria-label={t('staff.pager.label')}>
      <Button size="sm" variant="secondary" disabled={page <= 1} onClick={() => onPage(page - 1)}>{t('staff.pager.previous')}</Button>
      <span className="muted">{t('staff.pager.page', { page: formatNumber(page) })}</span>
      <Button size="sm" variant="secondary" disabled={!hasMore} onClick={() => onPage(page + 1)}>{t('staff.pager.next')}</Button>
    </nav>
  )
}
