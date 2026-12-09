import { useTranslation } from '../../i18n/languageContext'
import type { TranslationKey } from '../../i18n/translations/types'
import { numberNames, weightNames } from '../../lib/ruleSet'
import type { RuleSet } from '../../types/rules'

function prettyTables(json: string): string {
  try {
    return JSON.stringify(JSON.parse(json), null, 2)
  } catch {
    return json
  }
}

/** Weights, thresholds and point tables of a rule set, read-only. */
export function RuleParams({ set }: { set: RuleSet }) {
  const { t, formatNumber } = useTranslation()
  const show = (value: number | null) => (value === null ? '—' : formatNumber(value, { maximumFractionDigits: 6 }))
  return (
    <div className="card--stack">
      <dl className="summary-grid">
        {[...weightNames, ...numberNames].map((name) => (
          <div key={name}>
            <dt className="muted">{t(`rules.params.${name}` as TranslationKey)}</dt>
            <dd className="summary-grid__value">{show(set[name])}</dd>
          </div>
        ))}
      </dl>
      {set.pointTablesJson && (
        <div>
          <h3 className="card__title">{t('rules.params.pointTables')}</h3>
          <div className="table-wrap">
            <pre className="monospace" dir="ltr" tabIndex={0} aria-label={t('rules.params.pointTables')}>{prettyTables(set.pointTablesJson)}</pre>
          </div>
        </div>
      )}
    </div>
  )
}
