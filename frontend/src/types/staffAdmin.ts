import { asRecord, str } from '../lib/dto'

// StaffAccountDto is not in the upload. Names are guessed and read tolerantly here only.

export interface StaffAccount {
  id: string
  email: string | null
  /** A staff account has exactly one role; if the server ever returns several, all are kept in `roles`. */
  role: string | null
  roles: string[]
  /** null when the response has no recognizable active flag. */
  isActive: boolean | null
}

export function normalizeStaffAccount(raw: unknown): StaffAccount {
  const r = asRecord(raw)
  const fromList = Array.isArray(r.roles) ? r.roles.filter((item): item is string => typeof item === 'string') : []
  const single = str(r, ['role', 'roleName'])
  const roles = fromList.length > 0 ? fromList : single ? [single] : []
  const flag = [r.isActive, r.active].find((value) => typeof value === 'boolean')
  return {
    id: String(r.id ?? r.userId ?? ''),
    email: str(r, ['email', 'userName']),
    role: roles[0] ?? null,
    roles,
    isActive: typeof flag === 'boolean' ? flag : null,
  }
}
