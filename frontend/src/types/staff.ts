import { asRecord, num, str } from '../lib/dto'

// Staff-facing response shapes. DTO files were not in the upload, so names are read tolerantly;
// fix any mismatch in these normalizers only.

/** Needs as the Field Officer sees them: price and funding are read-only. */
export interface OfficerNeed {
  id: string
  description: string | null
  category: string | null
  estimatedPrice: number | null
  fundedAmount: number | null
  status: string | null
}

/**
 * Needs as the Document Reviewer sees them. The type has NO price, funded-amount or funding
 * fields on purpose (brief, section 6, rule 2): the normalizer never reads them, so they
 * can never reach the screen even if the backend ever sent them.
 */
export interface ReviewerNeed {
  id: string
  description: string | null
  category: string | null
  partialSuitable: boolean | null
  partialReason: string | null
}

export function normalizeOfficerNeed(raw: unknown): OfficerNeed {
  const r = asRecord(raw)
  return {
    id: String(r.id ?? r.needId ?? ''),
    description: str(r, ['description', 'title', 'name']),
    category: str(r, ['category', 'needCategory']),
    estimatedPrice: num(r, ['estimatedPrice', 'assessedPrice', 'price']),
    fundedAmount: num(r, ['fundedAmount', 'amountFunded']),
    status: str(r, ['status', 'fundingStatus']),
  }
}

export function normalizeReviewerNeed(raw: unknown): ReviewerNeed {
  const r = asRecord(raw)
  const flag = [r.isPartialAssistanceSuitable, r.partialAssistanceSuitable, r.isSuitable, r.partialAssistance].find(
    (value) => typeof value === 'boolean',
  )
  return {
    id: String(r.id ?? r.needId ?? ''),
    description: str(r, ['description', 'title', 'name']),
    category: str(r, ['category', 'needCategory']),
    partialSuitable: typeof flag === 'boolean' ? flag : null,
    partialReason: str(r, ['partialAssistanceReason', 'partialAssistanceNote', 'reason']),
  }
}
