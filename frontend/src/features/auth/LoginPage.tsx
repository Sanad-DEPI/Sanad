import { useState, type FormEvent } from 'react'
import { Link, Navigate, useLocation } from 'react-router-dom'
import { landingPathFor } from '../../app/roleHome'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { FormField } from '../../components/FormField'
import { useTranslation } from '../../i18n/languageContext'
import { AuthLayout } from '../../layouts/AuthLayout'
import { toApiError } from '../../services/errors'
import { useAuth } from './authContext'
import { useCooldown } from './useCooldown'

const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

export function LoginPage() {
  const { t } = useTranslation()
  const { login, user, isAuthenticated, onboardingComplete } = useAuth()
  const location = useLocation()
  const from = (location.state as { from?: { pathname: string } } | null)?.from?.pathname
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [errors, setErrors] = useState<{ email?: string; password?: string }>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const cooldown = useCooldown()

  if (isAuthenticated && user) {
    const landing = landingPathFor(user.roles, onboardingComplete)
    const target = from && from !== '/login' && onboardingComplete !== false ? from : landing
    return <Navigate to={target} replace />
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (submitting || cooldown.active) return
    const next: typeof errors = {}
    if (!email.trim()) next.email = t('auth.errors.emailRequired')
    else if (!emailPattern.test(email.trim())) next.email = t('auth.errors.emailInvalid')
    if (!password) next.password = t('auth.errors.passwordRequired')
    setErrors(next)
    setFormError(null)
    if (Object.keys(next).length) return

    setSubmitting(true)
    try {
      await login(email.trim(), password)
    } catch (error) {
      const apiError = toApiError(error)
      if (apiError.status === 429) {
        cooldown.start(apiError.retryAfterSeconds)
        setFormError(t('auth.errors.rateLimitedShort'))
      } else {
        // 400 validation, 401 invalid credentials and account lockout all carry a backend message.
        setFormError(apiError.message || t('auth.login.failed'))
      }
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <AuthLayout title={t('auth.login.title')} intro={t('auth.login.intro')}>
      <form onSubmit={handleSubmit} noValidate>
        {formError && <Alert variant="error">{cooldown.active ? t('auth.errors.rateLimited', { seconds: cooldown.seconds }) : formError}</Alert>}
        <FormField id="email" type="email" label={t('auth.fields.email')} value={email} onChange={setEmail} error={errors.email} autoComplete="email" required />
        <FormField id="password" type="password" label={t('auth.fields.password')} value={password} onChange={setPassword} error={errors.password} autoComplete="current-password" required />
        <Button type="submit" fullWidth disabled={submitting || cooldown.active}>
          {submitting ? t('auth.login.submitting') : t('auth.login.submit')}
        </Button>
      </form>
      <p className="auth-card__links">
        {t('auth.login.noAccount')} <Link to="/register">{t('auth.login.createAccount')}</Link>
        <br />
        <Link to="/donate/guest">{t('auth.login.guestDonate')}</Link>
      </p>
    </AuthLayout>
  )
}
