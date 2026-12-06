import { Navigate } from 'react-router-dom'
import { useAuth } from '../features/auth/authContext'
import { AppRoles } from '../types/roles'

export function HomeRedirect() {
  const { user } = useAuth()

  if (!user) {
    return <Navigate to="/login" replace />
  }

  if (user.roles.includes(AppRoles.Manager)) {
    return <Navigate to="/manager" replace />
  }

  if (user.roles.includes(AppRoles.Donor)) {
    return <Navigate to="/dashboard" replace />
  }

  return <Navigate to="/access-denied" replace />
}
