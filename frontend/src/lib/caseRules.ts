// Which actions the UI offers for a case status. The backend stays authoritative: these rules
// only avoid offering buttons the workflow is known to refuse (brief: Draft edit/submit,
// Rejected -> return to draft, submitted cases can be withdrawn before payout).
const norm = (status: string | null) => (status ?? '').replace(/[\s_-]/g, '').toLowerCase()

export const isDraft = (status: string | null) => norm(status) === 'draft'
export const canEditSurvey = isDraft
export const canSubmitCase = isDraft
export const canReturnToDraft = (status: string | null) => norm(status) === 'rejected'

const closed = ['draft', 'rejected', 'withdrawn']
export const canWithdrawCase = (status: string | null) => status !== null && !closed.includes(norm(status))

/** A family may have only one active case; rejected and withdrawn cases no longer block a new one. */
export const isActiveCase = (status: string | null) => !['rejected', 'withdrawn'].includes(norm(status))
