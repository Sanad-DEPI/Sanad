export interface ScoringRuleSet {
  id: string
  version: number
  weightFinancial: number
  weightSocial: number
  weightHealth: number
  weightEducation: number
  povertyThreshold: number
  waitLambda: number
  waitMaxDays: number
  baseScoreThreshold: number
  pointTablesJson: string
  isActive: boolean
  reviewedById: string | null
  reviewedAt: string | null
  reviewOutcome: string | null
  reviewComments: string | null
  approvedById: string | null
  approvedAt: string | null
  activatedById: string | null
  activatedAt: string | null
  createdById: string
  createdAt: string
}

export interface CreateScoringRuleSetRequest {
  weightFinancial: number
  weightSocial: number
  weightHealth: number
  weightEducation: number
  povertyThreshold: number
  waitLambda: number
  waitMaxDays: number
  pointTablesJson: string
}

export const ScoringReviewOutcome = {
  Approved: 'Approved',
  Rejected: 'Rejected',
} as const
