import { useTranslation } from '../i18n/languageContext'
import type { TranslationKey } from '../i18n/translations/types'

const known: Record<string, { key: TranslationKey; tone: 'success' | 'warning' | 'danger' | 'neutral' }> = {
  pending: { key: 'donationStatus.pending', tone: 'warning' },
  succeeded: { key: 'donationStatus.succeeded', tone: 'success' },
  failed: { key: 'donationStatus.failed', tone: 'danger' },
  refunded: { key: 'donationStatus.refunded', tone: 'neutral' },
  expired: { key: 'donationStatus.expired', tone: 'neutral' },
  refundrequested: { key: 'donationStatus.refundRequested', tone: 'warning' },
  // Case and document workflow states (beneficiary and staff pages).
  draft: { key: 'workflowStatus.draft', tone: 'neutral' },
  pendingreview: { key: 'workflowStatus.pendingReview', tone: 'warning' },
  pendingactivation: { key: 'workflowStatus.pendingActivation', tone: 'warning' },
  approved: { key: 'workflowStatus.approved', tone: 'success' },
  rejected: { key: 'workflowStatus.rejected', tone: 'danger' },
  withdrawn: { key: 'workflowStatus.withdrawn', tone: 'neutral' },
  verified: { key: 'workflowStatus.verified', tone: 'success' },
  active: { key: 'workflowStatus.active', tone: 'success' },
  previous: { key: 'workflowStatus.previous', tone: 'neutral' },
  needsgovernance: { key: 'workflowStatus.needsGovernance', tone: 'warning' },
  // Payout workflow (UNVERIFIED names, see lib/payout.ts).
  requested: { key: 'workflowStatus.requested', tone: 'warning' },
  authorized: { key: 'workflowStatus.authorized', tone: 'warning' },
  auditapproved: { key: 'workflowStatus.auditApproved', tone: 'success' },
  executed: { key: 'workflowStatus.executed', tone: 'success' },
  returned: { key: 'workflowStatus.returned', tone: 'warning' },
  closurefailed: { key: 'workflowStatus.closureFailed', tone: 'danger' },
}

/** Maps a backend status string to a translated badge; unknown values are shown as returned. */
export function StatusBadge({ status }: { status: string | null }) {
  const { t } = useTranslation()
  if (!status) return null
  const entry = known[status.replace(/[\s_-]/g, '').toLowerCase()]
  return <span className={`badge badge--${entry?.tone ?? 'neutral'}`}>{entry ? t(entry.key) : status}</span>
}
