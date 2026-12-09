import { useEffect, useState } from 'react'
import { NOTIFICATIONS_CHANGED, unreadPollMs } from '../../lib/notifications'
import { getUnreadCount } from '../../services/notificationService'

/**
 * Unread notification count. With `poll`, it refreshes every minute while the tab is visible, stops when
 * the tab is hidden and refreshes once when it becomes visible again. A failed request keeps the last
 * count and shows nothing, because a bell must never raise an error banner.
 */
export function useUnreadCount(poll = true): number | null {
  const [count, setCount] = useState<number | null>(null)

  useEffect(() => {
    let cancelled = false
    let timer: number | undefined

    const load = () => {
      getUnreadCount()
        .then((value) => {
          if (!cancelled) setCount(value)
        })
        .catch(() => {})
    }
    const stop = () => {
      if (timer !== undefined) window.clearInterval(timer)
      timer = undefined
    }
    const start = () => {
      if (poll && timer === undefined) timer = window.setInterval(load, unreadPollMs)
    }
    const onVisibility = () => {
      if (document.visibilityState === 'hidden') {
        stop()
      } else {
        load()
        start()
      }
    }

    if (document.visibilityState !== 'hidden') {
      load()
      start()
    }
    document.addEventListener('visibilitychange', onVisibility)
    window.addEventListener(NOTIFICATIONS_CHANGED, load)
    return () => {
      cancelled = true
      stop()
      document.removeEventListener('visibilitychange', onVisibility)
      window.removeEventListener(NOTIFICATIONS_CHANGED, load)
    }
  }, [poll])

  return count
}
