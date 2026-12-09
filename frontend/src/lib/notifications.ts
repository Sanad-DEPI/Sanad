/** Modest polling for the bell: once a minute, and only while the tab is visible. */
export const unreadPollMs = 60_000

/** Fired after the inbox changes (mark read) so the bell refreshes without waiting for the next poll. */
export const NOTIFICATIONS_CHANGED = 'sanad:notifications-changed'

export const notificationsPageSize = 20

export const maxBadgeCount = 99

/** The number shown in the bell badge; null hides the badge. */
export function badgeValue(count: number | null): { value: number; overflow: boolean } | null {
  if (count === null || count <= 0) return null
  return count > maxBadgeCount ? { value: maxBadgeCount, overflow: true } : { value: count, overflow: false }
}
