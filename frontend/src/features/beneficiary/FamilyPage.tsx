import { useState, type FormEvent } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { emptyMember, validateMember, type FieldError, type MemberField, type MemberValues } from '../../lib/familyForm'
import { labelOr } from '../../lib/labels'
import { useAsync } from '../../lib/useAsync'
import { addFamilyMember, getMyFamily } from '../../services/beneficiaryService'
import { toApiError } from '../../services/errors'
import { MemberFields } from './MemberFields'

export function FamilyPage() {
  const { t, formatDate } = useTranslation()
  const state = useAsync(getMyFamily, [])
  const [values, setValues] = useState<MemberValues>(emptyMember)
  const [errors, setErrors] = useState<Partial<Record<MemberField, FieldError>>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [added, setAdded] = useState(false)
  const [saving, setSaving] = useState(false)

  function updateMember(field: MemberField, value: string | boolean) {
    setValues((member) => {
      switch (field) {
        case 'fullName': return { ...member, fullName: String(value) }
        case 'nationalId': return { ...member, nationalId: String(value) }
        case 'relationship': return { ...member, relationship: String(value) }
        case 'dateOfBirth': return { ...member, dateOfBirth: String(value) }
        case 'gender': return { ...member, gender: String(value) }
        case 'isProvider': return { ...member, isProvider: Boolean(value) }
        case 'isHouseholdHead': return { ...member, isHouseholdHead: Boolean(value) }
      }
    })
  }

  async function handleAdd(event: FormEvent) {
    event.preventDefault()
    if (saving) return
    const next = validateMember(values)
    setErrors(next)
    setFormError(null)
    setAdded(false)
    if (Object.keys(next).length) return
    setSaving(true)
    try {
      await addFamilyMember(values)
      setValues(emptyMember())
      setAdded(true)
      state.reload()
    } catch (error) {
      setFormError(toApiError(error).message || t('common.loadFailed'))
    } finally {
      setSaving(false)
    }
  }

  return (
    <div className="page">
      <PageHeader title={t('family.page.title')} intro={t('family.page.intro')} />
      <DataState state={state}>
        {(family) => (
          <>
            <section className="card card--stack" aria-labelledby="family-head">
              <h2 id="family-head" className="card__title">{t('family.page.head')}</h2>
              <span className={`badge badge--${family.isActive ? 'success' : 'danger'}`}>
                {family.isActive ? t('family.page.active') : t('family.page.deactivated')}
              </span>
              {!family.isActive && <Alert variant="info">{t('family.page.deactivatedNote')}</Alert>}
              <dl className="detail-list">
                {family.headFullName && (<><dt>{t('family.fields.headFullName')}</dt><dd>{family.headFullName}</dd></>)}
                {family.phoneNumber && (<><dt>{t('family.fields.phoneNumber')}</dt><dd>{family.phoneNumber}</dd></>)}
                {family.address && (<><dt>{t('family.fields.address')}</dt><dd>{family.address}</dd></>)}
                {family.governorate && (<><dt>{t('family.fields.governorate')}</dt><dd>{family.governorate}</dd></>)}
              </dl>
            </section>

            <section className="card card--stack" aria-labelledby="family-members">
              <h2 id="family-members" className="card__title">{t('family.page.members')}</h2>
              {family.members.length === 0 ? (
                <p className="muted">{t('family.page.noMembers')}</p>
              ) : (
                <div className="table-wrap">
                  <table className="table">
                    <thead>
                      <tr>
                        <th scope="col">{t('family.fields.fullName')}</th>
                        <th scope="col">{t('family.fields.relationship')}</th>
                        <th scope="col">{t('family.fields.dateOfBirth')}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {family.members.map((member) => (
                        <tr key={member.id}>
                          <td>{member.fullName ?? '—'}</td>
                          <td>{labelOr(t, `family.relationships.${member.relationship}`, member.relationship)}</td>
                          <td>{member.dateOfBirth ? formatDate(member.dateOfBirth, { dateStyle: 'medium' }) : '—'}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </section>

            <form className="card card--stack" onSubmit={handleAdd} noValidate>
              <h2 className="card__title">{t('family.page.addMember')}</h2>
              {formError && <Alert variant="error">{formError}</Alert>}
              {added && <Alert variant="success">{t('family.page.memberAdded')}</Alert>}
              <MemberFields idPrefix="new-member" values={values} errors={errors} onChange={updateMember} />
              <div>
                <Button type="submit" disabled={saving}>{saving ? t('family.page.saving') : t('family.page.saveMember')}</Button>
              </div>
            </form>
          </>
        )}
      </DataState>
    </div>
  )
}
