import { asRecord, num, str, type Dto } from '../lib/dto'

export interface DonationCategory {
  id: string
  name: { ar: string | null; en: string | null; plain: string | null }
}

export interface Donation {
  id: string
  amount: number | null
  fee: number | null
  currency: string | null
  status: string | null
  categoryName: string | null
  createdAtUtc: string | null
  expiresAtUtc: string | null
  receiptNumber: string | null
}

export interface DonationReceipt {
  receiptNumber: string | null
  purpose: string | null
  amount: number | null
  fee: number | null
  currency: string | null
  status: string | null
  dateUtc: string | null
  organization: string[]
}

export interface CheckoutResult {
  donationId: string
  receiptToken: string | null
  paymentUrl: string | null
  amount: number | null
  fee: number | null
  currency: string | null
  expiresAtUtc: string | null
}

export function normalizeCategory(raw: unknown): DonationCategory {
  const r = asRecord(raw)
  return {
    id: String(r.id ?? r.categoryId ?? ''),
    name: { ar: str(r, ['nameAr', 'arabicName']), en: str(r, ['nameEn', 'englishName']), plain: str(r, ['name', 'title']) },
  }
}

export function normalizeDonation(raw: unknown): Donation {
  const r = asRecord(raw)
  const category = asRecord(r.category)
  return {
    id: String(r.id ?? r.donationId ?? ''),
    amount: num(r, ['amount']),
    fee: num(r, ['fee', 'feeAmount']),
    currency: str(r, ['currency']),
    status: str(r, ['status']),
    categoryName: str(r, ['categoryName', 'purpose']) ?? str(category, ['name', 'nameAr', 'nameEn']),
    createdAtUtc: str(r, ['createdAtUtc', 'createdAt', 'date']),
    expiresAtUtc: str(r, ['expiresAtUtc', 'expiresAt', 'paymentExpiresAtUtc']),
    receiptNumber: str(r, ['receiptNumber']),
  }
}

export function normalizeReceipt(raw: unknown): DonationReceipt {
  const r = asRecord(raw)
  const org: Dto = asRecord(r.organization)
  const lines = Object.values(org).filter((value): value is string => typeof value === 'string' && value.length > 0)
  const orgName = str(r, ['organizationName'])
  return {
    receiptNumber: str(r, ['receiptNumber']),
    purpose: str(r, ['purpose', 'categoryName']),
    amount: num(r, ['amount']),
    fee: num(r, ['fee', 'feeAmount']),
    currency: str(r, ['currency']),
    status: str(r, ['status']),
    dateUtc: str(r, ['paidAtUtc', 'createdAtUtc', 'issuedAtUtc', 'date']),
    organization: orgName ? [orgName, ...lines] : lines,
  }
}

export function normalizeCheckout(raw: unknown): CheckoutResult {
  const r = asRecord(raw)
  return {
    donationId: String(r.donationId ?? r.id ?? ''),
    receiptToken: str(r, ['receiptToken', 'token']),
    paymentUrl: str(r, ['paymentUrl', 'checkoutUrl', 'redirectUrl', 'paymentLink', 'url']),
    amount: num(r, ['amount']),
    fee: num(r, ['fee', 'feeAmount']),
    currency: str(r, ['currency']),
    expiresAtUtc: str(r, ['expiresAtUtc', 'expiresAt', 'paymentExpiresAtUtc']),
  }
}
