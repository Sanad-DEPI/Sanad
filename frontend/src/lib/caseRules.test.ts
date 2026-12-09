import { describe, expect, it } from 'vitest'
import { canEditSurvey, canReturnToDraft, canSubmitCase, canWithdrawCase, isActiveCase } from './caseRules'

describe('case rules', () => {
  it('lets a Draft be edited and submitted only', () => {
    expect(canEditSurvey('Draft')).toBe(true)
    expect(canSubmitCase('Draft')).toBe(true)
    expect(canEditSurvey('PendingReview')).toBe(false)
    expect(canSubmitCase('Approved')).toBe(false)
  })

  it('offers return-to-draft only for Rejected cases', () => {
    expect(canReturnToDraft('Rejected')).toBe(true)
    expect(canReturnToDraft('Draft')).toBe(false)
    expect(canReturnToDraft('PendingReview')).toBe(false)
  })

  it('offers withdrawal for submitted cases, never for Draft, Rejected or Withdrawn', () => {
    expect(canWithdrawCase('PendingReview')).toBe(true)
    expect(canWithdrawCase('Approved')).toBe(true)
    expect(canWithdrawCase('Draft')).toBe(false)
    expect(canWithdrawCase('Rejected')).toBe(false)
    expect(canWithdrawCase('Withdrawn')).toBe(false)
    expect(canWithdrawCase(null)).toBe(false)
  })

  it('does not count Rejected or Withdrawn cases as active', () => {
    expect(isActiveCase('Draft')).toBe(true)
    expect(isActiveCase('Pending review')).toBe(true)
    expect(isActiveCase('Withdrawn')).toBe(false)
    expect(isActiveCase('Rejected')).toBe(false)
  })

  it('treats spacing and case in status text the same way', () => {
    expect(canSubmitCase('draft')).toBe(true)
    expect(canWithdrawCase('pending_review')).toBe(true)
  })
})
