import { useEffect, useState, type CSSProperties } from 'react'
import { Outlet, useLocation } from 'react-router-dom'
import { IntroCurtain } from '../components/IntroCurtain'
import { SiteHeader } from '../components/SiteHeader'
import { useTranslation } from '../i18n/languageContext'

const introKey = 'sanad.intro'

function shouldPlayIntro(pathname: string): boolean {
  if (pathname !== '/') {
    return false
  }
  if (typeof window.matchMedia === 'function' && window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
    return false
  }
  try {
    return window.sessionStorage.getItem(introKey) === null
  } catch {
    return false
  }
}

export function AppLayout() {
  const { t } = useTranslation()
  const { pathname } = useLocation()
  const [playIntro] = useState(() => shouldPlayIntro(pathname))
  const [introDone, setIntroDone] = useState(!playIntro)
  const mainClass = pathname === '/' ? 'app-main app-main--full' : 'app-main'
  const style = { '--intro-delay': playIntro ? '1.15s' : '0s' } as CSSProperties

  useEffect(() => {
    if (!playIntro) {
      return
    }
    try {
      window.sessionStorage.setItem(introKey, '1')
    } catch {
      return
    }
  }, [playIntro])

  return (
    <div className="app-shell" style={style}>
      {!introDone && <IntroCurtain onDone={() => setIntroDone(true)} />}
      <SiteHeader />

      <main className={mainClass}>
        <Outlet />
      </main>

      <footer className="app-footer">
        <div className="container app-footer__inner">
          <div className="brand">
            <span className="brand-mark">{t('brand.mark')}</span>
            <span>{t('brand.name')}</span>
          </div>
          <span className="muted">{t('brand.tagline')}</span>
        </div>
      </footer>
    </div>
  )
}
