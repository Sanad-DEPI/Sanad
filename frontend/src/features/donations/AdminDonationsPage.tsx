import { useMemo, useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { DataState } from '../../components/DataState'
import { FormField } from '../../components/FormField'
import { Money } from '../../components/Money'
import { PageHeader } from '../../components/PageHeader'
import { SelectField } from '../../components/SelectField'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { categoryLabel } from '../../lib/categoryLabel'
import { canStartRefund, distinct, filterDonations, hasPendingRefund, noDonationFilters, type DonationFilters } from '../../lib/donationAdmin'
import { shortId } from '../../lib/shortId'
import { useAsync } from '../../lib/useAsync'
import { listAllDonations, resolveRefund, startRefund } from '../../services/donationService'
import { toApiError } from '../../services/errors'
import { staffPageSize } from '../../services/staffService'
import type { Donation } from '../../types/donations'
import { AppRoles } from '../../types/roles'
import { useAuth } from '../auth/authContext'
import { Pager } from '../staff/Pager'

type Acting = { donation: Donation; kind: 'start' | 'refunded' | 'notRefunded' } | null

const statusOptions = [
  { value: 'Pending', key: 'donationStatus.pending' },
  { value: 'Succeeded', key: 'donationStatus.succeeded' },
  { value: 'Failed', key: 'donationStatus.failed' },
  { value: 'Refunded', key: 'donationStatus.refunded' },
  { value: 'RefundRequested', key: 'donationStatus.refundRequested' },
  { value: 'Expired', key: 'donationStatus.expired' },
] as const

/**
 * Donations for the Manager and the Treasurer. Only the Manager can start a refund; both can resolve
 * one. Both actions ask for confirmation, and resolving needs a reason. Filters apply to the loaded page.
 */
export function AdminDonationsPage() {
  const { t, language, formatDate } = useTranslation()
  const { hasRole } = useAuth()
  const isManager = hasRole(AppRoles.Manager)
  const [page, setPage] = useState(1)
  const [filters, setFilters] = useState<DonationFilters>(noDonationFilters)
  const state = useAsync(() => listAllDonations(page, staffPageSize), [page])

  const [acting, setActing] = useState<Acting>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  const categories = useMemo(() => distinct((state.data ?? []).map((row) => row.categoryName)), [state.data])
  const setFilter = (key: keyof DonationFilters) => (value: string) => setFilters((current) => ({ ...current, [key]: value }))

  async function run(action: () => Promise<unknown>, done: string) {
    if (busy) return
    setBusy(true)
    setError(null)
    setNotice(null)
    try {
      await action()
      setActing(null)
      setNotice(done)
      state.reload()
    } catch (reason) {
      setError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setBusy(false)
    }
  }

  const label = (donation: Donation) => donation.receiptNumber ?? shortId(donation.id)

  return (
    <div className="page">
      <PageHeader title={t('adminDonations.title')} intro={isManager ? t('adminDonations.intro.manager') : t('adminDonations.intro.treasurer')} />

      {notice && <Alert variant="success">{notice}</Alert>}
      {error && <Alert variant="error">{error}</Alert>}

      {acting?.kind === 'start' && (
        <ConfirmPanel
          title={t('adminDonations.start.title')}
          message={t('adminDonations.start.message', { donation: label(acting.donation) })}
          confirmLabel={t('adminDonations.start.confirm')}
          busy={busy}
          onConfirm={() => void run(() => startRefund(acting.donation.id), t('adminDonations.start.done'))}
          onCancel={() => setActing(null)}
        />
      )}
      {acting && acting.kind !== 'start' && (
        <ConfirmPanel
          title={acting.kind === 'refunded' ? t('adminDonations.resolve.refundedTitle') : t('adminDonations.resolve.notRefundedTitle')}
          message={acting.kind === 'refunded' ? t('adminDonations.resolve.refundedMessage', { donation: label(acting.donation) }) : t('adminDonations.resolve.notRefundedMessage', { donation: label(acting.donation) })}
          confirmLabel={acting.kind === 'refunded' ? t('adminDonations.resolve.refundedConfirm') : t('adminDonations.resolve.notRefundedConfirm')}
          commentLabel={t('adminDonations.resolve.reason')}
          busy={busy}
          onConfirm={(reason) => void run(() => resolveRefund(acting.donation.id, acting.kind === 'refunded', reason), t('adminDonations.resolve.done'))}
          onCancel={() => setActing(null)}
        />
      )}

      <section className="card card--stack" aria-labelledby="donation-filters">
        <h2 id="donation-filters" className="card__title">{t('adminDonations.filters.title')}</h2>
        <p className="muted">{t('adminDonations.filters.scope')}</p>
        <div className="filter-row">
          <SelectField id="donation-status" label={t('donation.status')} value={filters.status} onChange={setFilter('status')} options={statusOptions.map((option) => ({ value: option.value, label: t(option.key) }))} placeholder={t('common.all')} />
          <SelectField id="donation-category" label={t('donation.category')} value={filters.category} onChange={setFilter('category')} options={categories.map((value) => ({ value, label: categoryLabel(t, value, language) }))} placeholder={t('common.all')} />
          <FormField id="donation-from" type="date" label={t('adminDonations.filters.from')} value={filters.from} onChange={setFilter('from')} />
          <FormField id="donation-to" type="date" label={t('adminDonations.filters.to')} value={filters.to} onChange={setFilter('to')} />
          <Button variant="secondary" onClick={() => setFilters(noDonationFilters)}>{t('adminDonations.filters.clear')}</Button>
        </div>
      </section>

      <DataState state={state} isEmpty={(rows) => rows.length === 0} emptyText={t('adminDonations.empty')}>
        {(rows) => {
          const shown = filterDonations(rows, filters)
          return (
            <>
              {shown.length === 0 ? (
                <p className="muted state-block">{t('adminDonations.noMatch')}</p>
              ) : (
                <div className="table-wrap">
                  <table className="table">
                    <thead>
                      <tr>
                        <th scope="col">{t('donation.date')}</th>
                        <th scope="col">{t('adminDonations.reference')}</th>
                        <th scope="col">{t('donation.category')}</th>
                        <th scope="col">{t('donation.amount')}</th>
                        <th scope="col">{t('donation.status')}</th>
                        <th scope="col"><span className="sr-only">{t('adminDonations.actions')}</span></th>
                      </tr>
                    </thead>
                    <tbody>
                      {shown.map((row) => (
                        <tr key={row.id}>
                          <td>{row.createdAtUtc ? formatDate(row.createdAtUtc, { dateStyle: 'medium' }) : '—'}</td>
                          <td title={row.id}>{label(row)}</td>
                          <td>{row.categoryName ? categoryLabel(t, row.categoryName, language) : t('donation.generalFund')}</td>
                          <td><Money value={row.amount} currency={row.currency} /></td>
                          <td><StatusBadge status={row.status} /></td>
                          <td>
                            <div className="filter-row">
                              {isManager && canStartRefund(row) && (
                                <Button size="sm" variant="secondary" disabled={busy || acting !== null} onClick={() => { setNotice(null); setActing({ donation: row, kind: 'start' }) }}>{t('adminDonations.start.action')}</Button>
                              )}
                              {hasPendingRefund(row) && (
                                <>
                                  <Button size="sm" disabled={busy || acting !== null} onClick={() => { setNotice(null); setActing({ donation: row, kind: 'refunded' }) }}>{t('adminDonations.resolve.refundedAction')}</Button>
                                  <Button size="sm" variant="secondary" disabled={busy || acting !== null} onClick={() => { setNotice(null); setActing({ donation: row, kind: 'notRefunded' }) }}>{t('adminDonations.resolve.notRefundedAction')}</Button>
                                </>
                              )}
                            </div>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
              <Pager page={page} hasMore={rows.length >= staffPageSize} onPage={setPage} />
            </>
          )
        }}
      </DataState>
    </div>
  )
}
