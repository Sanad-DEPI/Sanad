import { useTranslation } from '../../i18n/languageContext'
import { labelOr } from '../../lib/labels'
import { surveyFields, surveyLabelKey, surveyOptionKey, type SurveyValues } from '../../lib/survey'

/** Read-only survey, used once the workflow no longer allows editing. */
export function SurveySummary({ values }: { values: SurveyValues }) {
  const { t, formatNumber } = useTranslation()
  return (
    <dl className="detail-list">
      {surveyFields.map((field) => {
        const raw = values[field.name]
        const shown = field.kind === 'choice' ? labelOr(t, surveyOptionKey(field.name, raw), raw || null) : raw && !Number.isNaN(Number(raw)) ? formatNumber(Number(raw)) : raw || '—'
        return (
          <div key={field.name} style={{ display: 'contents' }}>
            <dt>{t(surveyLabelKey(field.name))}</dt>
            <dd>{shown}</dd>
          </div>
        )
      })}
    </dl>
  )
}
