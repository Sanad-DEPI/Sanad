import type { AuditQuery } from '../lib/auditFilters'
import { normalizeAuditEntry, type AuditEntry } from '../types/audit'
import { http } from './api'

/** GET /admin/audit-logs (Manager and Auditor, read-only; the controller has no write endpoint). */
export async function listAuditLogs(query: AuditQuery): Promise<AuditEntry[]> {
  const list = await http.get<unknown[]>('/admin/audit-logs', query)
  return list.map(normalizeAuditEntry)
}
