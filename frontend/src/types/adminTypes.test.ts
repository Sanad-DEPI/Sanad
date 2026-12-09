import { describe, expect, it } from 'vitest'
import { normalizeAuditEntry } from './audit'
import { normalizeStaffAccount } from './staffAdmin'

describe('normalizeAuditEntry', () => {
  it('reads the common fields and keeps a string details value as returned', () => {
    const entry = normalizeAuditEntry({
      id: 7, occurredAtUtc: '2026-12-09T10:00:00Z', action: 'PayoutAuthorized', entityName: 'Payout', entityId: 'p1',
      actorEmail: 'm@sanad.test', details: '{"amount":1200}',
    })
    expect(entry).toMatchObject({ id: '7', action: 'PayoutAuthorized', entityName: 'Payout', entityId: 'p1', actor: 'm@sanad.test', details: '{"amount":1200}' })
    expect(entry.extra).toEqual([])
  })

  it('pretty-prints an object details value and tolerates other date names', () => {
    const entry = normalizeAuditEntry({ createdAtUtc: '2026-12-09T10:00:00Z', details: { amount: 1 } })
    expect(entry.occurredAtUtc).toBe('2026-12-09T10:00:00Z')
    expect(entry.details).toBe('{\n  "amount": 1\n}')
  })

  it('keeps unknown scalar fields but drops identity-like ones', () => {
    const entry = normalizeAuditEntry({ action: 'X', correlationId: 'abc-1', familyName: 'Hidden', nationalId: '123' })
    expect(entry.extra).toEqual([{ key: 'correlationId', value: 'abc-1' }])
  })

  it('survives a non-object row', () => {
    expect(normalizeAuditEntry(null)).toMatchObject({ id: null, details: null, extra: [] })
  })
})

describe('normalizeStaffAccount', () => {
  it('reads a single role string', () => {
    expect(normalizeStaffAccount({ id: 'u1', email: 'a@b.co', role: 'Treasurer', isActive: true })).toEqual({
      id: 'u1', email: 'a@b.co', role: 'Treasurer', roles: ['Treasurer'], isActive: true,
    })
  })

  it('reads a roles array, userId and an active flag by another name', () => {
    expect(normalizeStaffAccount({ userId: 'u2', email: 'c@d.co', roles: ['Auditor'], active: false })).toMatchObject({
      id: 'u2', role: 'Auditor', roles: ['Auditor'], isActive: false,
    })
  })

  it('leaves isActive null when no flag is recognizable', () => {
    expect(normalizeStaffAccount({ id: 'u3' }).isActive).toBeNull()
  })
})
