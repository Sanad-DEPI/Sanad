import { useEffect, useId, useRef, useState } from 'react'
import { Button } from '../components/Button'
import { LanguageSwitch } from '../components/LanguageSwitch'
import { useAuth } from '../features/auth/authContext'
import { useTranslation } from '../i18n/languageContext'
import { getCurrentUser } from '../services/authService'
import type { CurrentUser } from '../types/auth'
import type { TranslationKey } from '../i18n/translations/types'

export function UserMenu() {
  const { t } = useTranslation()
  const { user, logout } = useAuth()
  const [open, setOpen] = useState(false)
  const [me, setMe] = useState<CurrentUser | null>(null)
  const [failed, setFailed] = useState(false)
  const [loggingOut, setLoggingOut] = useState(false)
  const panelId = useId()
  const rootRef = useRef<HTMLDivElement>(null)

  // GET /me is loaded the first time the menu opens.
  useEffect(() => {
    if (!open || me) return
    let cancelled = false
    getCurrentUser()
      .then((value) => !cancelled && setMe(value))
      .catch(() => !cancelled && setFailed(true))
    return () => {
      cancelled = true
    }
  }, [open, me])

  useEffect(() => {
    if (!open) return
    const onKey = (event: KeyboardEvent) => event.key === 'Escape' && setOpen(false)
    const onClick = (event: MouseEvent) => {
      if (!rootRef.current?.contains(event.target as Node)) setOpen(false)
    }
    window.addEventListener('keydown', onKey)
    window.addEventListener('mousedown', onClick)
    return () => {
      window.removeEventListener('keydown', onKey)
      window.removeEventListener('mousedown', onClick)
    }
  }, [open])

  const email = me?.email ?? user?.email ?? ''
  const roles = (me?.roles ?? user?.roles ?? []).map((role) => {
    const key = `shell.roles.${role}` as TranslationKey
    const label = t(key)
    return label === key ? role : label
  })

  async function handleLogout() {
    if (loggingOut) return
    setLoggingOut(true)
    await logout()
  }

  return (
    <div className="user-menu" ref={rootRef}>
      <button type="button" className="user-menu__trigger" aria-expanded={open} aria-controls={panelId} onClick={() => setOpen((value) => !value)}>
        <span className="user-menu__avatar" aria-hidden="true">{email.charAt(0).toUpperCase()}</span>
        <span className="user-menu__label">{t('shell.account')}</span>
      </button>
      {open && (
        <div className="user-menu__panel card" id={panelId} role="dialog" aria-label={t('shell.account')}>
          <p className="muted">{t('shell.signedInAs')}</p>
          <p className="user-menu__email" dir="ltr">{email}</p>
          <p className="muted">{t('shell.role')}: {roles.join(', ')}</p>
          {failed && <p className="field-error">{t('shell.loadFailed')}</p>}
          <div className="user-menu__actions">
            <LanguageSwitch />
            <Button variant="secondary" size="sm" onClick={handleLogout} disabled={loggingOut}>
              {t('shell.logout')}
            </Button>
          </div>
        </div>
      )}
    </div>
  )
}
