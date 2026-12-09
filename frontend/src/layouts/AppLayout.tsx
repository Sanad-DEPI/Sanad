import type { ReactNode } from 'react'
import { NavLink, Outlet } from 'react-router-dom'
import { navByRole } from '../app/navigation'
import { primaryRole } from '../app/roleHome'
import { useAuth } from '../features/auth/authContext'
import { useScrolled } from '../features/home/hooks'
import { NotificationBell } from '../features/notifications/NotificationBell'
import { useTranslation } from '../i18n/languageContext'
import { UserMenu } from './UserMenu'

export function AppLayout({ children }: { children?: ReactNode }) {
  const { t } = useTranslation()
  const { user } = useAuth()
  const scrolled = useScrolled(8)
  const role = user ? primaryRole(user.roles) : null
  const items = role ? navByRole[role] : []

  return (
    <div className="app-shell">
      <a className="skip-link" href="#main">{t('shell.skip')}</a>
      <header className={scrolled ? 'app-header app-header--scrolled' : 'app-header'}>
        <div className="app-header__inner">
          <NavLink to="/" className="app-header__brand" aria-label={t('brand.name')}>
            <img src="/brand/sanad-logo.png" alt={t('brand.name')} />
          </NavLink>
          <nav className="app-nav" aria-label={t('nav.main')}>
            {items.map((item) => (
              <NavLink key={item.to} to={item.to} end={item.to === '/manager'} className="app-nav__link">
                {t(item.labelKey)}
              </NavLink>
            ))}
          </nav>
          <div className="app-header__cluster">
            <NotificationBell />
            <UserMenu />
          </div>
        </div>
      </header>
      <main className="app-main" id="main">
        {children ?? <Outlet />}
      </main>
    </div>
  )
}
