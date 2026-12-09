import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { useTranslation } from '../../i18n/languageContext'
import { useAuth } from './authContext'

export function ProtectedRoute() {
  const { status } = useAuth()
  const { t } = useTranslation()
  const location = useLocation()

  if (status === 'loading') return <LoadingIndicator label={t('status.loading')} />
  if (status === 'anonymous') return <Navigate to="/login" replace state={{ from: location }} />
  return <Outlet />
}
