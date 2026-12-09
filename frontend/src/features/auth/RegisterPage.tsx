import { useState, type FormEvent } from 'react'
import { Link, Navigate } from 'react-router-dom'
import { landingPathFor } from '../../app/roleHome'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { FormField } from '../../components/FormField'
import { useTranslation } from '../../i18n/languageContext'
import { AuthLayout } from '../../layouts/AuthLayout'
import { register, type PublicAccountType } from '../../services/authService'
import { toApiError } from '../../services/errors'
import { useAuth } from './authContext'
import { useCooldown } from './useCooldown'

const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

export function RegisterPage() {
  const { t } = useTranslation()
  const { login, user, isAuthenticated, onboardingComplete } = useAuth()
  const [role, setRole] = useState<PublicAccountType>('Donor')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const cooldown = useCooldown()

  if (isAuthenticated && user) {
    return <Navigate to={landingPathFor(user.roles, onboardingComplete)} replace />
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (submitting || cooldown.active) return
    const next: Record<string, string> = {}
    if (!email.trim()) next.email = t('auth.errors.emailRequired')
    else if (!emailPattern.test(email.trim())) next.email = t('auth.errors.emailInvalid')
    if (!password) next.password = t('auth.errors.passwordRequired')
    setErrors(next)
    setFormError(null)
    if (Object.keys(next).length) return

    setSubmitting(true)
    try {
      await register(email.trim(), password, role)
      // Signing in with the same credentials sends the user to the right next step:
      // Donors to the dashboard, Beneficiaries to family onboarding.
      await login(email.trim(), password)
    } catch (error) {
      const apiError = toApiError(error)
      if (apiError.status === 429) {
        cooldown.start(apiError.retryAfterSeconds)
        setFormError(t('auth.errors.rateLimitedShort'))
        return
      }
      // Server password-rule and duplicate-email messages are shown as returned.
      const fieldErrors: Record<string, string> = {}
      for (const [field, list] of Object.entries(apiError.fieldErrors)) fieldErrors[field] = list[0]
      setErrors(fieldErrors)
      setFormError(Object.keys(fieldErrors).length ? null : apiError.message || t('auth.register.failed'))
    } finally {
      setSubmitting(false)
    }
  }

  const options: { value: PublicAccountType; label: string; hint: string }[] = [
    { value: 'Donor', label: t('auth.register.donor'), hint: t('auth.register.donorHint') },
    { value: 'Beneficiary', label: t('auth.register.beneficiary'), hint: t('auth.register.beneficiaryHint') },
  ]

  return (
    <AuthLayout title={t('auth.register.title')} intro={t('auth.register.intro')}>
      <form onSubmit={handleSubmit} noValidate>
        {formError && <Alert variant="error">{cooldown.active ? t('auth.errors.rateLimited', { seconds: cooldown.seconds }) : formError}</Alert>}
        <fieldset className="choice-group">
          <legend>{t('auth.register.accountType')}</legend>
          {options.map((option) => (
            <label key={option.value} className={`choice${role === option.value ? ' choice--selected' : ''}`}>
              <input type="radio" name="role" value={option.value} checked={role === option.value} onChange={() => setRole(option.value)} />
              <span>
                <strong>{option.label}</strong>
                <small>{option.hint}</small>
              </span>
            </label>
          ))}
        </fieldset>
        <FormField id="email" type="email" label={t('auth.fields.email')} value={email} onChange={setEmail} error={errors.email} autoComplete="email" required />
        <FormField id="password" type="password" label={t('auth.fields.password')} value={password} onChange={setPassword} error={errors.password} autoComplete="new-password" required />
        <Button type="submit" fullWidth disabled={submitting || cooldown.active}>
          {submitting ? t('auth.register.submitting') : t('auth.register.submit')}
        </Button>
      </form>
      <p className="auth-card__links">
        {t('auth.register.haveAccount')} <Link to="/login">{t('auth.login.title')}</Link>
      </p>
    </AuthLayout>
  )
}
