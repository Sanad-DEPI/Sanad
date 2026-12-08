export interface DashboardPeriod {
  fromUtc: string | null
  toUtc: string | null
}

export interface CaseStatusCount {
  status: string
  count: number
}

export interface DonationSummary {
  totalCount: number
  succeededCount: number
  pendingCount: number
  failedCount: number
  refundRequestedCount: number
  refundedCount: number
  succeededAmount: number
  pendingAmount: number
  failedAmount: number
  refundedAmount: number
  guestCount: number
  guestAmount: number
}

export interface AllocationSummary {
  totalFunds: number
  totalAllocated: number
  allocationCount: number
  consumedAmount: number
  reservedAmount: number
  unallocatedAmount: number
}

export interface PayoutSummary {
  totalCount: number
  requested: number
  authorized: number
  auditApproved: number
  executed: number
  returned: number
  failed: number
  cancelled: number
  requiresReconciliationCount: number
  executedAmount: number
}

export interface NeedSummary {
  openCount: number
  fundedCount: number
  purchasedCount: number
  closedCount: number
  fullyFundedCount: number
  partiallyFundedCount: number
  unfundedCount: number
  estimatedTotal: number
  fundedTotal: number
}

export interface DocumentSummary {
  totalCount: number
  pendingReviewCount: number
  verifiedCount: number
  rejectedCount: number
}

export interface NotificationSummary {
  queuedCount: number
  sentCount: number
  failedCount: number
}

export interface AuditSummary {
  totalCount: number
}

export interface OperationalSummary {
  pendingCaseReviews: number
  pendingDocumentReviews: number
  pendingNeedsCount: number
  pendingPayoutApprovals: number
  payoutsRequiringReconciliation: number
  failedNotifications: number
}

export interface DashboardSummary {
  generatedAtUtc: string
  period: DashboardPeriod
  totalFamilies: number
  activeFamilies: number
  totalCases: number
  casesAwaitingReview: number
  casesRequiringCorrection: number
  eligibleCases: number
  casesByStatus: CaseStatusCount[]
  donations: DonationSummary
  allocations: AllocationSummary
  payouts: PayoutSummary
  specificNeeds: NeedSummary
  documents: DocumentSummary
  notifications: NotificationSummary
  operational: OperationalSummary
  auditLogs: AuditSummary
}

export interface AuditLogRow {
  id: string
  userId: string | null
  action: string
  entityName: string
  entityId: string
  oldValue: string | null
  newValue: string | null
  at: string
}

export interface NotificationRow {
  id: string
  type: string
  channel: string
  subject: string
  body: string
  status: string
  isRead: boolean
  readAt: string | null
  createdAt: string
  sentAt: string | null
  failureReason: string | null
  attempts: number
}
