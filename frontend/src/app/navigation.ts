import type { TranslationKey } from '../i18n/translations/types'
import { AppRoles, type AppRole } from '../types/roles'

export interface NavItem {
  to: string
  labelKey: TranslationKey
}

const notifications: NavItem = { to: '/notifications', labelKey: 'shell.nav.notifications' }

/** Role-aware main navigation. Hiding a link never replaces the route guard or backend check. */
export const navByRole: Record<AppRole, NavItem[]> = {
  [AppRoles.Donor]: [
    { to: '/dashboard', labelKey: 'shell.nav.dashboard' },
    { to: '/donate', labelKey: 'shell.nav.donate' },
    { to: '/donor/donations', labelKey: 'shell.nav.myDonations' },
    notifications,
  ],
  [AppRoles.Beneficiary]: [
    { to: '/beneficiary/cases', labelKey: 'shell.nav.myCases' },
    { to: '/beneficiary/family', labelKey: 'shell.nav.family' },
    notifications,
  ],
  [AppRoles.DocumentReviewer]: [
    { to: '/reviewer/cases', labelKey: 'shell.nav.reviewerCases' },
    { to: '/reviewer/families', labelKey: 'shell.nav.reviewerFamilies' },
    notifications,
  ],
  [AppRoles.FieldOfficer]: [{ to: '/field-officer/cases', labelKey: 'shell.nav.fieldCases' }, notifications],
  [AppRoles.Manager]: [
    { to: '/manager', labelKey: 'shell.nav.overview' },
    { to: '/manager/families', labelKey: 'shell.nav.managerFamilies' },
    { to: '/manager/cases', labelKey: 'shell.nav.managerCases' },
    { to: '/scoring-rules', labelKey: 'shell.nav.scoringRules' },
    { to: '/manager/allocations', labelKey: 'shell.nav.allocations' },
    { to: '/manager/needs', labelKey: 'shell.nav.needs' },
    { to: '/payouts', labelKey: 'shell.nav.payouts' },
    { to: '/donations', labelKey: 'shell.nav.donations' },
    { to: '/audit-logs', labelKey: 'shell.nav.auditLogs' },
    notifications,
  ],
  [AppRoles.PayoutAuditor]: [{ to: '/payouts', labelKey: 'shell.nav.payouts' }, notifications],
  [AppRoles.Treasurer]: [
    { to: '/payouts', labelKey: 'shell.nav.payouts' },
    { to: '/treasurer/purchases', labelKey: 'shell.nav.purchases' },
    { to: '/donations', labelKey: 'shell.nav.donations' },
    notifications,
  ],
  [AppRoles.Auditor]: [
    { to: '/scoring-rules', labelKey: 'shell.nav.scoringRules' },
    { to: '/audit-logs', labelKey: 'shell.nav.auditLogs' },
    notifications,
  ],
  [AppRoles.SuperAdmin]: [{ to: '/admin/staff', labelKey: 'shell.nav.staff' }, notifications],
}
