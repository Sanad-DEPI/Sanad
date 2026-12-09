export interface AuditFilters {
  entityName: string
  entityId: string
  action: string
  /** yyyy-mm-dd from a date input, read as a UTC day. */
  fromDate: string
  toDate: string
}

export const noAuditFilters: AuditFilters = { entityName: '', entityId: '', action: '', fromDate: '', toDate: '' }

export const auditPageSize = 25

export interface AuditQuery {
  entityName?: string
  entityId?: string
  action?: string
  fromUtc?: string
  toUtc?: string
  take: number
  skip: number
}

/** True when both dates are set and the end is before the start. */
export const hasInvalidRange = (filters: AuditFilters) =>
  Boolean(filters.fromDate && filters.toDate && filters.toDate < filters.fromDate)

/** Builds the query string values: empty filters are left out; the day range covers whole UTC days. */
export function buildAuditQuery(filters: AuditFilters, page: number, size = auditPageSize): AuditQuery {
  const query: AuditQuery = { take: size, skip: (Math.max(1, page) - 1) * size }
  const entityName = filters.entityName.trim()
  const entityId = filters.entityId.trim()
  const action = filters.action.trim()
  if (entityName) query.entityName = entityName
  if (entityId) query.entityId = entityId
  if (action) query.action = action
  if (filters.fromDate) query.fromUtc = `${filters.fromDate}T00:00:00Z`
  if (filters.toDate) query.toUtc = `${filters.toDate}T23:59:59.999Z`
  return query
}

export const filtersAreEmpty = (filters: AuditFilters) =>
  Object.values(filters).every((value) => value.trim() === '')
