import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { Card } from '../../components/Card'
import { FormField } from '../../components/FormField'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { SelectField } from '../../components/SelectField'
import { getApiErrorMessage } from '../../services/errors'
import {
  changeStaffRole,
  createStaffAccount,
  listStaffAccounts,
  setStaffActive,
  type StaffAccount,
} from '../../services/staffService'

// Mirrors FR-AUTH-6. SuperAdmin is never assignable here, and public accounts are not converted.
const assignableRoles = [
  { value: 'Manager', label: 'مدير' },
  { value: 'DocumentReviewer', label: 'مراجع مستندات' },
  { value: 'FieldOfficer', label: 'مسؤول ميداني' },
  { value: 'PayoutAuditor', label: 'مراجع صرف' },
  { value: 'Treasurer', label: 'أمين صندوق' },
  { value: 'Auditor', label: 'مدقق' },
]

export function StaffAdminPage() {
  const [accounts, setAccounts] = useState<StaffAccount[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')
  const [actionError, setActionError] = useState('')
  const [busy, setBusy] = useState(false)
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [role, setRole] = useState('')

  const load = useCallback(() => {
    setIsLoading(true)
    setError('')
    listStaffAccounts()
      .then(setAccounts)
      .catch((reason: unknown) => setError(getApiErrorMessage(reason, 'تعذر تحميل حسابات الموظفين.')))
      .finally(() => setIsLoading(false))
  }, [])

  useEffect(() => {
    load()
  }, [load])

  async function handleCreate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setActionError('')
    if (!email.trim() || !role || password.length < 8) {
      setActionError('أدخل بريدًا صحيحًا ودورًا وكلمة مرور من 8 أحرف على الأقل.')
      return
    }

    setBusy(true)
    try {
      const created = await createStaffAccount({ email: email.trim(), password, role })
      setAccounts((current) => [...current, created])
      setEmail('')
      setPassword('')
      setRole('')
    } catch (reason: unknown) {
      setActionError(getApiErrorMessage(reason, 'تعذر إنشاء حساب الموظف.'))
    } finally {
      setBusy(false)
    }
  }

  async function handleRole(account: StaffAccount, nextRole: string) {
    setBusy(true)
    setActionError('')
    try {
      const updated = await changeStaffRole(account.id, nextRole)
      setAccounts((current) => current.map((item) => (item.id === updated.id ? updated : item)))
    } catch (reason: unknown) {
      setActionError(getApiErrorMessage(reason, 'تعذر تغيير الدور.'))
    } finally {
      setBusy(false)
    }
  }

  async function handleActive(account: StaffAccount) {
    setBusy(true)
    setActionError('')
    try {
      const updated = await setStaffActive(account.id, !account.isActive)
      setAccounts((current) => current.map((item) => (item.id === updated.id ? updated : item)))
    } catch (reason: unknown) {
      setActionError(getApiErrorMessage(reason, 'تعذر تحديث حالة الحساب.'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="page" dir="rtl" lang="ar">
      <div className="page-heading">
        <h1>إدارة الموظفين</h1>
        <p className="muted">
          ينشئ المدير الأعلى حسابات الموظفين ويغيّر أدوارهم وحالة تنشيطهم. لا يمكن منح دور المدير الأعلى
          من هذه الصفحة.
        </p>
      </div>

      {error && <Alert variant="error">{error}</Alert>}

      <Card title="إنشاء حساب موظف">
        <form className="stack" onSubmit={handleCreate} noValidate>
          <FormField id="staffEmail" label="البريد الإلكتروني" type="email" value={email} onChange={setEmail} required />
          <FormField
            id="staffPassword"
            label="كلمة المرور الأولية"
            type="password"
            value={password}
            onChange={setPassword}
            autoComplete="new-password"
            required
          />
          <SelectField
            id="staffRole"
            label="الدور"
            value={role}
            onChange={setRole}
            placeholder="اختر الدور"
            options={assignableRoles}
            required
          />
          {actionError && <Alert variant="error">{actionError}</Alert>}
          <Button type="submit" disabled={busy}>
            {busy ? 'جارٍ الحفظ…' : 'إنشاء الحساب'}
          </Button>
        </form>
      </Card>

      <Card title="حسابات الموظفين">
        {isLoading ? (
          <LoadingIndicator label="جارٍ التحميل…" />
        ) : accounts.length === 0 ? (
          <Alert variant="info">لا توجد حسابات موظفين.</Alert>
        ) : (
          <div className="data-table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>البريد</th>
                  <th>الدور</th>
                  <th>الحالة</th>
                  <th>تغيير الدور</th>
                  <th>التنشيط</th>
                </tr>
              </thead>
              <tbody>
                {accounts.map((account) => (
                  <tr key={account.id}>
                    <td dir="ltr">{account.email}</td>
                    <td>
                      {assignableRoles.find((item) => item.value === account.role)?.label ?? account.role}
                    </td>
                    <td>{account.isActive ? 'نشط' : 'غير نشط'}</td>
                    <td>
                      <select
                        aria-label={`دور ${account.email}`}
                        value={account.role}
                        disabled={busy || !assignableRoles.some((item) => item.value === account.role)}
                        onChange={(event) => void handleRole(account, event.target.value)}
                      >
                        {assignableRoles.map((item) => (
                          <option key={item.value} value={item.value}>{item.label}</option>
                        ))}
                      </select>
                    </td>
                    <td>
                      <Button variant="ghost" size="sm" disabled={busy} onClick={() => void handleActive(account)}>
                        {account.isActive ? 'إيقاف' : 'تنشيط'}
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>
    </section>
  )
}
