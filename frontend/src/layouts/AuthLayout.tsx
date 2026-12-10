import type { ReactNode } from 'react'
import { AppHeader } from './AppHeader'

export function AuthLayout({ title, intro, children, wide = false }: { title: string; intro?: string; children: ReactNode; wide?: boolean }) {
  return (
    <div className="auth-page">
      <AppHeader />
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
