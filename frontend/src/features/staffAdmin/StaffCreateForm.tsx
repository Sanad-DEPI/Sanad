import { useState, type FormEvent } from 'react'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { FormField } from '../../components/FormField'
import { SelectField } from '../../components/SelectField'
import { useTranslation } from '../../i18n/languageContext'
import type { TranslationKey } from '../../i18n/translations/types'
import { assignableStaffRoles, validateStaffForm, type StaffFormErrors, type StaffFormValues } from '../../lib/staffAdmin'

interface Props {
  busy: boolean
  onCreate: (values: StaffFormValues) => void
  onCancel: () => void
}

/** New staff account: email, initial password and exactly one staff role, with a confirmation step. */
export function StaffCreateForm({ busy, onCreate, onCancel }: Props) {
  const { t } = useTranslation()
  const [values, setValues] = useState<StaffFormValues>({ email: '', password: '', role: '' })
  const [errors, setErrors] = useState<StaffFormErrors>({})
  const [confirming, setConfirming] = useState(false)
  const roleLabel = (role: string) => t(`shell.roles.${role}` as TranslationKey)
  const set = (key: keyof StaffFormValues) => (value: string) => setValues((current) => ({ ...current, [key]: value }))

  function review(event: FormEvent) {
    event.preventDefault()
    const found = validateStaffForm(values)
    setErrors(found)
    if (Object.keys(found).length === 0) setConfirming(true)
  }

  if (confirming) {
    return (
      <ConfirmPanel
        title={t('staffAdmin.create.confirmTitle')}
        message={t('staffAdmin.create.confirmMessage', { email: values.email.trim(), role: roleLabel(values.role) })}
        confirmLabel={t('staffAdmin.create.confirm')}
        busy={busy}
        onConfirm={() => onCreate({ ...values, email: values.email.trim() })}
        onCancel={() => setConfirming(false)}
      />
    )
  }

  return (
    <form className="card staff-form" onSubmit={review} noValidate aria-label={t('staffAdmin.create.title')}>
      <h2 className="card__title">{t('staffAdmin.create.title')}</h2>
      <p className="muted">{t('staffAdmin.create.intro')}</p>
      <FormField
        id="staff-email"
        type="email"
        label={t('staffAdmin.email')}
        value={values.email}
        onChange={set('email')}
        autoComplete="off"
        required
        error={errors.email ? t(errors.email === 'required' ? 'staffAdmin.create.emailRequired' : 'staffAdmin.create.emailInvalid') : undefined}
      />
      <FormField
        id="staff-password"
        type="password"
        label={t('staffAdmin.create.password')}
        value={values.password}
        onChange={set('password')}
        autoComplete="new-password"
        required
        hint={t('staffAdmin.create.passwordHint')}
        error={errors.password ? t('staffAdmin.create.passwordRequired') : undefined}
      />
      <SelectField
        id="staff-role"
        label={t('staffAdmin.role')}
        value={values.role}
        onChange={set('role')}
        placeholder={t('staffAdmin.create.rolePlaceholder')}
        options={assignableStaffRoles.map((role) => ({ value: role, label: roleLabel(role) }))}
        required
        hint={t('staffAdmin.create.roleHint')}
        error={errors.role ? t('staffAdmin.create.roleRequired') : undefined}
      />
      <div className="filter-row">
        <Button type="submit" disabled={busy}>{t('staffAdmin.create.review')}</Button>
        <Button variant="secondary" onClick={onCancel} disabled={busy}>{t('common.cancel')}</Button>
      </div>
    </form>
  )
}
