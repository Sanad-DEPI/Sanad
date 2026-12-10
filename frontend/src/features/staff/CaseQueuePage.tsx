import { useState } from 'react'
import { Link } from 'react-router-dom'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { shortId } from '../../lib/shortId'
import { useAsync } from '../../lib/useAsync'
import { listStaffCases, staffPageSize } from '../../services/staffService'
import type { CaseItem } from '../../types/beneficiary'
import { Pager } from './Pager'

interface Props {
  /** Where each row links to, for example `/reviewer/cases`. */
  basePath: string
  variant: 'reviewer' | 'field' | 'manager'
}

/** Queue shared by the Document Reviewer and the Field Officer. Rows show only what the API returns for the role. */
export function CaseQueuePage({ basePath, variant }: Props) {
  const { t, formatDate } = useTranslation()
  const [page, setPage] = useState(1)
  const state = useAsync(() => listStaffCases(page), [page])
  // Manager only: the endpoint has no status filter, so this narrows the rows of the current page.
  const [readyOnly, setReadyOnly] = useState(false)

  const renderTable = (items: CaseItem[]) => (
    <div className="table-wrap">
      <table className="table">
        <thead>
          <tr>
            <th scope="col">{t('staff.queue.case')}</th>
            <th scope="col">{t('cases.detail.status')}</th>
            <th scope="col">{t('cases.list.submitted')}</th>
            <th scope="col"><span className="sr-only">{t('cases.list.open')}</span></th>
          </tr>
        </thead>
        <tbody>
          {items.map((item) => (
            <tr key={item.id}>
              <td className="monospace">{shortId(item.id)}</td>
              <td><StatusBadge status={item.status} /></td>
              <td>{item.submittedAtUtc ? formatDate(item.submittedAtUtc, { dateStyle: 'medium' }) : '—'}</td>
              <td><Link to={`${basePath}/${item.id}`}>{t('staff.queue.open')}</Link></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )

  return (
    <div className="page">
      <PageHeader title={t(`staff.queue.${variant}.title`)} intro={t(`staff.queue.${variant}.intro`)} />
      {variant === 'manager' && (
        <div className="card case-queue__filters">
          <label className="case-queue__toggle">
            <input type="checkbox" checked={readyOnly} onChange={(event) => setReadyOnly(event.target.checked)} />
            <span>{t('manager.queue.readyOnly')}</span>
          </label>
        </div>
      )}
      <DataState state={state} isEmpty={(list) => list.length === 0} emptyText={t('staff.queue.empty')}>
        {(all) => {
          if (variant === 'reviewer') {
            const statusOf = (item: CaseItem) => (item.status ?? '').replace(/[\s_-]/g, '').toLowerCase()
            const pending = all.filter((item) => statusOf(item) === 'pendingreview')
            const groups = [
              {
                key: 'awaitingField',
                title: t('staff.queue.reviewer.awaitingField'),
                empty: t('staff.queue.reviewer.awaitingFieldEmpty'),
                items: pending.filter((item) => item.fieldAssessmentApproved !== true),
              },
              {
                key: 'ready',
                title: t('staff.queue.reviewer.ready'),
                empty: t('staff.queue.reviewer.readyEmpty'),
                items: pending.filter((item) => item.fieldAssessmentApproved === true),
              },
              {
                key: 'completed',
                title: t('staff.queue.reviewer.completed'),
                empty: t('staff.queue.reviewer.completedEmpty'),
                items: all.filter((item) => statusOf(item) === 'verified'),
              },
            ]

            return (
              <>
                {groups.map((group) => (
                  <section
                    key={group.key}
                    className="card card--stack"
                    aria-labelledby={`reviewer-queue-${group.key}`}
                  >
                    <h2 id={`reviewer-queue-${group.key}`} className="card__title">{group.title}</h2>
                    {group.items.length > 0
                      ? renderTable(group.items)
                      : <p className="muted">{group.empty}</p>}
                  </section>
                ))}
                <Pager page={page} hasMore={all.length >= staffPageSize} onPage={setPage} />
              </>
            )
          }

          const list = variant === 'manager' && readyOnly ? all.filter((item) => (item.status ?? '').replace(/[\s_-]/g, '').toLowerCase() === 'pendingreview') : all
          return (
          <>
            {renderTable(list)}
            {list.length === 0 && <p className="muted state-block">{t('manager.queue.noneReady')}</p>}
            <Pager page={page} hasMore={all.length >= staffPageSize} onPage={setPage} />
          </>
          )
        }}
      </DataState>
    </div>
  )
}
