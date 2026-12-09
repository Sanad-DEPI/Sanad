import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import type { TranslationKey } from '../../i18n/translations/types'
import { attentionItems, dashboardSections, toRange } from '../../lib/dashboard'
import { humanizeKey } from '../../lib/genericFields'
import { useAsync } from '../../lib/useAsync'
import { getDashboard } from '../../services/managerService'
import { DashboardSectionView } from './DashboardSectionView'

interface Range {
  from?: string
  to?: string
}

/** Manager overview: GET /reports/dashboard with an optional UTC date range. Every figure comes from the response. */
export function ManagerOverviewPage() {
  const { t, formatNumber } = useTranslation()
  const [fromDate, setFromDate] = useState('')
  const [toDate, setToDate] = useState('')
  const [range, setRange] = useState<Range>({})
  const [rangeError, setRangeError] = useState<string | null>(null)
  const state = useAsync(() => getDashboard(range), [range.from, range.to])

  function apply() {
    const result = toRange(fromDate, toDate)
    if (!result.ok) {
      setRangeError(t('manager.dashboard.rangeInvalid'))
      return
    }
    setRangeError(null)
    setRange({ from: result.from, to: result.to })
  }

  function clear() {
    setFromDate('')
    setToDate('')
    setRangeError(null)
    setRange({})
  }

  return (
    <div className="page">
      <PageHeader title={t('manager.dashboard.title')} intro={t('manager.dashboard.intro')} />

      <form
        className="card card--stack"
        noValidate
        aria-label={t('manager.dashboard.filterTitle')}
        onSubmit={(event) => {
          event.preventDefault()
          apply()
        }}
      >
        <div className="filter-row">
          <div className="form-field">
            <label htmlFor="dash-from">{t('manager.dashboard.from')}</label>
            <input id="dash-from" type="date" value={fromDate} max={toDate || undefined} onChange={(event) => setFromDate(event.target.value)} />
          </div>
          <div className="form-field">
            <label htmlFor="dash-to">{t('manager.dashboard.to')}</label>
            <input id="dash-to" type="date" value={toDate} min={fromDate || undefined} onChange={(event) => setToDate(event.target.value)} />
          </div>
        </div>
        <p className="muted">{t('manager.dashboard.rangeNote')}</p>
        {rangeError && <Alert variant="error">{rangeError}</Alert>}
        <div className="filter-row">
          <Button type="submit">{t('manager.dashboard.apply')}</Button>
          <Button type="button" variant="secondary" onClick={clear}>{t('manager.dashboard.clear')}</Button>
        </div>
      </form>

      <DataState state={state}>
        {(raw) => {
          const attention = attentionItems(raw)
          const sections = dashboardSections(raw).filter((section) => !/attention/i.test(section.key))
          return (
            <>
              <section className="card card--stack" aria-labelledby="attention-title">
                <h2 id="attention-title" className="card__title">{t('manager.dashboard.attentionTitle')}</h2>
                {attention.length === 0 ? (
                  <p className="muted">{t('manager.dashboard.attentionNone')}</p>
                ) : (
                  <ul className="card--stack">
                    {attention.map((item) => {
                      const key = `manager.dashboard.fields.${item.key}` as TranslationKey
                      const translated = t(key)
                      const text = `${translated === key ? humanizeKey(item.key) : translated}: ${formatNumber(item.count)}`
                      return <li key={item.key}>{item.to ? <Link to={item.to}>{text}</Link> : text}</li>
                    })}
                  </ul>
                )}
              </section>
              {sections.length === 0 ? <p className="muted state-block">{t('manager.dashboard.noData')}</p> : sections.map((section) => <DashboardSectionView key={section.key} section={section} />)}
            </>
          )
        }}
      </DataState>
    </div>
  )
}
