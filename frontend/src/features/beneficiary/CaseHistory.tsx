import { useTranslation } from '../../i18n/languageContext'
import { labelOr } from '../../lib/labels'
import type { CaseApproval, CaseEvent } from '../../types/beneficiary'
import { StatusBadge } from '../../components/StatusBadge'

/** Status history and review steps exactly as the API returns them for this role. */
export function CaseHistory({ history, approvals }: { history: CaseEvent[]; approvals: CaseApproval[] }) {
  const { t, formatDate } = useTranslation()
  const when = (value: string | null) => (value ? formatDate(value, { dateStyle: 'medium', timeStyle: 'short' }) : '')
  return (
    <>
      <section className="card card--stack" aria-labelledby="history-title">
        <h2 id="history-title" className="card__title">{t('cases.detail.history')}</h2>
        {history.length === 0 ? (
          <p className="muted">{t('cases.detail.noHistory')}</p>
        ) : (
          <ol className="timeline">
            {history.map((event, index) => (
              <li key={index}>
                <StatusBadge status={event.label} />
                <span className="muted">{when(event.atUtc)}</span>
                {event.comment && <span>{event.comment}</span>}
              </li>
            ))}
          </ol>
        )}
      </section>
      {approvals.length > 0 && (
        <section className="card card--stack" aria-labelledby="approvals-title">
          <h2 id="approvals-title" className="card__title">{t('cases.detail.approvals')}</h2>
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">{t('cases.detail.step')}</th>
                  <th scope="col">{t('cases.detail.decision')}</th>
                  <th scope="col">{t('cases.detail.comment')}</th>
                  <th scope="col">{t('cases.detail.date')}</th>
                </tr>
              </thead>
              <tbody>
                {approvals.map((approval, index) => (
                  <tr key={index}>
                    <td>{labelOr(t, `cases.detail.steps.${approval.step}`, approval.step)}</td>
                    <td><StatusBadge status={approval.decision} /></td>
                    <td style={{ whiteSpace: 'normal' }}>{approval.comment ?? '—'}</td>
                    <td>{when(approval.atUtc) || '—'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}
    </>
  )
}
