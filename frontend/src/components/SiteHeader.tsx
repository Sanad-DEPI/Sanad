import { useEffect, useState, type CSSProperties } from 'react'
import { Link, NavLink, useLocation } from 'react-router-dom'
import markDark from '../assets/logo-mark.png'
import markLight from '../assets/logo-mark-light.png'
import { useAuth } from '../features/auth/authContext'
import { useTranslation } from '../i18n/languageContext'
import { LanguageSwitch } from './LanguageSwitch'

export function SiteHeader() {
  const { user } = useAuth()
  const { t, formatNumber } = useTranslation()
  const { pathname } = useLocation()
  const [open, setOpen] = useState(false)
  const [scrolled, setScrolled] = useState(false)
  const [hidden, setHidden] = useState(false)
  const isHome = pathname === '/'

  useEffect(() => {
    let last = window.scrollY
    const onScroll = () => {
      const y = window.scrollY
      setScrolled(y > 24)
      setHidden(y > last && y > 240)
      last = y
    }
    onScroll()
    window.addEventListener('scroll', onScroll, { passive: true })
    return () => window.removeEventListener('scroll', onScroll)
  }, [])

  useEffect(() => {
    if (!open) {
      return
    }
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setOpen(false)
      }
    }
    document.documentElement.style.overflow = 'hidden'
    window.addEventListener('keydown', onKey)
    return () => {
      document.documentElement.style.overflow = ''
      window.removeEventListener('keydown', onKey)
    }
  }, [open])

  const clear = isHome && !scrolled
  const dark = open || clear
  const classes = [
    'site-header',
    clear && 'site-header--clear',
    open && 'site-header--open',
    hidden && !open && 'site-header--hidden',
  ]
    .filter(Boolean)
    .join(' ')

  const links = [
    { to: '/', label: t('nav.home'), end: true },
    { to: '/donate', label: t('nav.donate'), end: false },
    { to: '/manager', label: t('nav.manager'), end: false },
  ]

  return (
    <>
      <header className={classes}>
        <Link to="/" className="brand" onClick={() => setOpen(false)}>
          <img className="brand-logo" src={dark ? markLight : markDark} alt="" />
          <span>{t('brand.name')}</span>
        </Link>

        <nav className="site-nav" aria-label={t('nav.main')}>
          {links.map((link) => (
            <NavLink key={link.to} to={link.to} end={link.end}>
              {link.label}
            </NavLink>
          ))}
        </nav>

        <div className="site-header__actions">
          <LanguageSwitch tone={dark ? 'dark' : 'default'} />
          <button
            type="button"
            className="menu-toggle"
            aria-expanded={open}
            aria-controls="site-menu"
            onClick={() => setOpen((value) => !value)}
          >
            <span>{open ? t('nav.close') : t('nav.menu')}</span>
            <span className="menu-toggle__icon" aria-hidden="true" />
          </button>
        </div>
      </header>

      <div
        id="site-menu"
        className={open ? 'menu-overlay menu-overlay--open' : 'menu-overlay'}
        aria-hidden={!open}
        inert={!open}
      >
        <nav className="menu-overlay__nav" aria-label={t('nav.overlay')}>
          {links.map((link, index) => (
            <NavLink
              key={link.to}
              to={link.to}
              end={link.end}
              className="menu-link"
              style={{ '--i': index } as CSSProperties}
              onClick={() => setOpen(false)}
            >
              <span className="menu-link__index">[{formatNumber(index + 1, { minimumIntegerDigits: 2 })}]</span>
              <span>{link.label}</span>
            </NavLink>
          ))}
        </nav>
        <p className="menu-overlay__user">{user?.email ?? t('nav.guest')}</p>
      </div>
    </>
  )
}
