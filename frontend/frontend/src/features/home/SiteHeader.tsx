import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useLanguage } from '../../app/i18n/useLanguage'
import { homeContent } from './homeContent'
import { useScrolled } from './hooks'

export function SiteHeader() {
  const { language, toggleLanguage } = useLanguage()
  const content = homeContent[language]
  const scrolled = useScrolled(24)
  const [open, setOpen] = useState(false)
  const solid = scrolled || open
  const logo = solid ? '/brand/sanad-logo.png' : '/brand/sanad-logo-cream.png'
  const classes = ['site-header', solid && 'site-header--solid'].filter(Boolean).join(' ')

  return (
    <header className={classes}>
      <div className="site-header__bar">
        <a className="site-header__brand" href="#top" aria-label={content.brand} onClick={() => setOpen(false)}>
          <img className="site-header__logo" src={logo} alt={content.brand} />
        </a>

        <nav className="site-header__nav" aria-label={content.header.menu}>
          {content.nav.map((item) => (
            <a key={item.id} className="site-header__link" href={`#${item.id}`}>
              {item.label}
            </a>
          ))}
        </nav>

        <div className="site-header__actions">
          <button
            type="button"
            className="site-header__lang"
            onClick={toggleLanguage}
            aria-label={content.header.switchLabel}
            lang={language === 'ar' ? 'en' : 'ar'}
          >
            {content.header.switchTo}
          </button>
          <Link className="site-header__login" to="/login">
            {content.header.login}
          </Link>
          <Link className="button button--accent" to="/donate">
            {content.header.donate}
          </Link>
          <button
            type="button"
            className="site-header__toggle"
            aria-expanded={open}
            aria-controls="mobile-menu"
            onClick={() => setOpen((value) => !value)}
          >
            {open ? content.header.close : content.header.menu}
          </button>
        </div>
      </div>

      <nav id="mobile-menu" className="site-header__drawer" hidden={!open} aria-label={content.header.menu}>
        {content.nav.map((item) => (
          <a key={item.id} className="site-header__drawer-link" href={`#${item.id}`} onClick={() => setOpen(false)}>
            {item.label}
          </a>
        ))}
        <Link className="site-header__drawer-link" to="/login">
          {content.header.login}
        </Link>
        <Link className="site-header__drawer-link" to="/donate">
          {content.header.donate}
        </Link>
      </nav>
    </header>
  )
}
