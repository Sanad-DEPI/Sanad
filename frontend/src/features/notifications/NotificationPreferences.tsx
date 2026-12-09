import { useEffect, useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { Card } from '../../components/Card'
import { DataState } from '../../components/DataState'
import { useTranslation } from '../../i18n/languageContext'
import { humanizeKey } from '../../lib/genericFields'
import { useAsync } from '../../lib/useAsync'
import { toApiError } from '../../services/errors'
import { getNotificationPreferences, updateNotificationPreferences, type NotificationPreference } from '../../services/notificationService'

/** Email preference per notification type. In-app notifications are always kept by the server. */
export function NotificationPreferences() {
  const { t } = useTranslation()
  const state = useAsync(async () => ({ items: await getNotificationPreferences() }), [])
  const [draft, setDraft] = useState<NotificationPreference[]>([])
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [saved, setSaved] = useState(false)

  useEffect(() => {
    if (state.data) setDraft(state.data.items)
  }, [state.data])

  const toggle = (type: string, emailEnabled: boolean) => {
    setSaved(false)
    setDraft((current) => current.map((item) => (item.type === type ? { ...item, emailEnabled } : item)))
  }

  async function save() {
    if (busy) return
    setBusy(true)
    setError(null)
    setSaved(false)
    try {
      setDraft(await updateNotificationPreferences(draft))
      setSaved(true)
    } catch (reason) {
      setError(toApiError(reason).message || t('notifications.preferences.saveFailed'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Card title={t('notifications.preferences.title')}>
      <p className="muted">{t('notifications.preferences.intro')}</p>
      <DataState state={state} isEmpty={(data) => data.items.length === 0} emptyText={t('notifications.preferences.empty')}>
        {() => (
          <div className="preference-list">
            {draft.map((item) => (
              <label key={item.type} className="preference-list__item">
                <input type="checkbox" checked={item.emailEnabled} onChange={(event) => toggle(item.type, event.target.checked)} disabled={busy} />
                <span>{humanizeKey(item.type)}</span>
              </label>
            ))}
            {error && <Alert variant="error">{error}</Alert>}
            {saved && <Alert variant="success">{t('notifications.preferences.saved')}</Alert>}
            <div className="filter-row">
              <Button onClick={save} disabled={busy}>{t('notifications.preferences.save')}</Button>
            </div>
          </div>
        )}
      </DataState>
    </Card>
  )
}
