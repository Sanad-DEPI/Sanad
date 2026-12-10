import { useState } from 'react'
import { Link } from 'react-router-dom'
import { navByRole } from '../../app/navigation'
import { primaryRole } from '../../app/roleHome'
import { useLanguage } from '../../app/i18n/useLanguage'
import { useAuth } from '../auth/authContext'
import { useTranslation } from '../../i18n/languageContext'
import { UserMenu } from '../../layouts/UserMenu'
import { homeContent } from './homeContent'
import { useScrolled } from './hooks'

export function SiteHeader() {
  const { language, toggleLanguage } = useLanguage()
  const { t } = useTranslation()
  const { user } = useAuth()
  const content = homeContent[language]
  const scrolled = useScrolled(24)
  const [open, setOpen] = useState(false)
  const solid = scrolled || open
  const logo = '/brand/sanad-logo-cream.png'
  const classes = ['top-nav', solid && 'top-nav--solid'].filter(Boolean).join(' ')
  const role = user ? primaryRole(user.roles) : null
  const dashboard = role ? navByRole[role]?.[0] : undefined

  return (
    <header className={classes}>
      <div className="top-nav__bar">
        <a className="top-nav__brand" href="#top" aria-label={content.brand} onClick={() => setOpen(false)}>
          <img className="top-nav__logo" src={logo} alt={content.brand} />
        </a>

        <nav className="top-nav__nav" aria-label={content.header.menu}>
          {content.nav.map((item) => (
            <a key={item.id} className="top-nav__link" href={`#${item.id}`}>
              {item.label}
            </a>
          ))}
        </nav>

        <div className="top-nav__cluster">
          {user ? (
            <>
              {dashboard && (
                <Link className="top-nav__login" to={dashboard.to}>
                  {t(dashboard.labelKey)}
                </Link>
              )}
              <UserMenu />
            </>
          ) : (
            <Link className="top-nav__login" to="/login">
              {content.header.login}
            </Link>
          )}
          <Link className="button button--accent" to="/donate">
            {content.header.donate}
          </Link>
          <button
            type="button"
            className="top-nav__lang"
            onClick={toggleLanguage}
            aria-label={content.header.switchLabel}
            lang={language === 'ar' ? 'en' : 'ar'}
          >
            {content.header.switchTo}
          </button>
          <button
            type="button"
            className="top-nav__toggle"
            aria-expanded={open}
            aria-controls="mobile-menu"
            onClick={() => setOpen((value) => !value)}
          >
            {open ? content.header.close : content.header.menu}
          </button>
        </div>
      </div>

      <nav id="mobile-menu" className="top-nav__drawer" hidden={!open} aria-label={content.header.menu}>
        {content.nav.map((item) => (
          <a key={item.id} className="top-nav__drawer-link" href={`#${item.id}`} onClick={() => setOpen(false)}>
            {item.label}
          </a>
        ))}
        {user && dashboard ? (
          <Link className="top-nav__drawer-link" to={dashboard.to}>
            {t(dashboard.labelKey)}
          </Link>
        ) : (
          !user && (
            <Link className="top-nav__drawer-link" to="/login">
              {content.header.login}
            </Link>
          )
        )}
        <Link className="top-nav__drawer-link" to="/donate">
          {content.header.donate}
        </Link>
      </nav>
    </header>
  )
}
