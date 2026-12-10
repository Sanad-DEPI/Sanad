import type { ReactNode } from 'react'
import { Outlet } from 'react-router-dom'
import { useTranslation } from '../i18n/languageContext'
import { AppHeader } from './AppHeader'

export function AppLayout({ children }: { children?: ReactNode }) {
  const { t } = useTranslation()

  return (
    <div className="app-shell">
      <a className="skip-link" href="#main">{t('shell.skip')}</a>
      <AppHeader />
      <main className="app-main" id="main">
        {children ?? <Outlet />}
      </main>
    </div>
  )
}
