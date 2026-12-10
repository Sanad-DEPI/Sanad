import { useState } from 'react'
import { Link } from 'react-router-dom'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { scalarFields } from '../../lib/genericFields'
import { shortId } from '../../lib/shortId'
import { useAsync } from '../../lib/useAsync'
import { listFamilySummaries, staffPageSize } from '../../services/staffService'
import { useFieldDisplay } from './fieldDisplay'
import { Pager } from './Pager'

const hidden = ['id', 'familyId']

/** Anonymous family summaries. Columns are whatever the API returns for this role. */
export function FamilyListPage({ basePath = '/reviewer/families' }: { basePath?: string }) {
  const { t } = useTranslation()
  const { label, value } = useFieldDisplay()
  const [page, setPage] = useState(1)
  const state = useAsync(() => listFamilySummaries(page), [page])

  return (
    <div className="page">
      <PageHeader title={t('staff.families.title')} intro={t('staff.families.intro')} />
      <DataState state={state} isEmpty={(list) => list.length === 0} emptyText={t('staff.families.empty')}>
        {(list) => {
          const rows = list.map((raw) => {
            const record = raw as Record<string, unknown>
            return { id: String(record?.id ?? record?.familyId ?? ''), fields: scalarFields(raw, hidden) }
          })
          const columns = Array.from(new Set(rows.flatMap((row) => row.fields.map((field) => field.key))))
          return (
            <>
              <div className="table-wrap staff-family-list__table">
                <table className="table">
                  <thead>
                    <tr>
                      <th scope="col">{t('staff.families.reference')}</th>
                      {columns.map((key) => (
                        <th scope="col" key={key}>{label(key)}</th>
                      ))}
                      <th scope="col"><span className="sr-only">{t('staff.queue.open')}</span></th>
                    </tr>
                  </thead>
                  <tbody>
                    {rows.map((row) => (
                      <tr key={row.id}>
                        <td className="monospace">{shortId(row.id)}</td>
                        {columns.map((key) => {
                          const found = row.fields.find((field) => field.key === key)
                          return <td key={key}>{found ? value(found.value, key) : '—'}</td>
                        })}
                        <td>{row.id && <Link to={`${basePath}/${row.id}`}>{t('staff.queue.open')}</Link>}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <Pager page={page} hasMore={list.length >= staffPageSize} onPage={setPage} />
            </>
          )
        }}
      </DataState>
    </div>
  )
}
