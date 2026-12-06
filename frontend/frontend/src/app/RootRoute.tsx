import type { ReactNode } from 'react'
import { useAuth } from '../features/auth/authContext'
import { HomeRedirect } from './HomeRedirect'

export function RootRoute({ home }: { home: ReactNode }) {
  const { isAuthenticated } = useAuth()
  return isAuthenticated ? <HomeRedirect /> : <>{home}</>
}
