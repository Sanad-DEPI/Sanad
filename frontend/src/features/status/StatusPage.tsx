import { Link } from 'react-router-dom'
import { useTranslation } from '../../i18n/languageContext'
import { useAuth } from '../auth/authContext'
import { landingPathFor } from '../../app/roleHome'

type StatusKind = 'accessDenied' | 'notFound'

// Generic by design: neither page confirms whether a private record exists.
export function StatusPage({ kind }: { kind: StatusKind }) {
  const { t } = useTranslation()
  const { user, onboardingComplete } = useAuth()
  const target = user ? landingPathFor(user.roles, onboardingComplete) : '/'
  const label = user && target !== '/access-denied' ? t('nav.home') : t('status.backHome')

  return (
    <main className="container page" id="main">
      <h1 className="page-heading">{t(`status.${kind}.title`)}</h1>
      <p className="muted">{t(`status.${kind}.text`)}</p>
      <p>
        <Link className="button button--primary" to={target === '/access-denied' ? '/' : target}>
          {label}
        </Link>
      </p>
    </main>
  )
}
