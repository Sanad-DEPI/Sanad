import { AppRoles, type AppRole } from '../types/roles'

/** Main landing route for each role (see the product brief, section 3). */
export const roleLanding: Record<AppRole, string> = {
  [AppRoles.Donor]: '/dashboard',
  [AppRoles.Beneficiary]: '/beneficiary/cases',
  [AppRoles.DocumentReviewer]: '/reviewer/cases',
  [AppRoles.FieldOfficer]: '/field-officer/cases',
  [AppRoles.Manager]: '/manager',
  [AppRoles.PayoutAuditor]: '/payouts',
  [AppRoles.Treasurer]: '/payouts',
  [AppRoles.Auditor]: '/scoring-rules',
  [AppRoles.SuperAdmin]: '/admin/staff',
}

// A staff account has exactly one role; this order only matters for odd multi-role tokens.
const priority: AppRole[] = [
  AppRoles.SuperAdmin,
  AppRoles.Manager,
  AppRoles.Auditor,
  AppRoles.PayoutAuditor,
  AppRoles.Treasurer,
  AppRoles.DocumentReviewer,
  AppRoles.FieldOfficer,
  AppRoles.Beneficiary,
  AppRoles.Donor,
]

export const onboardingPath = '/onboarding/family'

export function primaryRole(roles: readonly string[]): AppRole | null {
  return priority.find((role) => roles.includes(role)) ?? null
}

/** Where a signed-in user lands after login or when opening a role-less URL. */
export function landingPathFor(roles: readonly string[], onboardingComplete: boolean | null): string {
  const role = primaryRole(roles)
  if (!role) return '/access-denied'
  if (role === AppRoles.Beneficiary && onboardingComplete === false) return onboardingPath
  return roleLanding[role]
}
