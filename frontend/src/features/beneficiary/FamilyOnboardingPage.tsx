import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { FormField } from '../../components/FormField'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import type { TranslationKey } from '../../i18n/translations/types'
import {
  emptyHead,
  emptyMember,
  headFields,
  validateHead,
  validateMember,
  validateOnboardingMembers,
  type FieldError,
  type HeadField,
  type HeadValues,
  type MemberField,
  type MemberValues,
} from '../../lib/familyForm'
import { createFamily } from '../../services/beneficiaryService'
import { toApiError } from '../../services/errors'
import { useAuth } from '../auth/authContext'
import { MemberFields } from './MemberFields'

type MemberErrors = Partial<Record<MemberField, FieldError | string>>
const headFieldByApiName: Record<string, HeadField> = {
  headfullname: 'headFullName',
  phone: 'phoneNumber',
  address: 'address',
  governorate: 'governorate',
}
const memberFieldByApiName: Record<string, MemberField> = {
  fullname: 'fullName',
  nationalid: 'nationalId',
  birthdate: 'dateOfBirth',
  gender: 'gender',
  relation: 'relationship',
}

export function FamilyOnboardingPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { onboardingComplete, refreshAfterOnboarding } = useAuth()
  const [head, setHead] = useState<HeadValues>(emptyHead)
  const [members, setMembers] = useState<MemberValues[]>([])
  const [headErrors, setHeadErrors] = useState<Partial<Record<HeadField, FieldError | string>>>({})
  const [memberErrors, setMemberErrors] = useState<MemberErrors[]>([])
  const [formError, setFormError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  // After POST /families succeeds, a retry must only renew the session, never create a second family.
  const [created, setCreated] = useState(false)

  if (onboardingComplete === true && !submitting && !created) return <Navigate to="/beneficiary/cases" replace />

  function updateMember(index: number, field: MemberField, value: string | boolean) {
    setMembers((list) => list.map((member, i) => {
      if (field === 'isHouseholdHead' && value === true) {
        return { ...member, isHouseholdHead: i === index }
      }
      if (i !== index) return member
      switch (field) {
        case 'fullName': return { ...member, fullName: String(value) }
        case 'nationalId': return { ...member, nationalId: String(value) }
        case 'relationship': return { ...member, relationship: String(value) }
        case 'dateOfBirth': return { ...member, dateOfBirth: String(value) }
        case 'gender': return { ...member, gender: String(value) }
        case 'isProvider': return { ...member, isProvider: Boolean(value) }
        case 'isHouseholdHead': return { ...member, isHouseholdHead: false }
      }
    }))
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (submitting) return
    const nextHead = validateHead(head)
    const nextMembers = members.map((m) => validateMember(m))
    setHeadErrors(nextHead)
    setMemberErrors(nextMembers)
    setFormError(null)
    if (Object.keys(nextHead).length || nextMembers.some((e) => Object.keys(e).length)) {
      setFormError(t('family.onboarding.fixErrors'))
      return
    }
    const memberSetupError = validateOnboardingMembers(head.headFullName, members)
    if (memberSetupError) {
      setFormError(t(`family.onboarding.${memberSetupError}` as TranslationKey))
      return
    }

    setSubmitting(true)
    try {
      if (!created) {
        await createFamily(head, members)
        setCreated(true)
      }
      await refreshAfterOnboarding()
      navigate('/beneficiary/cases', { replace: true })
    } catch (error) {
      const apiError = toApiError(error)
      const serverFields: Partial<Record<HeadField, string>> = {}
      const serverMemberErrors: MemberErrors[] = members.map(() => ({}))
      let hasMappedFieldErrors = false
      for (const [apiField, messages] of Object.entries(apiError.fieldErrors)) {
        const message = messages[0]
        if (!message) continue
        const headField = headFieldByApiName[apiField.toLowerCase()]
        if (headField) {
          serverFields[headField] = message
          hasMappedFieldErrors = true
          continue
        }
        const memberMatch = /^members\[(\d+)\]\.(fullName|nationalId|birthDate|gender|relation)$/i.exec(apiField)
        if (!memberMatch) continue
        const memberIndex = Number(memberMatch[1])
        const memberField = memberFieldByApiName[memberMatch[2].toLowerCase()]
        if (memberField && serverMemberErrors[memberIndex]) {
          serverMemberErrors[memberIndex][memberField] = message
          hasMappedFieldErrors = true
        }
      }
      setHeadErrors(serverFields)
      setMemberErrors(serverMemberErrors)
      setFormError(hasMappedFieldErrors ? t('family.onboarding.fixErrors') : apiError.message || t('common.loadFailed'))
    } finally {
      setSubmitting(false)
    }
  }

  const headError = (field: HeadField) => {
    const value = headErrors[field]
    if (!value) return undefined
    return value === 'required' ? t('family.errors.required') : value
  }

  return (
    <div className="page">
      <PageHeader title={t('family.onboarding.title')} intro={t('family.onboarding.intro')} />
      <form onSubmit={handleSubmit} noValidate className="card card--stack">
        {formError && <Alert variant="error">{formError}</Alert>}
        <h2 className="card__title">{t('family.onboarding.headSection')}</h2>
        <div className="form-grid">
          {headFields.map((field) => (
            <FormField
              key={field}
              id={`head-${field}`}
              label={t(`family.fields.${field}` as TranslationKey)}
              value={head[field]}
              onChange={(value) => setHead((h) => ({ ...h, [field]: value }))}
              error={headError(field)}
              type={field === 'phoneNumber' ? 'tel' : 'text'}
              inputMode={field === 'phoneNumber' ? 'numeric' : undefined}
              required
            />
          ))}
        </div>

        <h2 className="card__title">{t('family.onboarding.membersSection')}</h2>
        {members.length === 0 && <p className="muted">{t('family.onboarding.noMembers')}</p>}
        {members.map((member, index) => (
          <fieldset key={index} className="member-row">
            <legend>{t('family.onboarding.memberNumber', { n: index + 1 })}</legend>
            <MemberFields
              idPrefix={`member-${index}`}
              values={member}
              errors={memberErrors[index] ?? {}}
              onChange={(field, value) => updateMember(index, field, value)}
              allowHouseholdHead
            />
            <Button
              variant="ghost"
              size="sm"
              onClick={() => {
                setMembers((list) => list.filter((_, i) => i !== index))
                setMemberErrors((list) => list.filter((_, i) => i !== index))
              }}
            >
              {t('family.onboarding.removeMember')}
            </Button>
          </fieldset>
        ))}
        <div>
          <Button variant="secondary" onClick={() => setMembers((list) => [...list, emptyMember()])}>
            {t('family.onboarding.addMember')}
          </Button>
        </div>

        <Button type="submit" disabled={submitting}>
          {submitting ? t('family.onboarding.submitting') : t('family.onboarding.submit')}
        </Button>
      </form>
    </div>
  )
}
