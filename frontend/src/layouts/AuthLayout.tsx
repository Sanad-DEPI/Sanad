import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { LanguageSwitch } from '../components/LanguageSwitch'
import { useTranslation } from '../i18n/languageContext'

export function AuthLayout({ title, intro, children, wide = false }: { title: string; intro?: string; children: ReactNode; wide?: boolean }) {
  const { t } = useTranslation()
  return (
    <div className="auth-page">
      <header className="auth-page__bar">
        <Link to="/" aria-label={t('brand.name')}>
          <img className="auth-page__logo" src="/brand/sanad-logo.png" alt={t('brand.name')} />
        </Link>
        <LanguageSwitch />
      </header>
      <main className="auth-page__main" id="main">
        <section className={`card auth-card${wide ? ' auth-card--wide' : ''}`}>
          <h1 className="card__title">{title}</h1>
          {intro && <p className="muted">{intro}</p>}
          {children}
        </section>
      </main>
    </div>
  )
}
