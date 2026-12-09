import type { PayoutMethod, PayoutStatus } from '../../types/payout'

export const statusLabels: Record<PayoutStatus, string> = {
  Requested: 'مطلوب',
  Authorized: 'معتمد من المدير',
  AuditApproved: 'تمت موافقة المراجع',
  Returned: 'مُرجَع',
  Executed: 'تم التنفيذ',
  Failed: 'فشل',
}

export const statusChipClass: Record<PayoutStatus, string> = {
  Requested: 'chip chip--secondary',
  Authorized: 'chip',
  AuditApproved: 'chip chip--accent',
  Returned: 'chip chip--danger',
  Executed: 'chip chip--success',
  Failed: 'chip chip--danger',
}

export const methodLabels: Record<PayoutMethod, string> = {
  Bank: 'تحويل بنكي',
  Wallet: 'محفظة إلكترونية',
  Cash: 'نقدًا',
}

export const roleLabels: Record<string, string> = {
  Manager: 'المدير',
  PayoutAuditor: 'مراجع الصرف',
  Treasurer: 'أمين الصندوق',
}
