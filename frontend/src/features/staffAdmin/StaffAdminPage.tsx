import { useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { SelectField } from '../../components/SelectField'
import { useTranslation } from '../../i18n/languageContext'
import type { TranslationKey } from '../../i18n/translations/types'
import { canActivate, canDeactivate, isOwnAccount, roleChangeOptions } from '../../lib/staffAdmin'
import { useAsync } from '../../lib/useAsync'
import { toApiError } from '../../services/errors'
import { changeStaffRole, createStaff, listStaff, setStaffActive } from '../../services/staffAdminService'
import type { StaffAccount } from '../../types/staffAdmin'
import { useAuth } from '../auth/authContext'
import { StaffCreateForm } from './StaffCreateForm'

type Acting =
  | { kind: 'pickRole'; account: StaffAccount }
  | { kind: 'role'; account: StaffAccount; role: string }
  | { kind: 'deactivate' | 'activate'; account: StaffAccount }
  | null

/** Staff accounts for the Super Admin. Role change, deactivate and activate ask for confirmation first. */
export function StaffAdminPage() {
  const { t } = useTranslation()
  const { user } = useAuth()
  const state = useAsync(listStaff, [])
  const [acting, setActing] = useState<Acting>(null)
  const [creating, setCreating] = useState(false)
  const [pickedRole, setPickedRole] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  const roleLabel = (role: string | null) => {
    if (!role) return '—'
    const key = `shell.roles.${role}` as TranslationKey
    const text = t(key)
    return text === key ? role : text
  }
  const who = (account: StaffAccount) => account.email ?? account.id

  async function run(action: () => Promise<unknown>, done: string) {
    if (busy) return
    setBusy(true)
    setError(null)
    setNotice(null)
    try {
      await action()
      setActing(null)
      setCreating(false)
      setNotice(done)
      state.reload()
    } catch (reason) {
      setError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setBusy(false)
    }
  }

  function begin(next: Acting) {
    if (busy) return
    setError(null)
    setNotice(null)
    setCreating(false)
    setPickedRole('')
    setActing(next)
  }

  return (
    <div className="page">
      <PageHeader
        title={t('staffAdmin.title')}
        intro={t('staffAdmin.intro')}
        actions={!creating && <Button onClick={() => { setActing(null); setError(null); setNotice(null); setCreating(true) }}>{t('staffAdmin.new')}</Button>}
      />

      {notice && <Alert variant="success">{notice}</Alert>}
      {error && <Alert variant="error">{error}</Alert>}

      {creating && (
        <StaffCreateForm
          busy={busy}
          onCancel={() => setCreating(false)}
          onCreate={(values) => run(() => createStaff(values), t('staffAdmin.create.done', { email: values.email }))}
        />
      )}

      {acting?.kind === 'pickRole' && (
        <section className="card staff-form" aria-label={t('staffAdmin.changeRole.title', { email: who(acting.account) })}>
          <h2 className="card__title">{t('staffAdmin.changeRole.title', { email: who(acting.account) })}</h2>
          <p className="muted">{t('staffAdmin.changeRole.current', { role: roleLabel(acting.account.role) })}</p>
          <SelectField
            id="staff-new-role"
            label={t('staffAdmin.changeRole.newRole')}
            value={pickedRole}
            onChange={setPickedRole}
            placeholder={t('staffAdmin.create.rolePlaceholder')}
            options={roleChangeOptions(acting.account).map((role) => ({ value: role, label: roleLabel(role) }))}
          />
          <div className="filter-row">
            <Button disabled={!pickedRole} onClick={() => setActing({ kind: 'role', account: acting.account, role: pickedRole })}>{t('staffAdmin.changeRole.review')}</Button>
            <Button variant="secondary" onClick={() => setActing(null)}>{t('common.cancel')}</Button>
          </div>
        </section>
      )}
      {acting?.kind === 'role' && (
        <ConfirmPanel
          title={t('staffAdmin.changeRole.confirmTitle')}
          message={t('staffAdmin.changeRole.confirmMessage', { email: who(acting.account), from: roleLabel(acting.account.role), to: roleLabel(acting.role) })}
          confirmLabel={t('staffAdmin.changeRole.confirm')}
          busy={busy}
          onConfirm={() => run(() => changeStaffRole(acting.account.id, acting.role), t('staffAdmin.changeRole.done'))}
          onCancel={() => setActing(null)}
        />
      )}
      {acting?.kind === 'deactivate' && (
        <ConfirmPanel
          title={t('staffAdmin.deactivate.confirmTitle')}
          message={t('staffAdmin.deactivate.confirmMessage', { email: who(acting.account) })}
          confirmLabel={t('staffAdmin.deactivate.confirm')}
          busy={busy}
          onConfirm={() => run(() => setStaffActive(acting.account.id, false), t('staffAdmin.deactivate.done'))}
          onCancel={() => setActing(null)}
        />
      )}
      {acting?.kind === 'activate' && (
        <ConfirmPanel
          title={t('staffAdmin.activate.confirmTitle')}
          message={t('staffAdmin.activate.confirmMessage', { email: who(acting.account) })}
          confirmLabel={t('staffAdmin.activate.confirm')}
          busy={busy}
          onConfirm={() => run(() => setStaffActive(acting.account.id, true), t('staffAdmin.activate.done'))}
          onCancel={() => setActing(null)}
        />
      )}

      <DataState state={state} isEmpty={(list) => list.length === 0} emptyText={t('staffAdmin.empty')}>
        {(list) => (
          <div className="table-wrap">
            <table className="table">
              <caption className="sr-only">{t('staffAdmin.title')}</caption>
              <thead>
                <tr>
                  <th scope="col">{t('staffAdmin.email')}</th>
                  <th scope="col">{t('staffAdmin.role')}</th>
                  <th scope="col">{t('staffAdmin.status')}</th>
                  <th scope="col">{t('staffAdmin.actions')}</th>
                </tr>
              </thead>
              <tbody>
                {list.map((account) => {
                  const own = isOwnAccount(account, user?.email)
                  return (
                    <tr key={account.id}>
                      <td dir="ltr">
                        {account.email ?? '—'}
                        {own && <span className="badge badge--neutral staff-own">{t('staffAdmin.you')}</span>}
                      </td>
                      <td>
                        {account.roles.length > 1 ? account.roles.map(roleLabel).join(', ') : roleLabel(account.role)}
                      </td>
                      <td>
                        {account.isActive === null ? (
                          '—'
                        ) : (
                          <span className={`badge badge--${account.isActive ? 'success' : 'neutral'}`}>
                            {account.isActive ? t('staffAdmin.active') : t('staffAdmin.inactive')}
                          </span>
                        )}
                      </td>
                      <td>
                        {own ? (
                          <span className="muted">{t('staffAdmin.ownAccount')}</span>
                        ) : (
                          <div className="filter-row">
                            <Button size="sm" variant="secondary" disabled={busy} onClick={() => begin({ kind: 'pickRole', account })}>{t('staffAdmin.changeRole.button')}</Button>
                            {canDeactivate(account) && (
                              <Button size="sm" variant="secondary" disabled={busy} onClick={() => begin({ kind: 'deactivate', account })}>{t('staffAdmin.deactivate.button')}</Button>
                            )}
                            {canActivate(account) && (
                              <Button size="sm" variant="secondary" disabled={busy} onClick={() => begin({ kind: 'activate', account })}>{t('staffAdmin.activate.button')}</Button>
                            )}
                          </div>
                        )}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}
      </DataState>
    </div>
  )
}
