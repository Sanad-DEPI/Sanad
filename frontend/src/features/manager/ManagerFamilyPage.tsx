import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { useAsync } from '../../lib/useAsync'
import { deactivateFamily, reactivateFamily } from '../../services/managerService'
import { toApiError } from '../../services/errors'
import { getFamilyRaw } from '../../services/staffService'
import { normalizeFamily } from '../../types/beneficiary'
import { FamilyRecord } from '../staff/FamilyRecord'

type Pending = 'deactivate' | 'reactivate' | null

/**
 * Manager's family record: the one place that may show family identity. The record is opened only
 * from an explicit click in the list (never automatically), and the deactivate / reactivate actions
 * confirm first and lock while the request runs.
 */
export function ManagerFamilyPage() {
  const { familyId = '' } = useParams()
  const { t } = useTranslation()
  const state = useAsync(() => getFamilyRaw(familyId), [familyId])
  const [pending, setPending] = useState<Pending>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  async function run(action: Exclude<Pending, null>, reason: string) {
    if (busy) return
    setBusy(true)
    setError(null)
    try {
      if (action === 'deactivate') await deactivateFamily(familyId, reason)
      else await reactivateFamily(familyId)
      setNotice(t(action === 'deactivate' ? 'manager.family.deactivated' : 'manager.family.reactivated'))
      setPending(null)
      state.reload()
    } catch (reason2) {
      setError(toApiError(reason2).message || t('common.loadFailed'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="page">
      <PageHeader title={t('staff.families.detailTitle')} actions={<Link to="/manager/families">{t('common.back')}</Link>} />
      {notice && <Alert variant="success">{notice}</Alert>}
      {error && <Alert variant="error">{error}</Alert>}
      <DataState state={state}>
        {(raw) => {
          const family = normalizeFamily(raw)
          return (
            <>
              <section className="card card--stack" aria-labelledby="family-state">
                <h2 id="family-state" className="card__title">{t('manager.family.stateTitle')}</h2>
                <p>
                  <span className={`badge badge--${family.isActive ? 'success' : 'neutral'}`}>
                    {t(family.isActive ? 'manager.family.active' : 'manager.family.inactive')}
                  </span>
                </p>
                {pending === 'deactivate' && (
                  <ConfirmPanel
                    title={t('manager.family.deactivateTitle')}
                    message={t('manager.family.deactivateMessage')}
                    commentLabel={t('manager.family.reason')}
                    confirmLabel={t('manager.family.deactivate')}
                    busy={busy}
                    onConfirm={(reason) => void run('deactivate', reason)}
                    onCancel={() => setPending(null)}
                  />
                )}
                {pending === 'reactivate' && (
                  <ConfirmPanel
                    title={t('manager.family.reactivateTitle')}
                    message={t('manager.family.reactivateMessage')}
                    confirmLabel={t('manager.family.reactivate')}
                    busy={busy}
                    onConfirm={() => void run('reactivate', '')}
                    onCancel={() => setPending(null)}
                  />
                )}
                {pending === null && (
                  <div className="filter-row">
                    {family.isActive ? (
                      <Button variant="secondary" onClick={() => setPending('deactivate')}>{t('manager.family.deactivate')}</Button>
                    ) : (
                      <Button onClick={() => setPending('reactivate')}>{t('manager.family.reactivate')}</Button>
                    )}
                  </div>
                )}
              </section>
              <FamilyRecord raw={raw} />
            </>
          )
        }}
      </DataState>
    </div>
  )
}
