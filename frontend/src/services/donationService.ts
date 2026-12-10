import { downloadBlob, http } from './api'
import {
  normalizeCategory,
  normalizeCheckout,
  normalizeDonation,
  normalizeReceipt,
  type CheckoutResult,
  type Donation,
  type DonationCategory,
  type DonationReceipt,
} from '../types/donations'

export type ReceiptLang = 'ar' | 'en'

export async function listCategories(): Promise<DonationCategory[]> {
  const list = await http.get<unknown[]>('/donation-categories')
  return list.map(normalizeCategory)
}

/** Request field names are unverified (no DTO in the upload): categoryId, amount. */
export async function createDonation(categoryId: string, amount: number, paymentMethod: string = 'card'): Promise<CheckoutResult> {
  return normalizeCheckout(await http.post('/donations', { categoryId, amount, paymentMethod }))
}

/** Request field names are unverified: amount, receiptEmail. Guests never choose a category. */
export async function createGuestDonation(amount: number, receiptEmail: string, paymentMethod: string = 'card'): Promise<CheckoutResult> {
  return normalizeCheckout(await http.post('/donations/guest', { amount, receiptEmail, paymentMethod }))
}

export async function listMyDonations(): Promise<Donation[]> {
  const list = await http.get<unknown[]>('/donations/mine')
  return list.map(normalizeDonation)
}

export async function getReceipt(donationId: string): Promise<DonationReceipt> {
  return normalizeReceipt(await http.get(`/donations/${donationId}/receipt`))
}

export async function getGuestReceipt(donationId: string, token: string): Promise<DonationReceipt> {
  return normalizeReceipt(await http.get(`/donations/guest/${donationId}/receipt`, { token }))
}

export function downloadReceiptPdf(donationId: string, lang: ReceiptLang) {
  return downloadBlob(`/donations/${donationId}/receipt/pdf`, { lang })
}

export function downloadGuestReceiptPdf(donationId: string, token: string, lang: ReceiptLang) {
  return downloadBlob(`/donations/guest/${donationId}/receipt/pdf`, { token, lang })
}

/** GET /donations?page=&pageSize= (Manager and Treasurer). The endpoint has no filter parameters. */
export async function listAllDonations(page: number, pageSize: number): Promise<Donation[]> {
  const list = await http.get<unknown[]>('/donations', { page, pageSize })
  return list.map(normalizeDonation)
}

/** POST /donations/{id}/refund (Manager only). The controller binds no body. */
export async function startRefund(donationId: string): Promise<Donation> {
  return normalizeDonation(await http.post(`/donations/${donationId}/refund`))
}

/** POST /donations/{id}/refund/resolve. Body from the brief: { confirmedRefunded, reason }. */
export async function resolveRefund(donationId: string, confirmedRefunded: boolean, reason: string): Promise<Donation> {
  return normalizeDonation(await http.post(`/donations/${donationId}/refund/resolve`, { confirmedRefunded, reason }))
}
/** POST /dev/payments/simulate (Donor, Development only: the backend answers 404 elsewhere). */
export async function simulatePayment(gatewayRef: string, succeeded: boolean, receiptToken?: string): Promise<void> {
  await http.post('/dev/payments/simulate', { gatewayRef, succeeded, receiptToken })
}
