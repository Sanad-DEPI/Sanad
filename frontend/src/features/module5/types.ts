// View models for the screens only. They are not an approved API contract.
export type NotificationStatus = 'Queued' | 'Sent' | 'Failed'

export interface NotificationRow {
  id: string
  type: string
  channel: string
  subject: string
  status: NotificationStatus
  createdAt: string
}

export interface ReportRow {
  id: string
  reportType: string
  periodStart: string
  periodEnd: string
  createdAt: string
}

// OldValue/NewValue are left out on purpose: who may see them is unresolved.
export interface AuditRow {
  id: string
  action: string
  entityName: string
  entityId: string
  at: string
}

export interface AuditFilter {
  entityName?: string
  entityId?: string
}

/**
 * Data access used by the screens. No implementation ships because no endpoint is approved.
 * Implement it with the shared `api` client so the 401 handling applies.
 */
export interface Module5Gateway {
  listNotifications: () => Promise<NotificationRow[]>
  listReports: () => Promise<ReportRow[]>
  softDeleteReport?: (id: string) => Promise<void>
  listAuditLogs: (filter: AuditFilter) => Promise<AuditRow[]>
}
