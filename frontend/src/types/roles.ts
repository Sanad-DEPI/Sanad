// Role names must match the backend AppRoles constants exactly.
export const AppRoles = {
  Beneficiary: 'Beneficiary',
  Donor: 'Donor',
  SuperAdmin: 'SuperAdmin',
  Manager: 'Manager',
  DocumentReviewer: 'DocumentReviewer',
  FieldOfficer: 'FieldOfficer',
  PayoutAuditor: 'PayoutAuditor',
  Treasurer: 'Treasurer',
  Auditor: 'Auditor',
} as const

export type AppRole = (typeof AppRoles)[keyof typeof AppRoles]

export const allRoles: AppRole[] = Object.values(AppRoles)
