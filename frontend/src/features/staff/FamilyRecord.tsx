import { useTranslation } from '../../i18n/languageContext'
import { listOfRecords, scalarFields } from '../../lib/genericFields'
import { useFieldDisplay } from './fieldDisplay'

/**
 * Family profile as returned for the signed-in staff role. Nothing is assumed to exist: each field the
 * API sends is shown, each field it leaves out stays absent.
 */
export function FamilyRecord({ raw }: { raw: unknown }) {
  const { t } = useTranslation()
  const { label, value } = useFieldDisplay()
  const fields = scalarFields(raw)
  const members = listOfRecords(raw, ['members', 'familyMembers'])
  const columns = Array.from(new Set(members.flatMap((member) => member.map((field) => field.key))))
  return (
    <>
      <section className="card card--stack staff-family-record__section" aria-labelledby="family-info">
        <h2 id="family-info" className="card__title">{t('staff.families.info')}</h2>
        {fields.length === 0 ? (
          <p className="muted">{t('staff.families.noFields')}</p>
        ) : (
          <dl className="detail-list staff-family-record__details">
            {fields.map((field) => (
              <div key={field.key} style={{ display: 'contents' }}>
                <dt>{label(field.key)}</dt>
                <dd>{value(field.value, field.key)}</dd>
              </div>
            ))}
          </dl>
        )}
      </section>
      {members.length > 0 && (
        <section className="card card--stack staff-family-record__section" aria-labelledby="family-members">
          <h2 id="family-members" className="card__title">{t('staff.families.members')}</h2>
          {columns.length === 0 ? (
            <p className="muted">{t('staff.families.noFields')}</p>
          ) : (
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
                  {members.map((member, index) => (
                    <tr key={index}>
                      {columns.map((key) => {
                        const found = member.find((field) => field.key === key)
                        return <td key={key}>{found ? value(found.value, key) : '—'}</td>
                      })}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      )}
    </>
  )
}
