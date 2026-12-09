import { useTranslation } from '../../i18n/languageContext'
import { isMoneyKey } from '../../lib/dashboard'
import { humanizeKey, looksLikeDate, type FieldEntry, type Primitive } from '../../lib/genericFields'
import { resultShape } from '../../lib/resultShape'
import { useFieldDisplay } from '../staff/fieldDisplay'

/** Allocation results name amounts like totalAllocated / released / remaining (not counts). UNVERIFIED names. */
const isAllocationAmount = (key: string) => /^(total)?(allocated|released|funded|consumed|remaining|spent)(amount)?$/i.test(key)

function useResultValue() {
  const { t, formatNumber, formatDate } = useTranslation()
  const { label } = useFieldDisplay()
  const value = (key: string, raw: Primitive): string => {
    if (typeof raw === 'boolean') return raw ? t('staff.fields.yes') : t('staff.fields.no')
    if (typeof raw === 'number') {
      return isMoneyKey(key) || isAllocationAmount(key)
        ? `${formatNumber(raw, { minimumFractionDigits: 0, maximumFractionDigits: 2 })} ${t('currency.egp')}`
        : formatNumber(raw)
    }
    if (looksLikeDate(raw)) return formatDate(raw, { dateStyle: 'medium', timeStyle: 'short' })
    return raw
  }
  return { label, value }
}

/** Rows of scalar fields as one table; columns are the union of the field names, in first-seen order. */
export function RowsTable({ rows }: { rows: FieldEntry[][] }) {
  const { label, value } = useResultValue()
  const columns = Array.from(new Set(rows.flatMap((row) => row.map((field) => field.key))))
  return (
    <div className="table-wrap">
      <table className="table">
        <thead>
          <tr>{columns.map((key) => <th scope="col" key={key}>{label(key)}</th>)}</tr>
        </thead>
        <tbody>
          {rows.map((row, index) => (
            <tr key={index}>
              {columns.map((key) => {
                const found = row.find((field) => field.key === key)
                return <td key={key}>{found ? value(key, found.value) : '—'}</td>
              })}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

/** Scalar fields as one definition list, formatted like ResultView (money by name, dates, booleans). */
export function FieldList({ fields }: { fields: FieldEntry[] }) {
  const { label, value } = useResultValue()
  if (fields.length === 0) return null
  return (
    <dl className="detail-list">
      {fields.map((field) => (
        <div key={field.key} style={{ display: 'contents' }}>
          <dt>{label(field.key)}</dt>
          <dd>{value(field.key, field.value)}</dd>
        </div>
      ))}
    </dl>
  )
}

/** Shows an API result whose field names are not known in advance, without dropping anything. */
export function ResultView({ data }: { data: unknown }) {
  const { label, value } = useResultValue()
  const shape = resultShape(data)
  return (
    <div className="card--stack">
      {shape.fields.length > 0 && (
        <dl className="detail-list">
          {shape.fields.map((field) => (
            <div key={field.key} style={{ display: 'contents' }}>
              <dt>{label(field.key)}</dt>
              <dd>{value(field.key, field.value)}</dd>
            </div>
          ))}
        </dl>
      )}
      {shape.objects.map((group) => (
        <div key={group.key} className="card--stack">
          <h3 className="card__title">{label(group.key) || humanizeKey(group.key)}</h3>
          <dl className="detail-list">
            {group.fields.map((field) => (
              <div key={field.key} style={{ display: 'contents' }}>
                <dt>{label(field.key)}</dt>
                <dd>{value(field.key, field.value)}</dd>
              </div>
            ))}
          </dl>
        </div>
      ))}
      {shape.tables.map((table) => (
        <div key={table.key} className="card--stack">
          {table.key !== 'items' && <h3 className="card__title">{label(table.key)}</h3>}
          <RowsTable rows={table.rows} />
        </div>
      ))}
    </div>
  )
}
