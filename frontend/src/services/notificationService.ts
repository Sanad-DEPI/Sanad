import { asRecord, num, str } from '../lib/dto'
import { http } from './api'

// NotificationOutboxDto / NotificationPreferenceDto / UpdateNotificationPreferencesRequest are not in the
// upload, so every field name below is a guess read tolerantly. If the backend differs, fix it here only.

export interface AppNotification {
  id: string
  title: string | null
  body: string | null
  createdAtUtc: string | null
  read: boolean | null
  /** Notification type or event name, when the backend returns one. */
  type: string | null
}

export interface NotificationPreference {
  type: string
  /** Email on/off for this type. In-app notifications are always kept (controller comment). */
  emailEnabled: boolean
}

function normalize(raw: unknown): AppNotification {
  const r = asRecord(raw)
  const readAt = r.readAtUtc !== undefined ? r.readAtUtc : r.readAt
  return {
    id: String(r.id ?? ''),
    title: str(r, ['title', 'subject']),
    body: str(r, ['body', 'message', 'content']),
    createdAtUtc: str(r, ['createdAtUtc', 'createdAt']),
    read: typeof r.isRead === 'boolean' ? r.isRead : readAt !== undefined ? Boolean(readAt) : null,
    type: str(r, ['type', 'notificationType', 'eventType']),
  }
}

export interface NotificationQuery {
  take?: number
  skip?: number
  unreadOnly?: boolean
  status?: string
}

/** GET /notifications?status=&unreadOnly=&take=&skip= (scoped to the signed-in user by the server). */
export async function listNotifications(params: NotificationQuery = {}) {
  const query: NotificationQuery = { ...params }
  if (!query.unreadOnly) delete query.unreadOnly
  if (!query.status) delete query.status
  const list = await http.get<unknown[]>('/notifications', query)
  return list.map(normalize)
}

/** GET /notifications/unread-count returns a bare integer (ApiResponse<int>); an object with a count is also accepted. */
export function parseUnreadCount(raw: unknown): number {
  if (typeof raw === 'number' && Number.isFinite(raw)) return Math.max(0, Math.trunc(raw))
  if (typeof raw === 'string' && raw.trim() && Number.isFinite(Number(raw))) return Math.max(0, Math.trunc(Number(raw)))
  const found = num(asRecord(raw), ['count', 'unreadCount', 'unread'])
  return found === null ? 0 : Math.max(0, Math.trunc(found))
}

export async function getUnreadCount(): Promise<number> {
  return parseUnreadCount(await http.get<unknown>('/notifications/unread-count'))
}

/** POST /notifications/{id}/read. A missing or not-owned notification is a 404 with the same message. */
export function markNotificationRead(id: string) {
  return http.post<unknown>(`/notifications/${id}/read`)
}

/** POST /notifications/read-all. Returns { markedRead } (a count). */
export async function markAllNotificationsRead(): Promise<number | null> {
  const result = await http.post<unknown>('/notifications/read-all')
  return num(asRecord(result), ['markedRead', 'count'])
}

const enabledNames = ['emailEnabled', 'isEmailEnabled', 'emailOptIn', 'isEnabled', 'enabled']

function normalizePreference(raw: unknown): NotificationPreference | null {
  const r = asRecord(raw)
  const type = str(r, ['type', 'notificationType', 'eventType', 'name'])
  if (!type) return null
  const flag = enabledNames.map((name) => r[name]).find((value) => typeof value === 'boolean')
  // The controller says a type with no saved row is enabled.
  return { type, emailEnabled: typeof flag === 'boolean' ? flag : true }
}

const toPreferences = (list: unknown[]) =>
  list.map(normalizePreference).filter((item): item is NotificationPreference => item !== null)

export async function getNotificationPreferences(): Promise<NotificationPreference[]> {
  return toPreferences(await http.get<unknown[]>('/notifications/preferences'))
}

/** PUT /notifications/preferences. UNVERIFIED body: { preferences: [{ type, emailEnabled }] }. */
export async function updateNotificationPreferences(items: NotificationPreference[]): Promise<NotificationPreference[]> {
  const body = { preferences: items.map((item) => ({ type: item.type, emailEnabled: item.emailEnabled })) }
  return toPreferences(await http.put<unknown[]>('/notifications/preferences', body))
}
