// Remembers the donation being paid so the payment-return page can confirm it.
// Session storage only: the guest receipt token must not outlive the browser tab.
const key = 'sanad.pendingDonation'

export interface PendingDonation {
  kind: 'guest' | 'donor'
  donationId: string
  receiptToken?: string
}

export function savePendingDonation(value: PendingDonation): void {
  try {
    window.sessionStorage.setItem(key, JSON.stringify(value))
  } catch {
    // Without storage the return page falls back to query parameters.
  }
}

export function readPendingDonation(): PendingDonation | null {
  try {
    const raw = window.sessionStorage.getItem(key)
    if (!raw) return null
    const parsed = JSON.parse(raw) as Partial<PendingDonation>
    if (typeof parsed.donationId !== 'string') return null
    return { kind: parsed.kind === 'guest' ? 'guest' : 'donor', donationId: parsed.donationId, receiptToken: parsed.receiptToken }
  } catch {
    return null
  }
}

export function clearPendingDonation(): void {
  try {
    window.sessionStorage.removeItem(key)
  } catch {
    // ignore
  }
}
