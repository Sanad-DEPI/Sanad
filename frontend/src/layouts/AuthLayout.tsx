import type { ReactNode } from 'react'
import { SiteHeader } from '../features/home/SiteHeader'

export function AuthLayout({ title, intro, children, wide = false }: { title: string; intro?: string; children: ReactNode; wide?: boolean }) {
  return (
    <div className="auth-page">
      <SiteHeader variant="page" />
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
