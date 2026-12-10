import { useState } from 'react'
import { Link } from 'react-router-dom'
import { DataState } from '../../components/DataState'
import { Money } from '../../components/Money'
import { PageHeader } from '../../components/PageHeader'
import { SelectField } from '../../components/SelectField'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { defaultPayoutFilter, payoutStatusFilters } from '../../lib/payout'
import { shortId } from '../../lib/shortId'
import { useAsync } from '../../lib/useAsync'
import { listPayouts } from '../../services/payoutService'
import { staffPageSize } from '../../services/staffService'
import { Pager } from '../staff/Pager'
import { usePayoutRoles } from './usePayoutRoles'

/**
 * Payout queue for the Manager, the Payout Auditor and the Treasurer. Each role starts on its own
 * work queue; rows show only the anonymous case ID, amount, method and state.
 */
export function PayoutsPage() {
  const { t, formatDate } = useTranslation()
  const roles = usePayoutRoles()
  const [status, setStatus] = useState(() => defaultPayoutFilter(roles))
  const [page, setPage] = useState(1)
  const state = useAsync(() => listPayouts(status, page), [status, page])

  const intro = roles.auditor ? t('payouts.intro.auditor') : roles.treasurer ? t('payouts.intro.treasurer') : t('payouts.intro.manager')

  return (
    <div className="page">
      <PageHeader
        title={t('payouts.title')}
        intro={intro}
        actions={roles.manager ? <Link className="button button--primary" to="/payouts/new">{t('payouts.new')}</Link> : undefined}
      />

      <div className="card payouts-page__filters">
        <div className="filter-row">
          <SelectField
            id="payout-status"
            label={t('payouts.filter.status')}
            value={status}
            onChange={(value) => { setPage(1); setStatus(value) }}
            options={payoutStatusFilters.map((value) => ({ value, label: t(`payouts.filter.${value}`) }))}
            placeholder={t('common.all')}
          />
        </div>
      </div>

      <DataState state={state} isEmpty={(rows) => rows.length === 0} emptyText={t('payouts.empty')}>
        {(rows) => (
          <>
            <div className="table-wrap">
              <table className="table">
                <thead>
                  <tr>
                    <th scope="col">{t('payouts.caseId')}</th>
                    <th scope="col">{t('payouts.amount')}</th>
                    <th scope="col">{t('payouts.method')}</th>
                    <th scope="col">{t('payouts.state')}</th>
                    <th scope="col">{t('payouts.created')}</th>
                    <th scope="col"><span className="sr-only">{t('payouts.open')}</span></th>
                  </tr>
                </thead>
                <tbody>
                  {rows.map((row) => (
                    <tr key={row.id}>
                      <td title={row.caseId ?? undefined}>{row.caseId ? shortId(row.caseId) : '—'}</td>
                      <td><Money value={row.amount} currency={row.currency} /></td>
                      <td>{row.method ?? '—'}</td>
                      <td><StatusBadge status={row.status} /></td>
                      <td>{row.createdAtUtc ? formatDate(row.createdAtUtc, { dateStyle: 'medium' }) : '—'}</td>
                      <td><Link to={`/payouts/${row.id}`}>{t('payouts.open')}</Link></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} hasMore={rows.length >= staffPageSize} onPage={setPage} />
          </>
        )}
      </DataState>
    </div>
  )
}
