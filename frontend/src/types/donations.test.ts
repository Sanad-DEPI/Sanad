import { describe, expect, it } from 'vitest'
import { normalizeCheckout, normalizeDonation, normalizeReceipt } from './donations'

describe('donation normalizers', () => {
  it('reads the guest checkout identifiers and payment link', () => {
    const result = normalizeCheckout({ donationId: 'd1', receiptToken: 't1', paymentUrl: 'https://pay.example/x', amount: 100, fee: 2.5, currency: 'EGP' })
    expect(result).toMatchObject({ donationId: 'd1', receiptToken: 't1', paymentUrl: 'https://pay.example/x', fee: 2.5 })
  })

  it('tolerates missing optional fields', () => {
    expect(normalizeDonation({ id: 'x' })).toMatchObject({ id: 'x', amount: null, status: null, categoryName: null })
    expect(normalizeReceipt({ receiptNumber: 'R-1' }).organization).toEqual([])
  })

  it('collects organization lines', () => {
    expect(normalizeReceipt({ organization: { name: 'SANAD', address: 'Cairo' } }).organization).toEqual(['SANAD', 'Cairo'])
  })
})
