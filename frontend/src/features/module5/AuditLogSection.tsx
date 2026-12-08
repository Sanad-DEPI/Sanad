import { useCallback, useState, type FormEvent } from 'react'
import { Button } from '../../components/Button'
import { Card } from '../../components/Card'
import { FormField } from '../../components/FormField'
import { formatDate, ListState } from './ListState'
import type { AuditFilter, Module5Gateway } from './types'
import { useList } from './useList'

// Lengths mirror the AuditLogs columns.
function tooLong(value: string, max: number): string | undefined {
  return value.trim().length > max ? `الحد الأقصى ${max.toLocaleString('ar-EG')} حرفًا.` : undefined
}

export function AuditLogSection({ load }: { load: Module5Gateway['listAuditLogs'] }) {
  const [entityName, setEntityName] = useState('')
  const [entityId, setEntityId] = useState('')
  const [filter, setFilter] = useState<AuditFilter>({})
  const loadFiltered = useCallback(() => load(filter), [load, filter])
  const { rows, isLoading, error, reload } = useList(loadFiltered, 'تعذر تحميل سجل التدقيق.')
  const nameError = tooLong(entityName, 100)
  const idError = tooLong(entityId, 450)

  function submit(event: FormEvent) {
    event.preventDefault()
    if (nameError || idError) return
    setFilter({ entityName: entityName.trim() || undefined, entityId: entityId.trim() || undefined })
  }

  return (
    <Card title="سجل التدقيق">
      <form onSubmit={submit} noValidate>
        <FormField id="audit-entity-name" label="نوع الكيان" value={entityName} onChange={setEntityName} error={nameError} />
        <FormField id="audit-entity-id" label="معرّف الكيان" value={entityId} onChange={setEntityId} error={idError} />
        <Button type="submit" size="sm">
          تصفية
        </Button>
      </form>
      <ListState isLoading={isLoading} error={error} isEmpty={rows.length === 0} emptyText="لا توجد سجلات مطابقة." onRetry={reload}>
        <ul>
          {rows.map((row) => (
            <li key={row.id}>
              <bdi>{row.action}</bdi> — <bdi>{row.entityName}</bdi> / <bdi>{row.entityId}</bdi> · {formatDate(row.at)}
            </li>
          ))}
        </ul>
      </ListState>
    </Card>
  )
}
