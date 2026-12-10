import { useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { DataState } from '../../components/DataState'
import { useTranslation } from '../../i18n/languageContext'
import { labelOr } from '../../lib/labels'
import { useAsync } from '../../lib/useAsync'
import { calculateScore, getLatestScore } from '../../services/managerService'
import { toApiError } from '../../services/errors'
import { useFieldDisplay } from '../staff/fieldDisplay'

/**
 * The case score: score, priority band and eligibility recommendation exactly as the API returns them.
 * It is a recommendation only: the Manager records the decision in the Eligibility step below.
 */
export function ScorePanel({ caseId }: { caseId: string }) {
  const { t, formatNumber, formatDate } = useTranslation()
  const { label, value } = useFieldDisplay()
  const state = useAsync(() => getLatestScore(caseId), [caseId])
  const [asking, setAsking] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  async function calculate(reason: string) {
    if (busy) return
    setBusy(true)
    setError(null)
    try {
      await calculateScore(caseId, reason)
      setAsking(false)
      setNotice(t('manager.score.calculated'))
      state.reload()
    } catch (failure) {
      const message = toApiError(failure).message
      setError(
        message === 'There is no active scoring rule set.' || message === 'No active scoring rule set.'
          ? t('manager.score.noActiveRules')
          : message || t('common.loadFailed'),
      )
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="card card--stack" aria-labelledby="score-title">
      <h2 id="score-title" className="card__title">{t('manager.score.title')}</h2>
      <p className="muted">{t('manager.score.intro')}</p>
      {notice && <Alert variant="success">{notice}</Alert>}
      {error && <Alert variant="error">{error}</Alert>}
      <DataState state={state}>
        {({ score }) =>
          score === null ? (
            <p className="muted">{t('manager.score.none')}</p>
          ) : (
            <>
              <dl className="summary-grid">
                <div>
                  <dt className="muted">{t('manager.score.score')}</dt>
                  <dd className="summary-grid__value">{score.score === null ? '—' : formatNumber(score.score, { maximumFractionDigits: 2 })}</dd>
                </div>
                <div>
                  <dt className="muted">{t('manager.score.band')}</dt>
                  <dd className="summary-grid__value">{labelOr(t, `manager.score.bands.${score.priorityBand}`, score.priorityBand)}</dd>
                </div>
                <div>
                  <dt className="muted">{t('manager.score.recommendation')}</dt>
                  <dd className="summary-grid__value">{labelOr(t, `manager.score.recommendations.${score.recommendation}`, score.recommendation)}</dd>
                </div>
              </dl>
              {score.calculatedAtUtc && (
                <p className="muted">{t('manager.score.calculatedAt', { date: formatDate(score.calculatedAtUtc, { dateStyle: 'medium', timeStyle: 'short' }) })}</p>
              )}
              {score.extras.length > 0 && (
                <dl className="detail-list">
                  {score.extras.map((field) => (
                    <div key={field.key} style={{ display: 'contents' }}>
                      <dt>{label(field.key)}</dt>
                      <dd>{value(field.value)}</dd>
                    </div>
                  ))}
                </dl>
              )}
              {score.breakdown.length > 0 && (
                <div className="table-wrap">
                  <table className="table">
                    <thead>
                      <tr>
                        {Array.from(new Set(score.breakdown.flatMap((row) => row.map((field) => field.key)))).map((key) => (
                          <th scope="col" key={key}>{label(key)}</th>
                        ))}
                      </tr>
                    </thead>
                    <tbody>
                      {score.breakdown.map((row, index) => (
                        <tr key={index}>
                          {Array.from(new Set(score.breakdown.flatMap((r) => r.map((field) => field.key)))).map((key) => {
                            const found = row.find((field) => field.key === key)
                            return <td key={key}>{found ? value(found.value) : '—'}</td>
                          })}
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </>
          )
        }
      </DataState>
      {asking ? (
        <ConfirmPanel
          title={t('manager.score.confirmTitle')}
          message={t('manager.score.confirmMessage')}
          commentLabel={t('manager.score.reason')}
          confirmLabel={t('manager.score.calculate')}
          busy={busy}
          onConfirm={(reason) => void calculate(reason)}
          onCancel={() => setAsking(false)}
        />
      ) : (
        <div className="filter-row">
          <Button variant="secondary" onClick={() => setAsking(true)} disabled={state.loading && state.data === null}>
            {state.data?.score ? t('manager.score.recalculate') : t('manager.score.calculate')}
          </Button>
        </div>
      )}
    </section>
  )
}
