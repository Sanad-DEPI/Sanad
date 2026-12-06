import { Navigate } from 'react-router-dom'
import { AppRoles } from '../types/roles'
import { useAuth } from '../features/auth/authContext'

export function HomeRedirect() {
  const { user } = useAuth()
  if (!user) return <Navigate to="/login" replace />
  const roles = user.roles

  if (roles.includes(AppRoles.Beneficiary)) {
    return <Navigate to={user.isOnboardingComplete ? '/beneficiary/cases' : '/onboarding/family'} replace />
  }
  if (roles.includes(AppRoles.Manager)) return <Navigate to="/manager" replace />
  if (roles.includes(AppRoles.DocumentReviewer)) return <Navigate to="/reviewer/cases" replace />
  if (roles.includes(AppRoles.FieldOfficer)) return <Navigate to="/field-officer/cases" replace />
  return <Navigate to="/dashboard" replace />
}
