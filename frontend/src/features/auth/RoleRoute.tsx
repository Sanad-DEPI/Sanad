import type { ReactNode } from 'react'
import { Navigate, Outlet } from 'react-router-dom'
import type { AppRole } from '../../types/roles'
import { useAuth } from './authContext'

/** Route guard for UX only; the backend remains the authorization boundary. */
export function RoleRoute({ roles, children }: { roles: AppRole[]; children?: ReactNode }) {
  const { hasRole } = useAuth()
  if (!roles.some((role) => hasRole(role))) return <Navigate to="/access-denied" replace />
  return <>{children ?? <Outlet />}</>
}
