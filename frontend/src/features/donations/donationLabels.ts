import type { DonationStatus } from '../../types/donation'

export const donationStatusLabels: Record<DonationStatus, string> = {
  Pending: 'بانتظار الدفع',
  Succeeded: 'مؤكد',
  Failed: 'فشل',
  RefundPending: 'استرداد قيد التنفيذ',
  RefundReview: 'استرداد يحتاج مراجعة',
  Refunded: 'مسترد',
}

export const donationStatusTone: Record<DonationStatus, string> = {
  Pending: 'info',
  Succeeded: 'success',
  Failed: 'danger',
  RefundPending: 'warning',
  RefundReview: 'warning',
  Refunded: 'muted',
}
