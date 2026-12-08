import { useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { Card } from '../../components/Card'
import { getApiErrorMessage } from '../../services/errors'
import { formatDate, ListState } from './ListState'
import type { Module5Gateway } from './types'
import { useList } from './useList'

interface ReportsSectionProps {
  load: Module5Gateway['listReports']
  softDelete?: Module5Gateway['softDeleteReport']
}

export function ReportsSection({ load, softDelete }: ReportsSectionProps) {
  const { rows, setRows, isLoading, error, reload } = useList(load, 'تعذر تحميل التقارير.')
  const [pendingId, setPendingId] = useState('')
  const [busy, setBusy] = useState(false)
  const [success, setSuccess] = useState('')
  const [deleteError, setDeleteError] = useState('')

  async function confirmDelete(id: string) {
    if (!softDelete) return
    setBusy(true)
    setSuccess('')
    setDeleteError('')
    try {
      await softDelete(id)
      setRows((current) => current.filter((row) => row.id !== id))
      setSuccess('تم حذف التقرير من القائمة مع الاحتفاظ بسجله.')
      setPendingId('')
    } catch (reason: unknown) {
      setDeleteError(getApiErrorMessage(reason, 'تعذر حذف التقرير.'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Card title="التقارير">
      {success && <Alert variant="success">{success}</Alert>}
      {deleteError && <Alert variant="error">{deleteError}</Alert>}
      <ListState isLoading={isLoading} error={error} isEmpty={rows.length === 0} emptyText="لا توجد تقارير." onRetry={reload}>
        <ul>
          {rows.map((row) => (
            <li key={row.id}>
              <strong dir="auto">{row.reportType}</strong> — من {formatDate(row.periodStart)} إلى {formatDate(row.periodEnd)}{' '}
              {softDelete &&
                (pendingId === row.id ? (
                  <>
                    <Button size="sm" disabled={busy} onClick={() => void confirmDelete(row.id)}>
                      تأكيد الحذف
                    </Button>
                    <Button variant="ghost" size="sm" disabled={busy} onClick={() => setPendingId('')}>
                      إلغاء
                    </Button>
                  </>
                ) : (
                  <Button variant="ghost" size="sm" disabled={busy} onClick={() => setPendingId(row.id)}>
                    حذف
                  </Button>
                ))}
            </li>
          ))}
        </ul>
      </ListState>
    </Card>
  )
}
