import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { Card } from '../../components/Card'
import { FormField } from '../../components/FormField'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { listAuditLogs } from '../../services/auditService'
import { getApiErrorMessage } from '../../services/errors'
import type { AuditLogRow } from '../../types/reports'

export function AuditLogsPage() {
  const [rows, setRows] = useState<AuditLogRow[]>([])
  const [entityName, setEntityName] = useState('')
  const [entityId, setEntityId] = useState('')
  const [action, setAction] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')

  const load = useCallback(() => {
    setIsLoading(true)
    setError('')
    listAuditLogs({
      entityName: entityName.trim() || undefined,
      entityId: entityId.trim() || undefined,
      action: action.trim() || undefined,
      take: 100,
    })
      .then(setRows)
      .catch((reason: unknown) => setError(getApiErrorMessage(reason, 'تعذر تحميل سجل التدقيق.')))
      .finally(() => setIsLoading(false))
  }, [entityName, entityId, action])

  useEffect(() => {
    load()
    // The first load is unfiltered; later loads run only when the form is submitted.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  function submit(event: FormEvent) {
    event.preventDefault()
    load()
  }

  return (
    <section className="page" dir="rtl" lang="ar">
      <div className="page-heading">
        <h1>سجل التدقيق</h1>
        <p className="muted">
          سجل للقراءة فقط، غير قابل للتعديل أو الحذف. يُسجَّل اطلاع الجهات المخوّلة على بيانات الهوية،
          ولا تُخزَّن أرقام الهوية أو كلمات المرور أو محتوى الملفات.
        </p>
      </div>

      <Card title="تصفية">
        <form onSubmit={submit} noValidate>
          <FormField id="audit-entity-name" label="نوع الكيان (مثال: Family)" value={entityName} onChange={setEntityName} />
          <FormField id="audit-entity-id" label="معرّف الكيان" value={entityId} onChange={setEntityId} />
          <FormField id="audit-action" label="نوع الإجراء (مثال: FamilyIdentityViewed)" value={action} onChange={setAction} />
          <Button type="submit" size="sm">
            تصفية
          </Button>
        </form>
      </Card>

      <Card title="السجلات">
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
          <Alert variant="info">لا توجد سجلات مطابقة.</Alert>
        ) : (
          <div className="table-scroll">
            <table className="data-table">
              <thead>
                <tr>
                  <th>الإجراء</th>
                  <th>الكيان</th>
                  <th>المعرّف</th>
                  <th>المستخدم</th>
                  <th>الوقت</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((row) => (
                  <tr key={row.id}>
                    <td>
                      <bdi>{row.action}</bdi>
                    </td>
                    <td>
                      <bdi>{row.entityName}</bdi>
                    </td>
                    <td>
                      <bdi>{row.entityId}</bdi>
                    </td>
                    <td>
                      <bdi>{row.userId ?? 'النظام'}</bdi>
                    </td>
                    <td>{new Date(row.at).toLocaleString('ar-EG')}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>
    </section>
  )
}
