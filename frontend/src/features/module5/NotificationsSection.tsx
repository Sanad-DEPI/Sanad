import { Card } from '../../components/Card'
import { formatDate, ListState } from './ListState'
import type { Module5Gateway, NotificationStatus } from './types'
import { useList } from './useList'

const STATUS_LABELS: Record<NotificationStatus, string> = {
  Queued: 'في الانتظار',
  Sent: 'أُرسل',
  Failed: 'فشل الإرسال',
}

export function NotificationsSection({ load }: { load: Module5Gateway['listNotifications'] }) {
  const { rows, isLoading, error, reload } = useList(load, 'تعذر تحميل الإشعارات.')

  return (
    <Card title="صندوق الإشعارات">
      <ListState isLoading={isLoading} error={error} isEmpty={rows.length === 0} emptyText="لا توجد إشعارات." onRetry={reload}>
        <ul>
          {rows.map((row) => (
            <li key={row.id}>
              <strong dir="auto">{row.subject}</strong> — {STATUS_LABELS[row.status]} · <bdi>{row.channel}</bdi> ·{' '}
              <bdi>{row.type}</bdi> · {formatDate(row.createdAt)}
            </li>
          ))}
        </ul>
      </ListState>
    </Card>
  )
}
