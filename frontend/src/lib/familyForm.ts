export const headFields = ['headFullName', 'phoneNumber', 'address', 'governorate'] as const
export type HeadField = (typeof headFields)[number]

export const memberFields = ['fullName', 'nationalId', 'relationship', 'dateOfBirth', 'gender', 'isProvider', 'isHouseholdHead'] as const
export type MemberField = (typeof memberFields)[number]

export const relationshipOptions = ['Spouse', 'Son', 'Daughter', 'Parent', 'Sibling', 'Other'] as const
export const genderOptions = ['Male', 'Female'] as const

export type HeadValues = Record<HeadField, string>
export interface MemberValues {
  fullName: string
  nationalId: string
  relationship: string
  dateOfBirth: string
  gender: string
  isProvider: boolean
  isHouseholdHead: boolean
}

export const emptyHead = (): HeadValues => ({ headFullName: '', phoneNumber: '', address: '', governorate: '' })
export const emptyMember = (): MemberValues => ({
  fullName: '',
  nationalId: '',
  relationship: '',
  dateOfBirth: '',
  gender: '',
  isProvider: false,
  isHouseholdHead: false,
})

export type FieldError = 'required' | 'future' | 'adultIdRequired'
export type OnboardingMembersError = 'membersRequired' | 'householdHeadRequired' | 'householdHeadNameMismatch'

export function validateHead(values: HeadValues): Partial<Record<HeadField, FieldError>> {
  const errors: Partial<Record<HeadField, FieldError>> = {}
  for (const field of headFields) if (!values[field].trim()) errors[field] = 'required'
  return errors
}

export function validateMember(values: MemberValues, now = Date.now()): Partial<Record<MemberField, FieldError>> {
  const errors: Partial<Record<MemberField, FieldError>> = {}
  if (!values.fullName.trim()) errors.fullName = 'required'
  if (!values.isHouseholdHead && !values.relationship.trim()) errors.relationship = 'required'
  if (!values.dateOfBirth.trim()) errors.dateOfBirth = 'required'
  if (!values.gender.trim()) errors.gender = 'required'

  if (values.dateOfBirth && Date.parse(values.dateOfBirth) > now) {
    errors.dateOfBirth = 'future'
  } else if (values.dateOfBirth && !values.nationalId.trim() && isAdult(values.dateOfBirth, now)) {
    errors.nationalId = 'adultIdRequired'
  }

  return errors
}

export const memberBody = (values: MemberValues) => ({
  fullName: values.fullName.trim(),
  nationalId: values.nationalId.trim() || null,
  birthDate: values.dateOfBirth,
  gender: values.gender === 'Male' ? 'ذكر' : values.gender === 'Female' ? 'أنثى' : values.gender,
  relation: values.isHouseholdHead ? 'رب الأسرة' : values.relationship,
  isProvider: values.isProvider,
  isHouseholdHead: values.isHouseholdHead,
})

export const familyBody = (head: HeadValues, members: MemberValues[]) => ({
  headFullName: head.headFullName.trim(),
  phone: head.phoneNumber.trim(),
  address: head.address.trim(),
  governorate: head.governorate.trim(),
  members: members.map(memberBody),
})

export function validateOnboardingMembers(
  headFullName: string,
  members: MemberValues[],
): OnboardingMembersError | null {
  if (members.length === 0) return 'membersRequired'

  const householdHeads = members.filter((member) => member.isHouseholdHead)
  if (householdHeads.length !== 1) return 'householdHeadRequired'
  if (householdHeads[0].fullName.trim() !== headFullName.trim()) return 'householdHeadNameMismatch'

  return null
}

function isAdult(dateOfBirth: string, now: number): boolean {
  const birthDate = new Date(`${dateOfBirth}T00:00:00Z`)
  if (Number.isNaN(birthDate.getTime())) return false

  const today = new Date(now)
  let age = today.getUTCFullYear() - birthDate.getUTCFullYear()
  const beforeBirthday =
    today.getUTCMonth() < birthDate.getUTCMonth() ||
    (today.getUTCMonth() === birthDate.getUTCMonth() && today.getUTCDate() < birthDate.getUTCDate())
  if (beforeBirthday) age--

  return age >= 18
}
