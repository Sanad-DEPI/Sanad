import { useCallback, useEffect, useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { Card } from '../../components/Card'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { getApiErrorMessage } from '../../services/errors'
import {
  getNotificationPreferences,
  getUnreadCount,
  listMyNotifications,
  markAllNotificationsRead,
  markNotificationRead,
  updateNotificationPreferences,
  type NotificationPreference,
} from '../../services/notificationService'
import type { NotificationRow } from '../../types/reports'

const statusLabels: Record<string, string> = {
  Queued: 'في الانتظار',
  Sent: 'أُرسل',
  Failed: 'فشل الإرسال',
}

const typeLabels: Record<string, string> = {
  DonationImpact: 'تأثير التبرع',
  PayoutImpact: 'تأثير الصرف',
  CaseStatus: 'حالة الطلب',
  SpecificNeedCovered: 'تغطية احتياج',
  MonthlyReminder: 'تذكير شهري',
}

export function NotificationsPage() {
  const [rows, setRows] = useState<NotificationRow[]>([])
  const [unread, setUnread] = useState(0)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')
  const [actionError, setActionError] = useState('')
  const [busy, setBusy] = useState(false)
  const [preferences, setPreferences] = useState<NotificationPreference[]>([])
  const [preferenceError, setPreferenceError] = useState('')
  const [savingPreferences, setSavingPreferences] = useState(false)

  const load = useCallback(() => {
    setIsLoading(true)
    setError('')
    Promise.all([listMyNotifications(), getUnreadCount()])
      .then(([notifications, count]) => {
        setRows(notifications)
        setUnread(count)
      })
      .catch((reason: unknown) => setError(getApiErrorMessage(reason, 'تعذر تحميل الإشعارات.')))
      .finally(() => setIsLoading(false))
  }, [])

  useEffect(() => {
    load()
    getNotificationPreferences()
      .then(setPreferences)
      .catch(() => setPreferences([]))
  }, [load])

  async function toggleEmail(type: string, enabled: boolean) {
    const next = preferences.map((item) => (item.type === type ? { ...item, emailEnabled: enabled } : item))
    setPreferences(next)
    setPreferenceError('')
    setSavingPreferences(true)
    try {
      const saved = await updateNotificationPreferences(
        Object.fromEntries(next.map((item) => [item.type, item.emailEnabled])),
      )
      setPreferences(saved)
    } catch (reason: unknown) {
      setPreferenceError(getApiErrorMessage(reason, 'تعذر حفظ تفضيلات الإشعارات.'))
      setPreferences(preferences)
    } finally {
      setSavingPreferences(false)
    }
  }

  async function markRead(id: string) {
    setBusy(true)
    setActionError('')
    try {
      await markNotificationRead(id)
      setRows((current) => current.map((row) => (row.id === id ? { ...row, isRead: true } : row)))
      setUnread((current) => Math.max(0, current - 1))
    } catch (reason: unknown) {
      setActionError(getApiErrorMessage(reason, 'تعذر تحديث حالة الإشعار.'))
    } finally {
      setBusy(false)
    }
  }

  async function markAll() {
    setBusy(true)
    setActionError('')
    try {
      await markAllNotificationsRead()
      setRows((current) => current.map((row) => ({ ...row, isRead: true })))
      setUnread(0)
    } catch (reason: unknown) {
      setActionError(getApiErrorMessage(reason, 'تعذر تحديث الإشعارات.'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="page" dir="rtl" lang="ar">
      <div className="page-heading">
        <h1>الإشعارات</h1>
        <p className="muted">غير المقروء: {unread}</p>
      </div>

      <Card title="صندوق الإشعارات">
        {actionError && <Alert variant="error">{actionError}</Alert>}
        {isLoading ? (
          <LoadingIndicator label="جارٍ التحميل…" />
        ) : error ? (
          <>
            <Alert variant="error">{error}</Alert>
            <Button variant="ghost" size="sm" onClick={load}>
              إعادة المحاولة
            </Button>
          </>
        ) : rows.length === 0 ? (
          <Alert variant="info">لا توجد إشعارات.</Alert>
        ) : (
          <>
            <Button variant="ghost" size="sm" disabled={busy || unread === 0} onClick={() => void markAll()}>
              تحديد الكل كمقروء
            </Button>
            <ul className="notifications-list">
              {rows.map((row) => (
                <li key={row.id} className={row.isRead ? 'notification notification--read' : 'notification'}>
                  <strong dir="auto">{row.subject}</strong>
                  <p dir="auto">{row.body}</p>
                  <small>
                    {statusLabels[row.status] ?? row.status} · <bdi>{row.channel}</bdi> ·{' '}
                    {new Date(row.createdAt).toLocaleString('ar-EG')}
                  </small>
                  {row.failureReason && <p className="muted">سبب الفشل: {row.failureReason}</p>}
                  {!row.isRead && (
                    <Button size="sm" disabled={busy} onClick={() => void markRead(row.id)}>
                      تحديد كمقروء
                    </Button>
                  )}
                </li>
              ))}
            </ul>
          </>
        )}
      </Card>

      <Card title="تفضيلات البريد الإلكتروني">
        <p className="muted">
          يمكنك إيقاف رسائل البريد لنوع معين. تبقى الإشعارات داخل التطبيق دائمًا، وتبقى إيصالات الدفع
          ضرورية.
        </p>
        {preferenceError && <Alert variant="error">{preferenceError}</Alert>}
        {preferences.length === 0 ? (
          <LoadingIndicator label="جارٍ تحميل التفضيلات…" />
        ) : (
          <ul className="stack">
            {preferences.map((preference) => (
              <li key={preference.type}>
                <label>
                  <input
                    type="checkbox"
                    checked={preference.emailEnabled}
                    disabled={savingPreferences}
                    onChange={(event) => void toggleEmail(preference.type, event.target.checked)}
                  />{' '}
                  {typeLabels[preference.type] ?? preference.type}
                </label>
              </li>
            ))}
          </ul>
        )}
      </Card>
    </section>
  )
}
