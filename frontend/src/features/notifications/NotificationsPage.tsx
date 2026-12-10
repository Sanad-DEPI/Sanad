import { useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { NOTIFICATIONS_CHANGED, notificationsPageSize } from '../../lib/notifications'
import { humanizeKey } from '../../lib/genericFields'
import { useAsync } from '../../lib/useAsync'
import { toApiError } from '../../services/errors'
import { listNotifications, markAllNotificationsRead, markNotificationRead } from '../../services/notificationService'
import { Pager } from '../staff/Pager'
import { NotificationPreferences } from './NotificationPreferences'
import { useUnreadCount } from './useUnreadCount'

/** Inbox for every signed-in role. The server scopes everything to the current user. */
export function NotificationsPage() {
  const { t, formatDate } = useTranslation()
  const [page, setPage] = useState(1)
  const [unreadOnly, setUnreadOnly] = useState(false)
  const state = useAsync(
    () => listNotifications({ take: notificationsPageSize, skip: (page - 1) * notificationsPageSize, unreadOnly }),
    [page, unreadOnly],
  )
  const unread = useUnreadCount(false)
  const [busyId, setBusyId] = useState<string | null>(null)
  const [busyAll, setBusyAll] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const busy = busyAll || busyId !== null

  async function run(action: () => Promise<unknown>, done: string | null) {
    setError(null)
    setNotice(null)
    try {
      await action()
      setNotice(done)
      window.dispatchEvent(new Event(NOTIFICATIONS_CHANGED))
      state.reload()
    } catch (reason) {
      setError(toApiError(reason).message || t('common.loadFailed'))
    }
  }

  async function markOne(id: string) {
    if (busy) return
    setBusyId(id)
    await run(() => markNotificationRead(id), null)
    setBusyId(null)
  }

  async function markAll() {
    if (busy) return
    setBusyAll(true)
    await run(() => markAllNotificationsRead(), t('notifications.allMarked'))
    setBusyAll(false)
  }

  function changeFilter(next: boolean) {
    setUnreadOnly(next)
    setPage(1)
  }

  return (
    <div className="page">
      <PageHeader
        title={t('notifications.title')}
        intro={t('notifications.intro')}
        actions={
          unread !== null && unread > 0 ? (
            <Button variant="secondary" onClick={markAll} disabled={busy}>{t('notifications.markAll')}</Button>
          ) : undefined
        }
      />

      {notice && <Alert variant="success">{notice}</Alert>}
      {error && <Alert variant="error">{error}</Alert>}

      <div className="card notifications-page__filters">
        <div className="filter-row" role="group" aria-label={t('notifications.filter')}>
          <Button size="sm" variant={unreadOnly ? 'secondary' : 'primary'} aria-pressed={!unreadOnly} onClick={() => changeFilter(false)}>{t('common.all')}</Button>
          <Button size="sm" variant={unreadOnly ? 'primary' : 'secondary'} aria-pressed={unreadOnly} onClick={() => changeFilter(true)}>{t('notifications.unreadOnly')}</Button>
        </div>
      </div>

      <DataState
        state={state}
        isEmpty={(list) => list.length === 0 && page === 1}
        emptyText={unreadOnly ? t('notifications.emptyUnread') : t('notifications.empty')}
      >
        {(list) => (
          <>
            {list.length === 0 && <p className="muted">{t('notifications.emptyPage')}</p>}
            <ul className="notification-list">
              {list.map((item) => (
                <li key={item.id} className={`notification-item${item.read === true ? '' : ' notification-item--unread'}`}>
                  <div className="notification-item__main">
                    <p className="notification-item__title">
                      {item.read !== true && <span className="notification-item__dot" aria-hidden="true" />}
                      {item.title ?? (item.type ? humanizeKey(item.type) : t('notifications.untitled'))}
                      {item.read !== true && <span className="sr-only"> ({t('notifications.unread')})</span>}
                    </p>
                    {item.body && <p className="notification-item__body">{item.body}</p>}
                    <p className="muted notification-item__meta">
                      {item.type && item.title ? `${humanizeKey(item.type)} · ` : ''}
                      {item.createdAtUtc ? formatDate(item.createdAtUtc, { dateStyle: 'medium', timeStyle: 'short' }) : ''}
                    </p>
                  </div>
                  {item.read !== true && (
                    <Button size="sm" variant="secondary" onClick={() => markOne(item.id)} disabled={busy}>
                      {t('notifications.markRead')}
                    </Button>
                  )}
                </li>
              ))}
            </ul>
          </>
        )}
      </DataState>

      <Pager page={page} hasMore={(state.data?.length ?? 0) >= notificationsPageSize} onPage={setPage} />

      <NotificationPreferences />
    </div>
  )
}
