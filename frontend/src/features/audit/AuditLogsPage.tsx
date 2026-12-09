import { useState, type FormEvent } from 'react'
import { Button } from '../../components/Button'
import { DataState } from '../../components/DataState'
import { FormField } from '../../components/FormField'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { auditPageSize, buildAuditQuery, filtersAreEmpty, hasInvalidRange, noAuditFilters, type AuditFilters } from '../../lib/auditFilters'
import { useAsync } from '../../lib/useAsync'
import { listAuditLogs } from '../../services/auditService'
import { Pager } from '../staff/Pager'
import { FieldList } from '../manager/ResultView'

/** Read-only audit log for the Manager and the Auditor. There are no edit or delete actions by design. */
export function AuditLogsPage() {
  const { t, formatDate } = useTranslation()
  const [draft, setDraft] = useState<AuditFilters>(noAuditFilters)
  const [applied, setApplied] = useState<AuditFilters>(noAuditFilters)
  const [page, setPage] = useState(1)
  const invalidRange = hasInvalidRange(draft)
  const state = useAsync(() => listAuditLogs(buildAuditQuery(applied, page)), [applied, page])

  const setField = (key: keyof AuditFilters) => (value: string) => setDraft((current) => ({ ...current, [key]: value }))

  function apply(event: FormEvent) {
    event.preventDefault()
    if (invalidRange) return
    setPage(1)
    setApplied(draft)
  }

  function reset() {
    setDraft(noAuditFilters)
    setApplied(noAuditFilters)
    setPage(1)
  }

  return (
    <div className="page">
      <PageHeader title={t('auditLogs.title')} intro={t('auditLogs.intro')} />

      <form className="card audit-filters" onSubmit={apply} aria-label={t('auditLogs.filters')}>
        <FormField id="audit-entity-name" label={t('auditLogs.entityName')} value={draft.entityName} onChange={setField('entityName')} />
        <FormField id="audit-entity-id" label={t('auditLogs.entityId')} value={draft.entityId} onChange={setField('entityId')} />
        <FormField id="audit-action" label={t('auditLogs.action')} value={draft.action} onChange={setField('action')} />
        <FormField id="audit-from" type="date" label={t('auditLogs.fromDate')} value={draft.fromDate} onChange={setField('fromDate')} />
        <FormField
          id="audit-to"
          type="date"
          label={t('auditLogs.toDate')}
          value={draft.toDate}
          onChange={setField('toDate')}
          error={invalidRange ? t('auditLogs.rangeInvalid') : undefined}
          hint={t('auditLogs.utcHint')}
        />
        <div className="filter-row audit-filters__actions">
          <Button type="submit" disabled={invalidRange}>{t('auditLogs.apply')}</Button>
          <Button variant="secondary" onClick={reset} disabled={filtersAreEmpty(draft) && filtersAreEmpty(applied)}>{t('auditLogs.reset')}</Button>
        </div>
      </form>

      <DataState
        state={state}
        isEmpty={(rows) => rows.length === 0 && page === 1}
        emptyText={filtersAreEmpty(applied) ? t('auditLogs.empty') : t('auditLogs.emptyFiltered')}
      >
        {(rows) => (
          <>
            {rows.length === 0 && <p className="muted">{t('auditLogs.emptyPage')}</p>}
            {rows.length > 0 && (
              <div className="table-wrap">
                <table className="table">
                  <caption className="sr-only">{t('auditLogs.title')}</caption>
                  <thead>
                    <tr>
                      <th scope="col">{t('auditLogs.when')}</th>
                      <th scope="col">{t('auditLogs.action')}</th>
                      <th scope="col">{t('auditLogs.entityName')}</th>
                      <th scope="col">{t('auditLogs.entityId')}</th>
                      <th scope="col">{t('auditLogs.actor')}</th>
                      <th scope="col">{t('auditLogs.details')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {rows.map((row, index) => (
                      <tr key={row.id ?? `${page}-${index}`}>
                        <td>{row.occurredAtUtc ? formatDate(row.occurredAtUtc, { dateStyle: 'medium', timeStyle: 'medium' }) : '—'}</td>
                        <td>{row.action ?? '—'}</td>
                        <td>{row.entityName ?? '—'}</td>
                        <td dir="ltr">{row.entityId ?? '—'}</td>
                        <td dir="ltr">{row.actor ?? '—'}</td>
                        <td className="audit-details-cell">
                          {row.details || row.extra.length > 0 ? (
                            <details className="audit-details">
                              <summary>{t('auditLogs.show')}</summary>
                              {row.details && <pre className="audit-details__text" dir="ltr">{row.details}</pre>}
                              {row.extra.length > 0 && <FieldList fields={row.extra} />}
                            </details>
                          ) : (
                            '—'
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </>
        )}
      </DataState>

      <Pager page={page} hasMore={(state.data?.length ?? 0) >= auditPageSize} onPage={setPage} />
    </div>
  )
}
