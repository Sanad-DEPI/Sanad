import { describe, expect, it } from 'vitest'
import { auditPageSize, buildAuditQuery, filtersAreEmpty, hasInvalidRange, noAuditFilters } from './auditFilters'

describe('buildAuditQuery', () => {
  it('sends only take and skip when no filter is set', () => {
    expect(buildAuditQuery(noAuditFilters, 1)).toEqual({ take: auditPageSize, skip: 0 })
  })

  it('computes skip from the page and trims text filters', () => {
    const query = buildAuditQuery({ ...noAuditFilters, entityName: '  Payout ', action: 'Authorize' }, 3)
    expect(query).toEqual({ entityName: 'Payout', action: 'Authorize', take: auditPageSize, skip: auditPageSize * 2 })
  })

  it('reads the date range as whole UTC days', () => {
    const query = buildAuditQuery({ ...noAuditFilters, fromDate: '2026-12-01', toDate: '2026-12-09' }, 1)
    expect(query.fromUtc).toBe('2026-12-01T00:00:00Z')
    expect(query.toUtc).toBe('2026-12-09T23:59:59.999Z')
  })

  it('never goes below page 1', () => {
    expect(buildAuditQuery(noAuditFilters, 0).skip).toBe(0)
  })
})

describe('audit filter helpers', () => {
  it('detects an end date before the start date', () => {
    expect(hasInvalidRange({ ...noAuditFilters, fromDate: '2026-12-09', toDate: '2026-12-01' })).toBe(true)
    expect(hasInvalidRange({ ...noAuditFilters, fromDate: '2026-12-01', toDate: '2026-12-01' })).toBe(false)
    expect(hasInvalidRange({ ...noAuditFilters, toDate: '2026-12-01' })).toBe(false)
  })

  it('knows when every filter is empty', () => {
    expect(filtersAreEmpty(noAuditFilters)).toBe(true)
    expect(filtersAreEmpty({ ...noAuditFilters, entityId: ' ' })).toBe(true)
    expect(filtersAreEmpty({ ...noAuditFilters, entityId: 'x' })).toBe(false)
  })
})
