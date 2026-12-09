import { useEffect, useState, type FormEvent } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { Card } from '../../components/Card'
import { FormField } from '../../components/FormField'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { useAuth } from '../auth/authContext'
import {
  approvePayoutAudit,
  authorizePayout,
  createPayout,
  executePayout,
  listPayouts,
  reconcilePayoutClosure,
  returnPayoutAudit,
  runAllocations,
} from '../../services/payoutService'
import { getApiErrorMessage } from '../../services/errors'
import type { Payout, PayoutMethod } from '../../types/payout'
import { methodLabels, roleLabels, statusChipClass, statusLabels } from './payoutLabels'
import { getAvailableAction } from './payoutRules'

const payoutRoleOrder = ['Manager', 'PayoutAuditor', 'Treasurer'] as const
const payoutMethods: PayoutMethod[] = ['Bank', 'Wallet', 'Cash']

const moneyFormat = new Intl.NumberFormat('ar-EG', { style: 'currency', currency: 'EGP' })
const dateFormat = new Intl.DateTimeFormat('ar-EG', { dateStyle: 'medium' })

export function PayoutsPage() {
  const { hasRole } = useAuth()
  const activeRole = payoutRoleOrder.find((item) => hasRole(item)) ?? ''
  const isManager = hasRole('Manager')

  const [payouts, setPayouts] = useState<Payout[]>([])
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [isBusy, setIsBusy] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [comment, setComment] = useState('')
  const [reference, setReference] = useState('')
  const [fieldError, setFieldError] = useState('')

  const [showCreateForm, setShowCreateForm] = useState(false)
  const [newCaseId, setNewCaseId] = useState('')
  const [newAmount, setNewAmount] = useState('')
  const [newMethod, setNewMethod] = useState<PayoutMethod>('Bank')
  const [newIsFinal, setNewIsFinal] = useState(false)
  const [createError, setCreateError] = useState('')

  const selected = payouts.find((item) => item.id === selectedId) ?? null
  const action = selected ? getAvailableAction(activeRole, selected.status) : null

  async function reload() {
    try {
      setPayouts(await listPayouts())
      setError('')
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason, 'تعذر تحميل عمليات الصرف.'))
    }
  }

  useEffect(() => {
    let active = true

    listPayouts()
      .then((result) => {
        if (active) {
          setPayouts(result)
        }
      })
      .catch((reason: unknown) => {
        if (active) {
          setError(getApiErrorMessage(reason, 'تعذر تحميل عمليات الصرف.'))
        }
      })
      .finally(() => {
        if (active) {
          setIsLoading(false)
        }
      })

    return () => {
      active = false
    }
  }, [])

  function handleSelect(id: string) {
    setSelectedId(id)
    setComment('')
    setReference('')
    setFieldError('')
    setSuccess('')
    setError('')
  }

  async function run(task: () => Promise<unknown>, message: string) {
    setIsBusy(true)
    setError('')
    setSuccess('')
    try {
      await task()
      await reload()
      setComment('')
      setReference('')
      setSuccess(message)
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason, 'تعذر تنفيذ الإجراء.'))
    } finally {
      setIsBusy(false)
    }
  }

  function handleAuthorize() {
    if (!selected) return
    void run(() => authorizePayout(selected.id), 'تم اعتماد عملية الصرف.')
  }

  function handleApprove() {
    if (!selected) return
    void run(() => approvePayoutAudit(selected.id, comment), 'تمت الموافقة على عملية الصرف.')
  }

  function handleReturn() {
    if (!selected) return
    if (!comment.trim()) {
      setFieldError('سبب الإرجاع مطلوب.')
      return
    }
    setFieldError('')
    void run(() => returnPayoutAudit(selected.id, comment), 'تم إرجاع عملية الصرف للمدير.')
  }

  function handleExecute() {
    if (!selected) return
    if (!reference.trim()) {
      setFieldError('مرجع التحويل مطلوب.')
      return
    }
    setFieldError('')
    void run(() => executePayout(selected.id, reference), 'تم تنفيذ عملية الصرف.')
  }

  function handleReconcileClosure() {
    if (!selected) return
    void run(() => reconcilePayoutClosure(selected.id), 'تمت تسوية إغلاق الحالة.')
  }

  async function handleRunAllocations() {
    setIsBusy(true)
    setError('')
    setSuccess('')
    try {
      const result = await runAllocations()
      setSuccess(
        `تم تنفيذ التوزيع: إنشاء ${result.allocationsCreated} تخصيص بإجمالي ${moneyFormat.format(result.totalAllocated)}.`,
      )
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason, 'تعذر تشغيل التوزيع التلقائي.'))
    } finally {
      setIsBusy(false)
    }
  }

  async function handleCreatePayout(event: FormEvent) {
    event.preventDefault()
    const amountValue = Number(newAmount)
    if (!newCaseId.trim() || !Number.isFinite(amountValue) || amountValue <= 0) {
      setCreateError('أدخل معرّف الحالة ومبلغًا صحيحًا أكبر من صفر.')
      return
    }

    setCreateError('')
    setIsBusy(true)
    setError('')
    setSuccess('')
    try {
      await createPayout({
        caseId: newCaseId.trim(),
        amount: amountValue,
        method: newMethod,
        isFinal: newIsFinal,
      })
      await reload()
      setNewCaseId('')
      setNewAmount('')
      setNewIsFinal(false)
      setShowCreateForm(false)
      setSuccess('تم إنشاء طلب الصرف بنجاح.')
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason, 'تعذر إنشاء طلب الصرف.'))
    } finally {
      setIsBusy(false)
    }
  }

  return (
    <section className="page">
      <div className="page-heading">
        <h1>عمليات الصرف</h1>
        <p className="muted">
          تظهر هنا الحالة والمبلغ ورقم الحالة المجهول فقط، ولا تظهر هوية أي أسرة.
          {activeRole ? ` (${roleLabels[activeRole]})` : ''}
        </p>
      </div>

      {isManager && (
        <div className="toolbar">
          <Button variant="secondary" onClick={() => void handleRunAllocations()} disabled={isBusy}>
            تشغيل التوزيع التلقائي
          </Button>
          <Button
            variant="ghost"
            onClick={() => {
              setShowCreateForm((current) => !current)
              setCreateError('')
            }}
            disabled={isBusy}
          >
            {showCreateForm ? 'إغلاق نموذج الصرف' : 'إنشاء عملية صرف'}
          </Button>
        </div>
      )}

      {isManager && showCreateForm && (
        <Card title="إنشاء طلب صرف جديد">
          <form onSubmit={(event) => void handleCreatePayout(event)}>
            <FormField
              id="new-payout-case-id"
              label="معرّف الحالة (Case ID)"
              value={newCaseId}
              onChange={setNewCaseId}
              required
            />
            <FormField
              id="new-payout-amount"
              label="المبلغ (ج.م)"
              type="number"
              value={newAmount}
              onChange={setNewAmount}
              required
            />
            <div className="field">
              <label htmlFor="new-payout-method">طريقة الصرف</label>
              <select
                id="new-payout-method"
                className="select"
                value={newMethod}
                onChange={(event) => setNewMethod(event.target.value as PayoutMethod)}
              >
                {payoutMethods.map((item) => (
                  <option key={item} value={item}>
                    {methodLabels[item]}
                  </option>
                ))}
              </select>
            </div>
            <div className="field">
              <label>
                <input
                  type="checkbox"
                  checked={newIsFinal}
                  onChange={(event) => setNewIsFinal(event.target.checked)}
                />{' '}
                صرف نهائي (إغلاق الحالة عند التنفيذ)
              </label>
            </div>
            {createError && <Alert variant="error">{createError}</Alert>}
            <div className="action-row">
              <Button type="submit" disabled={isBusy}>
                إرسال طلب الصرف
              </Button>
            </div>
          </form>
        </Card>
      )}

      {error && <Alert variant="error">{error}</Alert>}
      {success && <Alert variant="success">{success}</Alert>}

      <div className="card">
        {isLoading ? (
          <LoadingIndicator label="جارٍ تحميل عمليات الصرف…" />
        ) : payouts.length === 0 ? (
          <p className="muted">لا توجد عمليات صرف حاليًا.</p>
        ) : (
          <div className="data-table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>رقم الحالة</th>
                  <th>المبلغ</th>
                  <th>الطريقة</th>
                  <th>الحالة</th>
                  <th>التاريخ</th>
                  <th>
                    <span className="visually-hidden">إجراءات</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {payouts.map((item) => (
                  <tr key={item.id} aria-selected={item.id === selectedId}>
                    <td className="mono">{item.caseId.slice(0, 8)}</td>
                    <td>{moneyFormat.format(item.amount)}</td>
                    <td>{methodLabels[item.method]}</td>
                    <td>
                      <span className={statusChipClass[item.status]}>{statusLabels[item.status]}</span>
                    </td>
                    <td>{dateFormat.format(new Date(item.createdAt))}</td>
                    <td>
                      <Button variant="ghost" size="sm" onClick={() => handleSelect(item.id)}>
                        التفاصيل
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {selected && (
        <Card title="تفاصيل عملية الصرف">
          <dl className="details">
            <div>
              <dt>رقم الحالة</dt>
              <dd className="mono">{selected.caseId.slice(0, 8)}</dd>
            </div>
            <div>
              <dt>المبلغ</dt>
              <dd>{moneyFormat.format(selected.amount)}</dd>
            </div>
            <div>
              <dt>الحالة</dt>
              <dd>
                <span className={statusChipClass[selected.status]}>{statusLabels[selected.status]}</span>
              </dd>
            </div>
            {selected.isFinal !== undefined && (
              <div>
                <dt>صرف نهائي</dt>
                <dd>{selected.isFinal ? 'نعم' : 'لا'}</dd>
              </div>
            )}
            {selected.reference && (
              <div>
                <dt>مرجع التحويل</dt>
                <dd className="mono">{selected.reference}</dd>
              </div>
            )}
          </dl>

          {selected.requiresReconciliation && (
            <Alert variant="info">
              تم تنفيذ التحويل بنجاح، لكن إغلاق الحالة لم يكتمل. المبلغ محفوظ ولن يُنفَّذ التحويل مرة
              أخرى؛ يلزم إعادة محاولة إغلاق الحالة فقط.
              {selected.reconciliationReason ? ` (${selected.reconciliationReason})` : ''}
            </Alert>
          )}

          {selected.approvals.length > 0 && (
            <ul className="timeline">
              {selected.approvals.map((item) => (
                <li key={item.id}>
                  <strong>
                    {item.step === 'ManagerAuthorize' && 'اعتماد المدير'}
                    {item.step === 'AuditorCheck' && 'مراجعة المراجع'}
                    {item.step === 'TreasurerExecute' && 'تنفيذ أمين الصندوق'}
                  </strong>{' '}
                  — {item.decision === 'Approved' ? 'موافقة' : 'إرجاع'}
                  {item.comment ? `: ${item.comment}` : ''}
                </li>
              ))}
            </ul>
          )}

          {action === 'authorize' && (
            <div className="action-row">
              <Button onClick={handleAuthorize} disabled={isBusy}>
                اعتماد الصرف
              </Button>
            </div>
          )}

          {action === 'audit' && (
            <>
              <FormField
                id="audit-comment"
                label="ملاحظة المراجع (إلزامية عند الإرجاع)"
                value={comment}
                onChange={setComment}
                error={fieldError}
              />
              <div className="action-row">
                <Button onClick={handleApprove} disabled={isBusy}>
                  موافقة
                </Button>
                <Button variant="secondary" onClick={handleReturn} disabled={isBusy}>
                  إرجاع للمدير
                </Button>
              </div>
            </>
          )}

          {action === 'execute' && (
            <>
              <FormField
                id="transfer-reference"
                label="مرجع التحويل"
                value={reference}
                onChange={setReference}
                error={fieldError}
                required
              />
              <div className="action-row">
                <Button variant="accent" onClick={handleExecute} disabled={isBusy}>
                  تنفيذ الصرف
                </Button>
              </div>
            </>
          )}

          {isManager && selected.requiresReconciliation && (
            <div className="action-row">
              <Button variant="accent" onClick={handleReconcileClosure} disabled={isBusy}>
                إعادة محاولة إغلاق الحالة
              </Button>
            </div>
          )}

          {!action && !(isManager && selected.requiresReconciliation) && (
            <p className="muted">لا يوجد إجراء متاح لهذا الدور على هذه العملية في حالتها الحالية.</p>
          )}
        </Card>
      )}
    </section>
  )
}