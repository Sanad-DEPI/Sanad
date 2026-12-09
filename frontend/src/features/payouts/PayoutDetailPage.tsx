import { Link, useParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { DataState } from '../../components/DataState'
import { Money } from '../../components/Money'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { useAsync } from '../../lib/useAsync'
import { getPayout } from '../../services/payoutService'
import { FieldList, RowsTable } from '../manager/ResultView'
import { PayoutActions } from './PayoutActions'
import { PayoutWorkflow } from './PayoutWorkflow'
import { usePayoutRoles } from './usePayoutRoles'

/**
 * One payout: state in the approval chain, the facts the role may see, approval history and the
 * actions the role may take. The Treasurer sees only the case ID, amount and what is needed to
 * execute (brief section 4.8), so extra fields and history are left out for that role.
 */
export function PayoutDetailPage() {
  const { payoutId = '' } = useParams()
  const { t, formatDate } = useTranslation()
  const roles = usePayoutRoles()
  const state = useAsync(async () => ({ payout: await getPayout(payoutId) }), [payoutId])
  const treasurerOnly = roles.treasurer && !roles.manager && !roles.auditor

  return (
    <div className="page">
      <PageHeader title={t('payouts.detail.title')} actions={<Link to="/payouts">{t('common.back')}</Link>} />
      <DataState state={state}>
        {({ payout }) => (
          <>
            <section className="card card--stack" aria-labelledby="payout-summary">
              <h2 id="payout-summary" className="card__title">{t('payouts.detail.summary')}</h2>
              <dl className="detail-list">
                <dt>{t('payouts.caseId')}</dt>
                <dd>{payout.caseId ?? '—'}</dd>
                <dt>{t('payouts.amount')}</dt>
                <dd><Money value={payout.amount} currency={payout.currency} /></dd>
                <dt>{t('payouts.method')}</dt>
                <dd>{payout.method ?? '—'}</dd>
                <dt>{t('payouts.state')}</dt>
                <dd><StatusBadge status={payout.status} /></dd>
                {payout.createdAtUtc && (
                  <>
                    <dt>{t('payouts.created')}</dt>
                    <dd>{formatDate(payout.createdAtUtc, { dateStyle: 'medium', timeStyle: 'short' })}</dd>
                  </>
                )}
                {payout.transferReference && (
                  <>
                    <dt>{t('payouts.transferReference')}</dt>
                    <dd>{payout.transferReference}</dd>
                  </>
                )}
                {payout.failureReason && (
                  <>
                    <dt>{t('payouts.failureReason')}</dt>
                    <dd>{payout.failureReason}</dd>
                  </>
                )}
              </dl>
              {payout.closureReconciliationRequired && <Alert variant="info">{t('payouts.detail.reconcileRequired')}</Alert>}
              <PayoutWorkflow status={payout.status} />
            </section>

            <PayoutActions payout={payout} roles={roles} onDone={state.reload} />

            {!treasurerOnly && payout.history.length > 0 && (
              <section className="card card--stack" aria-labelledby="payout-history">
                <h2 id="payout-history" className="card__title">{t('payouts.detail.history')}</h2>
                <RowsTable rows={payout.history} />
              </section>
            )}

            {!treasurerOnly && payout.extra.length > 0 && (
              <section className="card card--stack" aria-labelledby="payout-more">
                <h2 id="payout-more" className="card__title">{t('payouts.detail.more')}</h2>
                <FieldList fields={payout.extra} />
              </section>
            )}
          </>
        )}
      </DataState>
    </div>
  )
}
