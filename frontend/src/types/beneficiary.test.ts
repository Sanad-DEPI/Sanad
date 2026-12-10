import { describe, expect, it } from 'vitest'
import { normalizeCase, normalizeCaseDetail, normalizeDocument, normalizeFamily } from './beneficiary'

describe('beneficiary normalizers', () => {
  it('reads a family with nested head and members, defaulting to active', () => {
    const family = normalizeFamily({
      id: 'f1',
      head: { fullName: 'Sara', nationalId: '123' },
      phone: '0100',
      governorate: 'القاهرة',
      members: [{ id: 'm1', fullName: 'Omar', relationship: 'Son', dateOfBirth: '2015-01-01' }],
    })
    expect(family.headFullName).toBe('Sara')
    expect(family.governorate).toBe('القاهرة')
    expect(family.isActive).toBe(true)
    expect(family.members[0].relationship).toBe('Son')
  })

  it('reads the deactivated state from either flag', () => {
    expect(normalizeFamily({ id: 'f', isActive: false }).isActive).toBe(false)
    expect(normalizeFamily({ id: 'f', isDeactivated: true }).isActive).toBe(false)
  })

  it('reads a flat or nested survey and tolerates missing history', () => {
    const flat = normalizeCaseDetail({ id: 'c1', status: 'Draft', monthlyIncome: 2000, housingType: 'Owned' })
    expect(flat.survey.monthlyIncome).toBe('2000')
    expect(flat.survey.housingType).toBe('Owned')
    expect(flat.history).toEqual([])
    const nested = normalizeCaseDetail({ id: 'c1', survey: { familySize: 4 } })
    expect(nested.survey.familySize).toBe('4')
  })

  it('reads status history and approvals', () => {
    const detail = normalizeCaseDetail({
      id: 'c1',
      statusHistory: [{ status: 'PendingReview', changedAtUtc: '2026-12-01T10:00:00Z' }],
      approvals: [{ step: 'DocumentVerification', decision: 'Approved', comment: 'ok' }],
    })
    expect(detail.history[0].label).toBe('PendingReview')
    expect(detail.approvals[0]).toMatchObject({ step: 'DocumentVerification', decision: 'Approved', comment: 'ok' })
  })

  it('reads the reviewer field-assessment readiness flag', () => {
    expect(normalizeCase({ id: 'c1', fieldAssessmentApproved: false }).fieldAssessmentApproved).toBe(false)
    expect(normalizeCase({ id: 'c2' }).fieldAssessmentApproved).toBeNull()
  })

  it('reads a document with its rejection reason', () => {
    const doc = normalizeDocument({ id: 'd1', type: 'ID', status: 'Rejected', rejectionReason: 'Blurry', fileName: 'id.jpg' })
    expect(doc).toMatchObject({ id: 'd1', type: 'ID', status: 'Rejected', rejectionReason: 'Blurry' })
  })
})
