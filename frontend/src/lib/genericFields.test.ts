import { describe, expect, it } from 'vitest'
import { humanizeKey, listOfRecords, looksLikeDate, scalarFields } from './genericFields'

describe('generic fields', () => {
  it('keeps only scalar fields, in order, and skips empty values and skipped keys', () => {
    const fields = scalarFields({ id: 'f1', region: 'Giza', memberCount: 4, isActive: true, note: '', members: [{ a: 1 }], extra: null }, ['id'])
    expect(fields).toEqual([
      { key: 'region', value: 'Giza' },
      { key: 'memberCount', value: 4 },
      { key: 'isActive', value: true },
    ])
  })

  it('returns nothing for a response that is not an object', () => {
    expect(scalarFields(null)).toEqual([])
    expect(scalarFields([1, 2])).toEqual([])
  })

  it('does not invent identity fields that the API did not send', () => {
    const keys = scalarFields({ id: 'f1', memberCount: 3 }).map((field) => field.key)
    expect(keys).not.toContain('headFullName')
    expect(keys).not.toContain('nationalId')
  })

  it('turns camelCase and snake_case names into readable labels', () => {
    expect(humanizeKey('memberCount')).toBe('Member count')
    expect(humanizeKey('created_at_utc')).toBe('Created at utc')
  })

  it('recognises ISO dates only', () => {
    expect(looksLikeDate('2026-12-01T10:00:00Z')).toBe(true)
    expect(looksLikeDate('2026-12-01')).toBe(true)
    expect(looksLikeDate('Cairo')).toBe(false)
    expect(looksLikeDate(5)).toBe(false)
  })

  it('reduces list items to their scalar fields', () => {
    const rows = listOfRecords({ members: [{ relationship: 'Son', tags: ['x'] }, { relationship: 'Daughter' }] }, ['members'])
    expect(rows).toEqual([[{ key: 'relationship', value: 'Son' }], [{ key: 'relationship', value: 'Daughter' }]])
    expect(listOfRecords({}, ['members'])).toEqual([])
  })
})
