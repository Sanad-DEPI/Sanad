import { useCallback, useEffect, useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { Card } from '../../components/Card'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { getApiErrorMessage } from '../../services/errors'
import { getDashboardSummary } from '../../services/reportService'
import type { DashboardSummary } from '../../types/reports'

const numberFormat = new Intl.NumberFormat('ar-EG', { maximumFractionDigits: 2 })

type PeriodChoice = 'all' | 'currentMonth' | 'previousMonth' | 'custom'

const periodLabels: Record<PeriodChoice, string> = {
  all: 'الإجمالي',
  currentMonth: 'الشهر الحالي',
  previousMonth: 'الشهر السابق',
  custom: 'نطاق مخصص',
}

function formatAmount(value: number): string {
  return numberFormat.format(value)
}

function statusLabel(status: string): string {
  const labels: Record<string, string> = {
    Draft: 'مسودة',
    PendingReview: 'بانتظار المراجعة',
    Verified: 'موثّقة',
    Rejected: 'تحتاج تصحيحًا',
    Paused: 'موقوفة',
    Withdrawn: 'مسحوبة',
    Closed: 'مغلقة',
  }
  return labels[status] ?? status
}

/** UTC boundaries, matching the dashboard endpoint policy. `to` is exclusive. */
function buildRange(
  period: PeriodChoice,
  customFrom: string,
  customTo: string,
): { fromUtc?: string; toUtc?: string } {
  const now = new Date()
  if (period === 'currentMonth') {
    return {
      fromUtc: new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), 1)).toISOString(),
      toUtc: new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth() + 1, 1)).toISOString(),
    }
  }
  if (period === 'previousMonth') {
    return {
      fromUtc: new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth() - 1, 1)).toISOString(),
      toUtc: new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), 1)).toISOString(),
    }
  }
  if (period === 'custom' && customFrom && customTo) {
    const start = new Date(`${customFrom}T00:00:00.000Z`)
    const end = new Date(`${customTo}T00:00:00.000Z`)
    // The end date is inclusive in the picker, so the upper bound is the next day.
    end.setUTCDate(end.getUTCDate() + 1)
    return { fromUtc: start.toISOString(), toUtc: end.toISOString() }
  }
  return {}
}

export function ManagerReportsPanel() {
  const [period, setPeriod] = useState<PeriodChoice>('all')
  const [customFrom, setCustomFrom] = useState('')
  const [customTo, setCustomTo] = useState('')
  const [summary, setSummary] = useState<DashboardSummary | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')

  const load = useCallback(() => {
    if (period === 'custom' && (!customFrom || !customTo)) {
      setError('اختر تاريخ البداية وتاريخ النهاية للنطاق المخصص.')
      return
    }
    if (period === 'custom' && customFrom > customTo) {
      setError('تاريخ البداية يجب أن يسبق تاريخ النهاية.')
      return
    }

    const range = buildRange(period, customFrom, customTo)
    setIsLoading(true)
    setError('')
    getDashboardSummary(range.fromUtc, range.toUtc)
      .then(setSummary)
      .catch((reason: unknown) => setError(getApiErrorMessage(reason, 'تعذر تحميل إحصاءات لوحة التحكم.')))
      .finally(() => setIsLoading(false))
  }, [period, customFrom, customTo])

  useEffect(() => {
    load()
  }, [load])

  return (
    <Card title="التقارير والإحصاءات">
      <div className="reports-filters">
        <label>
          الفترة
          <select value={period} onChange={(event) => setPeriod(event.target.value as PeriodChoice)}>
            {(Object.keys(periodLabels) as PeriodChoice[]).map((choice) => (
              <option key={choice} value={choice}>
                {periodLabels[choice]}
              </option>
            ))}
          </select>
        </label>
        {period === 'custom' ? (
          <>
            <label>
              من
              <input type="date" value={customFrom} onChange={(event) => setCustomFrom(event.target.value)} />
            </label>
            <label>
              إلى
              <input type="date" value={customTo} onChange={(event) => setCustomTo(event.target.value)} />
            </label>
          </>
        ) : null}
        <Button variant="ghost" size="sm" onClick={load}>
          تحديث
        </Button>
      </div>

      {isLoading ? (
        <LoadingIndicator label="جارٍ تحميل الإحصاءات…" />
      ) : error ? (
        <>
          <Alert variant="error">{error}</Alert>
          <Button variant="ghost" size="sm" onClick={load}>
            إعادة المحاولة
          </Button>
        </>
      ) : summary ? (
        <div className="reports-summary">
          <h3>الحالات والأسر</h3>
          <dl className="reports-kpis">
            <div>
              <dt>إجمالي الأسر</dt>
              <dd>{numberFormat.format(summary.totalFamilies)}</dd>
            </div>
            <div>
              <dt>الأسر النشطة</dt>
              <dd>{numberFormat.format(summary.activeFamilies)}</dd>
            </div>
            <div>
              <dt>إجمالي الحالات</dt>
              <dd>{numberFormat.format(summary.totalCases)}</dd>
            </div>
            <div>
              <dt>بانتظار المراجعة أو الموافقة</dt>
              <dd>{numberFormat.format(summary.casesAwaitingReview)}</dd>
            </div>
            <div>
              <dt>تحتاج تصحيحًا أو إعادة تقديم</dt>
              <dd>{numberFormat.format(summary.casesRequiringCorrection)}</dd>
            </div>
            <div>
              <dt>حالات مؤهلة</dt>
              <dd>{numberFormat.format(summary.eligibleCases)}</dd>
            </div>
          </dl>
          <ul>
            {summary.casesByStatus.map((row) => (
              <li key={row.status}>
                {statusLabel(row.status)}: <bdi>{numberFormat.format(row.count)}</bdi>
              </li>
            ))}
          </ul>

          <h3>التبرعات والمدفوعات</h3>
          <dl className="reports-kpis">
            <div>
              <dt>تبرعات ناجحة</dt>
              <dd>
                {numberFormat.format(summary.donations.succeededCount)} —{' '}
                {formatAmount(summary.donations.succeededAmount)}
              </dd>
            </div>
            <div>
              <dt>تبرعات ضيوف</dt>
              <dd>
                {numberFormat.format(summary.donations.guestCount)} —{' '}
                {formatAmount(summary.donations.guestAmount)}
              </dd>
            </div>
            <div>
              <dt>مدفوعات قيد الانتظار</dt>
              <dd>
                {numberFormat.format(summary.donations.pendingCount)} —{' '}
                {formatAmount(summary.donations.pendingAmount)}
              </dd>
            </div>
            <div>
              <dt>مدفوعات فاشلة أو منتهية</dt>
              <dd>
                {numberFormat.format(summary.donations.failedCount)} —{' '}
                {formatAmount(summary.donations.failedAmount)}
              </dd>
            </div>
            <div>
              <dt>طلبات استرداد معلقة</dt>
              <dd>{numberFormat.format(summary.donations.refundRequestedCount)}</dd>
            </div>
            <div>
              <dt>مبالغ مستردة</dt>
              <dd>
                {numberFormat.format(summary.donations.refundedCount)} —{' '}
                {formatAmount(summary.donations.refundedAmount)}
              </dd>
            </div>
          </dl>

          <h3>التمويل والتخصيص</h3>
          <dl className="reports-kpis">
            <div>
              <dt>إجمالي الأموال المتاحة</dt>
              <dd>{formatAmount(summary.allocations.totalFunds)}</dd>
            </div>
            <div>
              <dt>مبالغ مخصصة</dt>
              <dd>{formatAmount(summary.allocations.totalAllocated)}</dd>
            </div>
            <div>
              <dt>مبالغ غير مخصصة</dt>
              <dd>{formatAmount(summary.allocations.unallocatedAmount)}</dd>
            </div>
            <div>
              <dt>مبالغ مستهلكة</dt>
              <dd>{formatAmount(summary.allocations.consumedAmount)}</dd>
            </div>
            <div>
              <dt>مخصصات محجوزة</dt>
              <dd>{formatAmount(summary.allocations.reservedAmount)}</dd>
            </div>
            <div>
              <dt>احتياجات ممولة بالكامل</dt>
              <dd>{numberFormat.format(summary.specificNeeds.fullyFundedCount)}</dd>
            </div>
            <div>
              <dt>احتياجات ممولة جزئيًا</dt>
              <dd>{numberFormat.format(summary.specificNeeds.partiallyFundedCount)}</dd>
            </div>
            <div>
              <dt>احتياجات غير ممولة</dt>
              <dd>{numberFormat.format(summary.specificNeeds.unfundedCount)}</dd>
            </div>
          </dl>

          <h3>عمليات الصرف</h3>
          <dl className="reports-kpis">
            <div>
              <dt>مدفوعات منفذة</dt>
              <dd>
                {numberFormat.format(summary.payouts.executed)} —{' '}
                {formatAmount(summary.payouts.executedAmount)}
              </dd>
            </div>
            <div>
              <dt>بانتظار الاعتماد</dt>
              <dd>
                {numberFormat.format(summary.payouts.requested + summary.payouts.authorized)}
              </dd>
            </div>
            <div>
              <dt>بانتظار التنفيذ</dt>
              <dd>{numberFormat.format(summary.payouts.auditApproved)}</dd>
            </div>
            <div>
              <dt>مدفوعات فاشلة</dt>
              <dd>{numberFormat.format(summary.payouts.failed)}</dd>
            </div>
            <div>
              <dt>تحتاج تسوية</dt>
              <dd>{numberFormat.format(summary.payouts.requiresReconciliationCount)}</dd>
            </div>
          </dl>

          <h3>نظرة تشغيلية</h3>
          <ul>
            <li>حالات بانتظار المراجعة: {numberFormat.format(summary.operational.pendingCaseReviews)}</li>
            <li>مستندات بانتظار المراجعة: {numberFormat.format(summary.operational.pendingDocumentReviews)}</li>
            <li>احتياجات مفتوحة: {numberFormat.format(summary.operational.pendingNeedsCount)}</li>
            <li>طلبات صرف بانتظار الموافقة: {numberFormat.format(summary.operational.pendingPayoutApprovals)}</li>
            <li>
              صرف يحتاج تسوية: {numberFormat.format(summary.operational.payoutsRequiringReconciliation)}
            </li>
            <li>إشعارات فاشلة: {numberFormat.format(summary.operational.failedNotifications)}</li>
            <li>سجلات التدقيق: {numberFormat.format(summary.auditLogs.totalCount)}</li>
          </ul>

          <p className="muted">
            جميع الأرقام محسوبة من البيانات المحفوظة. الفترة تُحسب بتوقيت UTC. لا تتوفر تقارير PDF أو
            تنزيل الملفات في هذا الإصدار.
          </p>
        </div>
      ) : null}
    </Card>
  )
}
