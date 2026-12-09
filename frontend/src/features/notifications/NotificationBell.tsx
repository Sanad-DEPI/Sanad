import { NavLink } from 'react-router-dom'
import { useTranslation } from '../../i18n/languageContext'
import { badgeValue } from '../../lib/notifications'
import { useUnreadCount } from './useUnreadCount'

/** Bell in the header: a link to the inbox with the unread count. The count is polled modestly. */
export function NotificationBell() {
  const { t, formatNumber } = useTranslation()
  const badge = badgeValue(useUnreadCount())
  const label = badge
    ? t('notifications.bell.withCount', { count: badge.overflow ? `${formatNumber(badge.value)}+` : badge.value })
    : t('notifications.bell.label')

  return (
    <NavLink to="/notifications" className="notification-bell" aria-label={label} title={label}>
      <svg className="notification-bell__icon" viewBox="0 0 24 24" aria-hidden="true" focusable="false">
        <path
          fill="currentColor"
          d="M12 22c1.1 0 2-.9 2-2h-4c0 1.1.89 2 2 2zm6-6v-5c0-3.07-1.64-5.64-4.5-6.32V4c0-.83-.67-1.5-1.5-1.5s-1.5.67-1.5 1.5v.68C7.63 5.36 6 7.92 6 11v5l-2 2v1h16v-1l-2-2z"
        />
      </svg>
      {badge && (
        <span className="notification-bell__badge" aria-hidden="true">
          {formatNumber(badge.value)}
          {badge.overflow ? '+' : ''}
        </span>
      )}
    </NavLink>
  )
}
