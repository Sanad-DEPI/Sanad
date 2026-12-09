import { Link } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { isActiveCase } from '../../lib/caseRules'
import { useAsync } from '../../lib/useAsync'
import { listMyCases } from '../../services/beneficiaryService'

export function CasesPage() {
  const { t, formatDate } = useTranslation()
  const state = useAsync(listMyCases, [])
  const hasActive = (state.data ?? []).some((item) => isActiveCase(item.status))

  return (
    <div className="page">
      <PageHeader
        title={t('cases.list.title')}
        intro={t('cases.list.intro')}
        actions={
          state.data && !hasActive ? (
            <Link className="button button--accent" to="/beneficiary/cases/new">{t('cases.list.newCase')}</Link>
          ) : undefined
        }
      />
      {hasActive && <Alert variant="info">{t('cases.list.activeExists')}</Alert>}
      <DataState state={state} isEmpty={(list) => list.length === 0} emptyText={t('cases.list.none')}>
        {(list) => (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">{t('cases.detail.status')}</th>
                  <th scope="col">{t('cases.list.created')}</th>
                  <th scope="col">{t('cases.list.submitted')}</th>
                  <th scope="col"><span className="sr-only">{t('cases.list.open')}</span></th>
                </tr>
              </thead>
              <tbody>
                {[...list]
                  .sort((a, b) => Date.parse(b.createdAtUtc ?? '') - Date.parse(a.createdAtUtc ?? '') || 0)
                  .map((item) => (
                    <tr key={item.id}>
                      <td><StatusBadge status={item.status} /></td>
                      <td>{item.createdAtUtc ? formatDate(item.createdAtUtc, { dateStyle: 'medium' }) : '—'}</td>
                      <td>{item.submittedAtUtc ? formatDate(item.submittedAtUtc, { dateStyle: 'medium' }) : t('cases.list.notSubmitted')}</td>
                      <td><Link to={`/beneficiary/cases/${item.id}`}>{t('cases.list.open')}</Link></td>
                    </tr>
                  ))}
              </tbody>
            </table>
          </div>
        )}
      </DataState>
    </div>
  )
}
