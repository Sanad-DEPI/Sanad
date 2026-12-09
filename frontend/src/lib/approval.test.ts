import { describe, expect, it } from 'vitest'
import type { CaseApproval, CaseDocument } from '../types/beneficiary'
import { approvalSteps, canFieldOfficerEditSurvey, canRecordStep, recordedDecision, unresolvedCount } from './approval'

const approval = (step: string, decision: string | null): CaseApproval => ({ step, decision, comment: null, atUtc: null })

describe('approval rules', () => {
  it('finds the recorded decision of a step, ignoring case and separators', () => {
    const list = [approval('document_verification', 'Approved')]
    expect(recordedDecision(list, approvalSteps.documentVerification)).toBe('Approved')
    expect(recordedDecision(list, approvalSteps.fieldAssessment)).toBeNull()
  })

  it('treats a step without a decision as not recorded', () => {
    expect(recordedDecision([approval('FieldAssessment', null)], approvalSteps.fieldAssessment)).toBeNull()
  })

  it('allows recording only while PendingReview and before a decision exists', () => {
    expect(canRecordStep('PendingReview', [], approvalSteps.documentVerification)).toBe(true)
    expect(canRecordStep('Pending Review', [], approvalSteps.documentVerification)).toBe(true)
    expect(canRecordStep('Draft', [], approvalSteps.documentVerification)).toBe(false)
    expect(canRecordStep('Approved', [], approvalSteps.documentVerification)).toBe(false)
    expect(canRecordStep('PendingReview', [approval('DocumentVerification', 'Rejected')], approvalSteps.documentVerification)).toBe(false)
  })

  it('does not block the other step when one is recorded', () => {
    const list = [approval('DocumentVerification', 'Approved')]
    expect(canRecordStep('PendingReview', list, approvalSteps.fieldAssessment)).toBe(true)
  })

  it('lets the Field Officer edit the survey until the field assessment is approved', () => {
    expect(canFieldOfficerEditSurvey('PendingReview', [])).toBe(true)
    expect(canFieldOfficerEditSurvey('PendingReview', [approval('FieldAssessment', 'Rejected')])).toBe(true)
    expect(canFieldOfficerEditSurvey('PendingReview', [approval('FieldAssessment', 'Approved')])).toBe(false)
    expect(canFieldOfficerEditSurvey('Draft', [])).toBe(false)
    expect(canFieldOfficerEditSurvey('Approved', [])).toBe(false)
  })
})

describe('unresolvedCount', () => {
  const doc = (status: string | null): CaseDocument => ({ id: 'd', type: 'ID', status, rejectionReason: null, uploadedAtUtc: null, fileName: null, familyMemberId: null })
  it('counts every document that is not verified', () => {
    expect(unresolvedCount([doc('Verified'), doc('Pending'), doc('Rejected'), doc(null)])).toBe(3)
    expect(unresolvedCount([])).toBe(0)
  })
})
