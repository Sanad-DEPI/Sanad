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

type MemberErrors = Partial<Record<MemberField, FieldError>>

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

  function updateMember(index: number, field: MemberField, value: string) {
    setMembers((list) => list.map((m, i) => (i === index ? { ...m, [field]: value } : m)))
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
      for (const field of headFields) if (apiError.fieldErrors[field]?.length) serverFields[field] = apiError.fieldErrors[field][0]
      setHeadErrors(serverFields)
      setFormError(apiError.message || t('common.loadFailed'))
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
              inputMode={field === 'phoneNumber' || field === 'nationalId' ? 'numeric' : undefined}
              required
            />
          ))}
        </div>

        <h2 className="card__title">{t('family.onboarding.membersSection')}</h2>
        {members.length === 0 && <p className="muted">{t('family.onboarding.noMembers')}</p>}
        {members.map((member, index) => (
          <fieldset key={index} className="member-row">
            <legend>{t('family.onboarding.memberNumber', { n: index + 1 })}</legend>
            <MemberFields idPrefix={`member-${index}`} values={member} errors={memberErrors[index] ?? {}} onChange={(field, value) => updateMember(index, field, value)} />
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
