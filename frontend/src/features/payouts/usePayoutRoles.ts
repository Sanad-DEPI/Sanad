import { useMemo } from 'react'
import type { PayoutRoles } from '../../lib/payout'
import { AppRoles } from '../../types/roles'
import { useAuth } from '../auth/authContext'

export function usePayoutRoles(): PayoutRoles {
  const { hasRole } = useAuth()
  const manager = hasRole(AppRoles.Manager)
  const auditor = hasRole(AppRoles.PayoutAuditor)
  const treasurer = hasRole(AppRoles.Treasurer)
  return useMemo(() => ({ manager, auditor, treasurer }), [manager, auditor, treasurer])
}
