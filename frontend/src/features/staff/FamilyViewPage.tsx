import { Link, useParams } from 'react-router-dom'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { useAsync } from '../../lib/useAsync'
import { getFamilyRaw } from '../../services/staffService'
import { FamilyRecord } from './FamilyRecord'

/** Family profile as returned for the staff role (anonymous for the Document Reviewer). */
export function FamilyViewPage({ backTo = '/reviewer/families' }: { backTo?: string }) {
  const { familyId = '' } = useParams()
  const { t } = useTranslation()
  const state = useAsync(() => getFamilyRaw(familyId), [familyId])

  return (
    <div className="page">
      <PageHeader title={t('staff.families.detailTitle')} actions={<Link to={backTo}>{t('common.back')}</Link>} />
      <DataState state={state}>{(raw) => <FamilyRecord raw={raw} />}</DataState>
    </div>
  )
}
