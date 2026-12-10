import { Link } from 'react-router-dom'
import { DataState } from '../../components/DataState'
import { Money } from '../../components/Money'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { useAsync } from '../../lib/useAsync'
import { listMyDonations } from '../../services/donationService'
import { listNotifications } from '../../services/notificationService'
import { summarize } from './donationStats'

export function DashboardPage() {
  const { t, formatNumber, formatDate } = useTranslation()
  const donations = useAsync(listMyDonations, [])
  const notifications = useAsync(() => listNotifications({ take: 5 }), [])

  return (
    <div className="page">
      <PageHeader
        title={t('donation.dashboard.title')}
        intro={t('donation.dashboard.intro')}
        actions={<Link className="button button--accent" to="/donate">{t('donation.donateNow')}</Link>}
      />

      <DataState state={donations} isEmpty={(list) => list.length === 0} emptyText={t('donation.dashboard.noDonations')}>
        {(list) => {
          const stats = summarize(list)
          return (
            <section className="summary-grid" aria-label={t('donation.dashboard.title')}>
              <div className="card">
                <p className="muted">{t('donation.dashboard.totalGiven')}</p>
                <p className="summary-grid__value"><Money value={stats.total} currency={stats.currency} /></p>
              </div>
              <div className="card">
                <p className="muted">{t('donation.dashboard.count')}</p>
                <p className="summary-grid__value">{formatNumber(stats.count)}</p>
              </div>
              <div className="card">
                <p className="muted">{t('donation.dashboard.latest')}</p>
                {stats.latest ? (
                  <>
                    <p className="summary-grid__value"><Money value={stats.latest.amount} currency={stats.latest.currency} /></p>
                    {stats.latest.createdAtUtc && <p className="muted">{formatDate(stats.latest.createdAtUtc, { dateStyle: 'medium' })}</p>}
                  </>
                ) : (
                  <p className="summary-grid__value">—</p>
                )}
              </div>
            </section>
          )
        }}
      </DataState>
      <p className="donor-dashboard__actions">
        <Link className="button button--secondary" to="/donor/donations">{t('donation.dashboard.allDonations')}</Link>
      </p>

      <section className="card card--stack">
        <h2 className="card__title">{t('donation.dashboard.recentImpact')}</h2>
        <DataState state={notifications} isEmpty={(list) => list.length === 0} emptyText={t('donation.dashboard.noNotifications')}>
          {(list) => (
            <ul className="plain-list">
              {list.map((item) => (
                <li key={item.id}>
                  <strong>{item.title ?? item.body}</strong>
                  {item.title && item.body && <p className="muted">{item.body}</p>}
                  {item.createdAtUtc && <small className="muted">{formatDate(item.createdAtUtc, { dateStyle: 'medium', timeStyle: 'short' })}</small>}
                </li>
              ))}
            </ul>
          )}
        </DataState>
        <Link to="/notifications">{t('donation.dashboard.allNotifications')}</Link>
      </section>
    </div>
  )
}
