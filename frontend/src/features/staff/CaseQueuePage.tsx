import { useState } from 'react'
import { Link } from 'react-router-dom'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { shortId } from '../../lib/shortId'
import { useAsync } from '../../lib/useAsync'
import { listStaffCases, staffPageSize } from '../../services/staffService'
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

  return (
    <div className="page">
      <PageHeader title={t(`staff.queue.${variant}.title`)} intro={t(`staff.queue.${variant}.intro`)} />
      {variant === 'manager' && (
        <label className="filter-row">
          <input type="checkbox" checked={readyOnly} onChange={(event) => setReadyOnly(event.target.checked)} />
          <span>{t('manager.queue.readyOnly')}</span>
        </label>
      )}
      <DataState state={state} isEmpty={(list) => list.length === 0} emptyText={t('staff.queue.empty')}>
        {(all) => {
          const list = variant === 'manager' && readyOnly ? all.filter((item) => (item.status ?? '').replace(/[\s_-]/g, '').toLowerCase() === 'pendingreview') : all
          return (
          <>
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
                  {list.map((item) => (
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
            {list.length === 0 && <p className="muted state-block">{t('manager.queue.noneReady')}</p>}
            <Pager page={page} hasMore={all.length >= staffPageSize} onPage={setPage} />
          </>
          )
        }}
      </DataState>
    </div>
  )
}
