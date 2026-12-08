import { useState, type FormEvent } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { FormField } from '../../components/FormField'
import { getApiErrorMessage } from '../../services/errors'
import { useAuth } from './authContext'

interface FieldErrors {
  email?: string
  password?: string
}

const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

export function LoginPage() {
  const { isAuthenticated, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({})
  const [submitError, setSubmitError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)

  const from = (location.state as { from?: { pathname?: string } } | null)?.from?.pathname ?? '/'

  if (isAuthenticated) {
    return <Navigate to={from} replace />
  }

  const validate = (): FieldErrors => {
    const errors: FieldErrors = {}
    if (!email.trim()) {
      errors.email = 'البريد الإلكتروني مطلوب.'
    } else if (!emailPattern.test(email.trim())) {
      errors.email = 'أدخل بريدًا إلكترونيًا صحيحًا.'
    }
    if (!password) {
      errors.password = 'كلمة المرور مطلوبة.'
    }
    return errors
  }

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setSubmitError('')

    const errors = validate()
    setFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      return
    }

    setIsSubmitting(true)
    try {
      await login(email.trim(), password)
      navigate(from, { replace: true })
    } catch (error: unknown) {
      setSubmitError(getApiErrorMessage(error, 'تعذر تسجيل الدخول. تحقق من البيانات وحاول مرة أخرى.'))
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <div className="login-page" dir="rtl" lang="ar">
      <section className="login-card" aria-labelledby="login-heading">
        <div className="login-brand">
          <span className="brand-mark">S</span>
          <span>SANAD</span>
        </div>
        <h1 id="login-heading">تسجيل الدخول</h1>
        <p className="muted">سجّل الدخول للمتابعة إلى حسابك في سند.</p>

        {submitError && <Alert variant="error">{submitError}</Alert>}

        <form onSubmit={handleSubmit} noValidate>
          <FormField
            id="email"
            label="البريد الإلكتروني"
            type="email"
            value={email}
            onChange={setEmail}
            error={fieldErrors.email}
            autoComplete="username"
            required
          />
          <FormField
            id="password"
            label="كلمة المرور"
            type="password"
            value={password}
            onChange={setPassword}
            error={fieldErrors.password}
            autoComplete="current-password"
            required
          />
          <Button type="submit" fullWidth disabled={isSubmitting}>
            {isSubmitting ? 'جارٍ تسجيل الدخول…' : 'تسجيل الدخول'}
          </Button>
        </form>
        <p className="auth-switch">
          ليس لديك حساب؟ <Link to="/register">إنشاء حساب</Link>
        </p>
        <p className="auth-switch">
          لا تريد حسابًا؟ <Link to="/donate/guest">تبرع كزائر</Link>
        </p>
      </section>
    </div>
  )
}
