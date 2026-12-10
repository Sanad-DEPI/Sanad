import { useState } from 'react'
import { NavLink } from 'react-router-dom'
import { navByRole } from '../app/navigation'
import { primaryRole } from '../app/roleHome'
import { LanguageSwitch } from '../components/LanguageSwitch'
import { useAuth } from '../features/auth/authContext'
import { useScrolled } from '../features/home/hooks'
import { NotificationBell } from '../features/notifications/NotificationBell'
import { useTranslation } from '../i18n/languageContext'
import { UserMenu } from './UserMenu'

/** One header for every page, using the original Home header chrome. */
export function AppHeader({ variant = 'page' }: { variant?: 'overlay' | 'page' }) {
  const { t } = useTranslation()
  const { user } = useAuth()
  const [open, setOpen] = useState(false)
  const scrolled = useScrolled(24)
  const solid = variant === 'page' || scrolled || open
  const role = user ? primaryRole(user.roles) : null
  const items = role
    ? [{ to: '/', labelKey: 'nav.home' as const }, ...navByRole[role]]
    : [
        { to: '/', labelKey: 'nav.home' as const },
        { to: '/login', labelKey: 'auth.login.title' as const },
      ]
  const drawerItems = role ? items : [...items, { to: '/donate', labelKey: 'nav.donate' as const }]
  const close = () => setOpen(false)
  const classes = [
    'app-header',
    variant === 'page' ? 'app-header--page' : 'app-header--overlay',
    solid && 'app-header--solid',
  ]
    .filter(Boolean)
    .join(' ')

  return (
    <header className={classes}>
      <div className="app-header__inner">
        <NavLink to="/" className="app-header__brand" aria-label={t('brand.name')} onClick={close}>
          <img src="/brand/sanad-logo-cream.png" alt={t('brand.name')} />
        </NavLink>
        <nav className="app-nav" aria-label={t('nav.main')}>
          {items.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.to === '/' || item.to === '/manager'}
              className="app-nav__link"
            >
              {t(item.labelKey)}
            </NavLink>
          ))}
        </nav>
        <div className="app-header__cluster">
          {user ? (
            <>
              <NotificationBell />
              <UserMenu />
            </>
          ) : (
            <>
              <NavLink to="/donate" className="button button--accent">
                {t('nav.donate')}
              </NavLink>
              <LanguageSwitch tone="dark" />
            </>
          )}
          <button
            type="button"
            className={`app-header__toggle${open ? ' app-header__toggle--open' : ''}`}
            aria-expanded={open}
            aria-controls="site-menu"
            aria-label={open ? t('nav.close') : t('nav.menu')}
            onClick={() => setOpen((value) => !value)}
          >
            <span className="app-header__bars" aria-hidden="true">
              <span className="app-header__bar" />
              <span className="app-header__bar" />
              <span className="app-header__bar" />
            </span>
          </button>
        </div>
      </div>
      <nav id="site-menu" className="app-nav-drawer" hidden={!open} aria-label={t('nav.overlay')}>
        {drawerItems.map((item) => (
          <NavLink
            key={item.to}
            to={item.to}
            end={item.to === '/' || item.to === '/manager'}
            className="app-nav-drawer__link"
            onClick={close}
          >
            {t(item.labelKey)}
          </NavLink>
        ))}
      </nav>
    </header>
  )
}
