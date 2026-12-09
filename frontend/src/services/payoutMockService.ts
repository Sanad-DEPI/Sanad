import type { Payout, PayoutApproval, PayoutApprovalDecision } from '../types/payout'

// PROTOTYPE ONLY. No payout API exists yet and endpoint paths are not approved.
// This in-memory service lets the UI be tried; replace it with Axios calls through
// `api` once the Module 4 API contract is approved.

const wait = () => new Promise((resolve) => setTimeout(resolve, 100))

function approval(
  step: PayoutApproval['step'],
  actorId: string,
  decision: PayoutApprovalDecision,
  comment: string | null = null,
): PayoutApproval {
  return {
    id: crypto.randomUUID(),
    step,
    actorId,
    decision,
    comment,
    decidedAt: new Date().toISOString(),
  }
}

function seed(): Payout[] {
  return [
    {
      id: '11111111-0000-0000-0000-000000000001',
      caseId: 'a1b2c3d4-0000-0000-0000-000000000001',
      amount: 1500,
      status: 'Requested',
      method: 'Cash',
      reference: null,
      createdAt: '2026-11-20T09:00:00Z',
      executedAt: null,
      approvals: [],
    },
    {
      id: '11111111-0000-0000-0000-000000000002',
      caseId: 'a1b2c3d4-0000-0000-0000-000000000002',
      amount: 2400,
      status: 'Authorized',
      method: 'Bank',
      reference: null,
      createdAt: '2026-11-21T10:30:00Z',
      executedAt: null,
      approvals: [approval('ManagerAuthorize', 'seed-manager', 'Approved')],
    },
    {
      id: '11111111-0000-0000-0000-000000000003',
      caseId: 'a1b2c3d4-0000-0000-0000-000000000003',
      amount: 800,
      status: 'AuditApproved',
      method: 'Wallet',
      reference: null,
      createdAt: '2026-11-22T12:00:00Z',
      executedAt: null,
      approvals: [
        approval('ManagerAuthorize', 'seed-manager', 'Approved'),
        approval('AuditorCheck', 'seed-auditor', 'Approved'),
      ],
    },
    {
      id: '11111111-0000-0000-0000-000000000004',
      caseId: 'a1b2c3d4-0000-0000-0000-000000000004',
      amount: 3200,
      status: 'Executed',
      method: 'Bank',
      reference: 'TRX-0001',
      createdAt: '2026-11-18T08:00:00Z',
      executedAt: '2026-11-19T14:00:00Z',
      approvals: [
        approval('ManagerAuthorize', 'seed-manager', 'Approved'),
        approval('AuditorCheck', 'seed-auditor', 'Approved'),
        approval('TreasurerExecute', 'seed-treasurer', 'Approved'),
      ],
    },
    {
      id: '11111111-0000-0000-0000-000000000005',
      caseId: 'a1b2c3d4-0000-0000-0000-000000000005',
      amount: 5000,
      status: 'Returned',
      method: 'Bank',
      reference: null,
      createdAt: '2026-11-19T11:00:00Z',
      executedAt: null,
      approvals: [
        approval('ManagerAuthorize', 'seed-manager', 'Approved'),
        approval('AuditorCheck', 'seed-auditor', 'Returned', 'المبلغ يتجاوز الحد المعتمد للحالة.'),
      ],
    },
  ]
}

let payouts: Payout[] = seed()

export function resetPayoutMock() {
  payouts = seed()
}

function find(id: string): Payout {
  const payout = payouts.find((item) => item.id === id)
  if (!payout) {
    throw new Error('عملية الصرف غير موجودة.')
  }
  return payout
}

// FR-ROLE-11: one user may not perform more than one approval step of the same payout.
function assertNewActor(payout: Payout, actorId: string) {
  if (payout.approvals.some((item) => item.actorId === actorId)) {
    throw new Error('لا يمكن لنفس المستخدم تنفيذ أكثر من خطوة في نفس عملية الصرف.')
  }
}

function assertStatus(payout: Payout, expected: Payout['status']) {
  if (payout.status !== expected) {
    throw new Error('حالة عملية الصرف لا تسمح بهذا الإجراء.')
  }
}

export async function listPayouts(): Promise<Payout[]> {
  await wait()
  return payouts.map((item) => ({ ...item, approvals: [...item.approvals] }))
}

export async function authorizePayout(id: string, actorId: string): Promise<void> {
  await wait()
  const payout = find(id)
  assertStatus(payout, 'Requested')
  assertNewActor(payout, actorId)
  payout.approvals.push(approval('ManagerAuthorize', actorId, 'Approved'))
  payout.status = 'Authorized'
}

export async function auditPayout(
  id: string,
  actorId: string,
  decision: PayoutApprovalDecision,
  comment: string,
): Promise<void> {
  await wait()
  const payout = find(id)
  assertStatus(payout, 'Authorized')
  assertNewActor(payout, actorId)
  if (decision === 'Returned' && !comment.trim()) {
    throw new Error('سبب الإرجاع مطلوب.')
  }
  payout.approvals.push(approval('AuditorCheck', actorId, decision, comment.trim() || null))
  payout.status = decision === 'Approved' ? 'AuditApproved' : 'Returned'
}

export async function executePayout(id: string, actorId: string, reference: string): Promise<void> {
  await wait()
  const payout = find(id)
  assertStatus(payout, 'AuditApproved')
  assertNewActor(payout, actorId)
  if (!reference.trim()) {
    throw new Error('مرجع التحويل مطلوب.')
  }
  payout.approvals.push(approval('TreasurerExecute', actorId, 'Approved'))
  payout.reference = reference.trim()
  payout.executedAt = new Date().toISOString()
  payout.status = 'Executed'
}
