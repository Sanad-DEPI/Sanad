import type { ApiResponse } from '../types/api'
import type { NotificationRow } from '../types/reports'
import { api } from './api'

export async function listMyNotifications(unreadOnly = false): Promise<NotificationRow[]> {
  const { data } = await api.get<ApiResponse<NotificationRow[]>>('/notifications', {
    params: { unreadOnly, take: 50 },
  })
  if (!data.succeeded || !data.data) {
    throw new Error(data.message ?? 'تعذر تحميل الإشعارات.')
  }
  return data.data
}

export async function getUnreadCount(): Promise<number> {
  const { data } = await api.get<ApiResponse<number>>('/notifications/unread-count')
  return data.succeeded && typeof data.data === 'number' ? data.data : 0
}

export async function markNotificationRead(id: string): Promise<void> {
  await api.post(`/notifications/${id}/read`)
}

export async function markAllNotificationsRead(): Promise<void> {
  await api.post('/notifications/read-all')
}

export interface NotificationPreference {
  type: string
  emailEnabled: boolean
  inAppEnabled: boolean
}

export async function getNotificationPreferences(): Promise<NotificationPreference[]> {
  const { data } = await api.get<ApiResponse<NotificationPreference[]>>('/notifications/preferences')
  if (!data.succeeded || !data.data) {
    throw new Error(data.message ?? 'تعذر تحميل تفضيلات الإشعارات.')
  }
  return data.data
}

export async function updateNotificationPreferences(
  emailEnabled: Record<string, boolean>,
): Promise<NotificationPreference[]> {
  const { data } = await api.put<ApiResponse<NotificationPreference[]>>('/notifications/preferences', {
    preferences: Object.entries(emailEnabled).map(([type, enabled]) => ({ type, emailEnabled: enabled })),
  })
  if (!data.succeeded || !data.data) {
    throw new Error(data.message ?? 'تعذر حفظ تفضيلات الإشعارات.')
  }
  return data.data
}
