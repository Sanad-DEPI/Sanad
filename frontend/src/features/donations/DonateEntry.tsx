import { Navigate, useLocation } from 'react-router-dom'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { AppRoles } from '../../types/roles'
import { useTranslation } from '../../i18n/languageContext'
import { AppLayout } from '../../layouts/AppLayout'
import { useAuth } from '../auth/authContext'
import { DonatePage } from './DonatePage'

/** /donate: visitors are sent to guest giving, donors get the full form, other roles are denied. */
export function DonateEntry() {
  const { status, hasRole } = useAuth()
  const { t } = useTranslation()
  const location = useLocation()

  if (status === 'loading') return <LoadingIndicator label={t('status.loading')} />
  if (status === 'anonymous') return <Navigate to={`/donate/guest${location.search}`} replace />
  if (!hasRole(AppRoles.Donor)) return <Navigate to="/access-denied" replace />
  return (
    <AppLayout>
      <DonatePage />
    </AppLayout>
  )
}
