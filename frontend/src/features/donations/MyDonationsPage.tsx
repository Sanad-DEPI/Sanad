import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { Button } from '../../components/Button'
import { DataState } from '../../components/DataState'
import { Money } from '../../components/Money'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { categoryLabel } from '../../lib/categoryLabel'
import { useAsync } from '../../lib/useAsync'
import { listMyDonations } from '../../services/donationService'
import type { Donation } from '../../types/donations'
import { isSucceeded } from './donationStats'

const isExpiredPending = (donation: Donation) =>
  donation.status?.toLowerCase() === 'pending' && donation.expiresAtUtc !== null && Date.parse(donation.expiresAtUtc) < Date.now()

export function MyDonationsPage() {
  const { t, language, formatDate } = useTranslation()
  const state = useAsync(listMyDonations, [])
  const [filter, setFilter] = useState<string | null>(null)

  // Filter options come from the statuses actually present in the donor's data.
  const statuses = useMemo(() => [...new Set((state.data ?? []).map((d) => d.status).filter((s): s is string => Boolean(s)))], [state.data])

  return (
    <div className="page">
      <PageHeader
        title={t('donation.history.title')}
        intro={t('donation.history.intro')}
        actions={<Link className="button button--accent" to="/donate">{t('donation.donateNow')}</Link>}
      />
      {statuses.length > 1 && (
        <div className="filter-row donation-status-filter" role="group" aria-label={t('donation.status')}>
          <Button size="sm" variant={filter === null ? 'primary' : 'ghost'} aria-pressed={filter === null} onClick={() => setFilter(null)}>{t('common.all')}</Button>
          {statuses.map((status) => (
            <Button key={status} size="sm" variant={filter === status ? 'primary' : 'ghost'} aria-pressed={filter === status} onClick={() => setFilter(status)}>
              <StatusBadge status={status} />
            </Button>
          ))}
        </div>
      )}
      <DataState state={state} isEmpty={(list) => list.length === 0} emptyText={t('donation.dashboard.noDonations')}>
        {(list) => {
          const rows = filter ? list.filter((d) => d.status === filter) : list
          if (rows.length === 0) return <p className="muted">{t('donation.history.empty')}</p>
          return (
            <div className="table-wrap">
              <table className="table">
                <thead>
                  <tr>
                    <th scope="col">{t('donation.date')}</th>
                    <th scope="col">{t('donation.category')}</th>
                    <th scope="col">{t('donation.amount')}</th>
                    <th scope="col">{t('donation.fee')}</th>
                    <th scope="col">{t('donation.status')}</th>
                    <th scope="col">{t('donation.history.receipt')}</th>
                  </tr>
                </thead>
                <tbody>
                  {rows.map((donation) => (
                    <tr key={donation.id}>
                      <td>{donation.createdAtUtc ? formatDate(donation.createdAtUtc, { dateStyle: 'medium', timeStyle: 'short' }) : '—'}</td>
                      <td>{donation.categoryName ? categoryLabel(t, donation.categoryName, language) : t('donation.generalFund')}</td>
                      <td><Money value={donation.amount} currency={donation.currency} /></td>
                      <td><Money value={donation.fee} currency={donation.currency} /></td>
                      <td><StatusBadge status={donation.status} /></td>
                      <td>
                        {isSucceeded(donation) ? (
                          <Link to={`/donor/donations/${donation.id}/receipt`}>{t('donation.viewReceipt')}</Link>
                        ) : isExpiredPending(donation) ? (
                          <span className="muted">{t('donation.history.expiredNote')}</span>
                        ) : donation.status?.toLowerCase() === 'pending' ? (
                          <span className="muted">{t('donation.history.pendingNote')}</span>
                        ) : (
                          '—'
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )
        }}
      </DataState>
    </div>
  )
}
