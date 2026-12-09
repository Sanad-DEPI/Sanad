import { asRecord, str } from '../lib/dto'
import { scalarFields, type FieldEntry } from '../lib/genericFields'
import { isIdentityKey } from '../lib/payout'

// AuditLogDto is not in the upload (the controller only names it). Field names are guesses read
// tolerantly here and nowhere else. The log is append-only and shown exactly as returned.

export interface AuditEntry {
  id: string | null
  occurredAtUtc: string | null
  action: string | null
  entityName: string | null
  entityId: string | null
  actor: string | null
  /** The details field as returned: a string is kept as is, an object is pretty-printed JSON. */
  details: string | null
  /** Other scalar fields of the row, so a wrongly guessed name still shows something. Identity-like names are dropped. */
  extra: FieldEntry[]
}

const dateNames = ['occurredAtUtc', 'createdAtUtc', 'timestampUtc', 'timestamp', 'createdAt', 'occurredAt']
const actorNames = ['actorEmail', 'actorUserId', 'actor', 'userEmail', 'userId', 'performedBy', 'actorId']
const detailNames = ['details', 'detailsJson', 'detail']
const used = ['id', 'action', 'entityName', 'entityId', ...dateNames, ...actorNames, ...detailNames]

function detailsText(record: Record<string, unknown>): string | null {
  for (const name of detailNames) {
    const value = record[name]
    if (typeof value === 'string' && value) return value
    if (value && typeof value === 'object') return JSON.stringify(value, null, 2)
  }
  return null
}

export function normalizeAuditEntry(raw: unknown): AuditEntry {
  const r = asRecord(raw)
  return {
    id: r.id === undefined || r.id === null ? null : String(r.id),
    occurredAtUtc: str(r, dateNames),
    action: str(r, ['action']),
    entityName: str(r, ['entityName']),
    entityId: str(r, ['entityId']),
    actor: str(r, actorNames),
    details: detailsText(r),
    extra: scalarFields(raw, used).filter((field) => !isIdentityKey(field.key)),
  }
}
