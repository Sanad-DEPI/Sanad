export type Module5Section = 'notifications' | 'reports' | 'auditLogs' | 'deleteReport'

export type Module5Access = Record<Module5Section, readonly string[]>

/**
 * Deny by default: no role is approved for any section yet. Add a role only after written
 * approval, together with the matching backend policy. The backend stays authoritative.
 */
export const APPROVED_ACCESS: Module5Access = {
  notifications: [],
  reports: [],
  auditLogs: [],
  deleteReport: [],
}
