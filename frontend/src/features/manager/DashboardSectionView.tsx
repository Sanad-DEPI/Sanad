import { Progress } from '../../components/Progress'
import { useTranslation } from '../../i18n/languageContext'
import { chartBars, isMoneyKey, type DashboardSection } from '../../lib/dashboard'
import { humanizeKey, looksLikeDate, type Primitive } from '../../lib/genericFields'
import type { TranslationKey } from '../../i18n/translations/types'

/** Label and value formatting for dashboard fields: known names are translated, others humanized, never dropped. */
function useDashboardDisplay() {
  const { t, formatDate, formatNumber } = useTranslation()
  const label = (key: string) => {
    const k = `manager.dashboard.fields.${key}` as TranslationKey
    const text = t(k)
    return text === k ? humanizeKey(key) : text
  }
  const value = (key: string, raw: Primitive): string => {
    if (typeof raw === 'boolean') return raw ? t('staff.fields.yes') : t('staff.fields.no')
    if (typeof raw === 'number') {
      return isMoneyKey(key)
        ? `${formatNumber(raw, { minimumFractionDigits: 0, maximumFractionDigits: 2 })} ${t('currency.egp')}`
        : formatNumber(raw)
    }
    if (looksLikeDate(raw)) return formatDate(raw, { dateStyle: 'medium' })
    if (key === 'status') {
      const statusKey = `workflowStatus.${raw.charAt(0).toLowerCase()}${raw.slice(1)}` as TranslationKey
      const translated = t(statusKey)
      return translated === statusKey ? raw : translated
    }
    return raw
  }
  return { label, value, t }
}

/** One dashboard section as returned by the API: figures, grouped figures with a bar chart when they are plain counts, and tables. */
export function DashboardSectionView({ section }: { section: DashboardSection }) {
  const { label, value, t } = useDashboardDisplay()
  const { formatNumber } = useTranslation()
  const headingId = `dash-${section.key}`
  const titleKey = `manager.dashboard.sections.${section.key}` as TranslationKey
  const translated = t(titleKey)
  const title = translated === titleKey ? humanizeKey(section.key) : translated

  return (
    <section className="card card--stack manager-overview__section" aria-labelledby={headingId}>
      <h2 id={headingId} className="card__title">{title}</h2>
      {section.fields.length > 0 && (
        <dl className="summary-grid">
          {section.fields.map((field) => (
            <div key={field.key} className="summary-grid__item">
              <dt className="muted">{label(field.key)}</dt>
              <dd className="summary-grid__value">{value(field.key, field.value)}</dd>
            </div>
          ))}
        </dl>
      )}
      {section.groups.map((group) => {
        const bars = chartBars(group.fields)
        const max = Math.max(0, ...bars.map((bar) => bar.value))
        return (
          <div key={group.key} className="card--stack">
            <h3 className="card__title">{label(group.key)}</h3>
            {bars.length > 0 ? (
              <div className="card--stack">
                {bars.map((bar) => (
                  <Progress
                    key={bar.key}
                    value={bar.value}
                    max={max}
                    label={`${label(group.key)}: ${label(bar.key)}`}
                    caption={label(bar.key)}
                    formatPercent={() => formatNumber(bar.value)}
                  />
                ))}
              </div>
            ) : (
              <dl className="detail-list">
                {group.fields.map((field) => (
                  <div key={field.key} style={{ display: 'contents' }}>
                    <dt>{label(field.key)}</dt>
                    <dd>{value(field.key, field.value)}</dd>
                  </div>
                ))}
              </dl>
            )}
          </div>
        )
      })}
      {section.lists.map((list) => {
        const columns = Array.from(new Set(list.rows.flatMap((row) => row.map((field) => field.key))))
        return (
          <div key={list.key} className="card--stack">
            {section.lists.length > 1 || section.fields.length > 0 || section.groups.length > 0 ? <h3 className="card__title">{label(list.key)}</h3> : null}
            <div className="table-wrap">
              <table className="table">
                <thead>
                  <tr>
                    {columns.map((key) => (
                      <th scope="col" key={key}>{label(key)}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {list.rows.map((row, index) => (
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
          </div>
        )
      })}
    </section>
  )
}
