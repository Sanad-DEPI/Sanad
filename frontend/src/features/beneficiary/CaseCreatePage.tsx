import { Link, useNavigate } from 'react-router-dom'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { emptySurvey } from '../../lib/survey'
import { createCase } from '../../services/beneficiaryService'
import { SurveyForm } from './SurveyForm'

export function CaseCreatePage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  return (
    <div className="page">
      <PageHeader title={t('cases.create.title')} intro={t('cases.create.intro')} actions={<Link to="/beneficiary/cases">{t('common.back')}</Link>} />
      <SurveyForm
        initial={emptySurvey()}
        submitLabel={t('cases.create.save')}
        busyLabel={t('cases.create.saving')}
        onSubmit={async (values) => {
          const created = await createCase(values)
          navigate(created.id ? `/beneficiary/cases/${created.id}` : '/beneficiary/cases', { replace: true })
        }}
      />
    </div>
  )
}
