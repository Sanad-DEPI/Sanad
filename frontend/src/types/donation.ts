export type DonationStatus = 'Pending' | 'Succeeded' | 'Failed' | 'RefundPending' | 'RefundReview' | 'Refunded'

export interface DonationCategory {
  id: string
  name: string
}

// The API returns the category as a name, not an id-only list entry.
// Guest donations have a null donorId and categoryId (general fund only).
export interface Donation {
  id: string
  donorId: string | null
  categoryId: string | null
  categoryName: string
  amount: number
  feeAmount: number
  currency: string
  status: DonationStatus
  createdAt: string
  confirmedAt: string | null
}

export interface CreateDonationInput {
  categoryId: string
  amount: number
}

export interface CreateDonationResult {
  donationId: string
  paymentUrl: string
  amount: number
  feeAmount: number
  currency: string
  expiresAt: string
}

export interface GuestDonationInput {
  amount: number
  receiptEmail: string
}

export interface GuestDonationResult extends CreateDonationResult {
  receiptToken: string
}

export interface DonationReceipt {
  donationId: string
  receiptNumber: string
  donorDisplayName: string
  purpose: string
  amount: number
  feeAmount: number
  currency: string
  status: DonationStatus
  createdAt: string
  confirmedAt: string | null
  organizationName: string
}

export interface ResolveRefundInput {
  confirmedRefunded: boolean
  reason: string
}
