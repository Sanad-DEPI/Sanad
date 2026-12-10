import { asRecord, str, type Dto } from '../lib/dto'
import { emptySurvey, surveyFieldNames, type SurveyValues } from '../lib/survey'

export interface FamilyMember {
  id: string
  fullName: string | null
  relationship: string | null
  dateOfBirth: string | null
}

export interface Family {
  id: string
  headFullName: string | null
  phoneNumber: string | null
  address: string | null
  governorate: string | null
  isActive: boolean
  members: FamilyMember[]
}

export interface CaseEvent {
  label: string | null
  comment: string | null
  atUtc: string | null
}

export interface CaseApproval {
  step: string | null
  decision: string | null
  comment: string | null
  atUtc: string | null
}

export interface CaseItem {
  id: string
  status: string | null
  createdAtUtc: string | null
  submittedAtUtc: string | null
  statusNote: string | null
  fieldAssessmentApproved?: boolean | null
}

export interface CaseDetail extends CaseItem {
  survey: SurveyValues
  history: CaseEvent[]
  approvals: CaseApproval[]
}

export interface CaseDocument {
  id: string
  type: string | null
  status: string | null
  rejectionReason: string | null
  uploadedAtUtc: string | null
  fileName: string | null
  familyMemberId: string | null
}

const list = (value: unknown): unknown[] => (Array.isArray(value) ? value : [])

export function normalizeMember(raw: unknown): FamilyMember {
  const r = asRecord(raw)
  return {
    id: String(r.id ?? r.memberId ?? ''),
    fullName: str(r, ['fullName', 'name']),
    relationship: str(r, ['relationship', 'relation']),
    dateOfBirth: str(r, ['dateOfBirth', 'birthDate']),
  }
}

export function normalizeFamily(raw: unknown): Family {
  const r = asRecord(raw)
  const head = asRecord(r.head ?? r.headOfFamily)
  const pick = (names: string[]) => str(r, names) ?? str(head, names)
  const active = r.isActive ?? r.active
  const deactivated = r.isDeactivated ?? r.deactivated ?? r.isDeleted
  return {
    id: String(r.id ?? r.familyId ?? ''),
    headFullName: pick(['headFullName', 'headName', 'headOfFamilyName', 'fullName', 'name']),
    phoneNumber: pick(['phoneNumber', 'phone']),
    address: pick(['address']),
    governorate: pick(['governorate']),
    isActive: typeof active === 'boolean' ? active : typeof deactivated === 'boolean' ? !deactivated : true,
    members: list(r.members ?? r.familyMembers).map(normalizeMember),
  }
}

function normalizeSurvey(r: Dto): SurveyValues {
  const source = { ...r, ...asRecord(r.survey) }
  const values = emptySurvey()
  for (const name of surveyFieldNames) {
    const value = source[name]
    if (typeof value === 'number') values[name] = String(value)
    else if (typeof value === 'string') values[name] = value
  }
  return values
}

export function normalizeCase(raw: unknown): CaseItem {
  const r = asRecord(raw)
  return {
    id: String(r.id ?? r.caseId ?? ''),
    status: str(r, ['status']),
    createdAtUtc: str(r, ['createdAtUtc', 'createdAt']),
    submittedAtUtc: str(r, ['submittedAtUtc', 'submittedAt']),
    statusNote: str(r, ['statusReason', 'statusNote', 'rejectionReason', 'comment']),
    fieldAssessmentApproved: typeof r.fieldAssessmentApproved === 'boolean' ? r.fieldAssessmentApproved : null,
  }
}

export function normalizeCaseDetail(raw: unknown): CaseDetail {
  const r = asRecord(raw)
  return {
    ...normalizeCase(raw),
    survey: normalizeSurvey(r),
    history: list(r.statusHistory ?? r.history).map((item) => {
      const e = asRecord(item)
      return { label: str(e, ['status', 'toStatus', 'newStatus']), comment: str(e, ['comment', 'reason']), atUtc: str(e, ['changedAtUtc', 'createdAtUtc', 'atUtc', 'date']) }
    }),
    approvals: list(r.approvals ?? r.approvalHistory).map((item) => {
      const e = asRecord(item)
      return { step: str(e, ['step']), decision: str(e, ['decision', 'outcome']), comment: str(e, ['comment']), atUtc: str(e, ['decidedAtUtc', 'createdAtUtc', 'atUtc', 'date']) }
    }),
  }
}

export function normalizeDocument(raw: unknown): CaseDocument {
  const r = asRecord(raw)
  return {
    id: String(r.id ?? r.documentId ?? ''),
    type: str(r, ['type', 'documentType']),
    status: str(r, ['status', 'reviewStatus']),
    rejectionReason: str(r, ['rejectionReason', 'reason']),
    uploadedAtUtc: str(r, ['uploadedAtUtc', 'createdAtUtc', 'uploadedAt']),
    fileName: str(r, ['fileName', 'originalFileName']),
    familyMemberId: str(r, ['familyMemberId']),
  }
}

