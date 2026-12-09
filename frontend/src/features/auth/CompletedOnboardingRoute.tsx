import { Navigate, Outlet } from 'react-router-dom'
import { onboardingPath } from '../../app/roleHome'
import { AppRoles } from '../../types/roles'
import { useAuth } from './authContext'

/** Beneficiaries must finish family onboarding before reaching family or case pages. */
export function CompletedOnboardingRoute() {
  const { hasRole, onboardingComplete } = useAuth()
  if (hasRole(AppRoles.Beneficiary) && onboardingComplete === false) {
    return <Navigate to={onboardingPath} replace />
  }
  return <Outlet />
}
