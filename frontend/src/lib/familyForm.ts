// Family onboarding fields. Request names are UNVERIFIED (no CreateFamilyRequest in the upload);
// edit `headFields`, `memberFields` and `relationshipOptions` to match the backend.
export const headFields = ['headFullName', 'nationalId', 'phoneNumber', 'address'] as const
export type HeadField = (typeof headFields)[number]

export const memberFields = ['fullName', 'relationship', 'dateOfBirth'] as const
export type MemberField = (typeof memberFields)[number]

export const relationshipOptions = ['Spouse', 'Son', 'Daughter', 'Parent', 'Sibling', 'Other'] as const

export type HeadValues = Record<HeadField, string>
export type MemberValues = Record<MemberField, string>

export const emptyHead = (): HeadValues => ({ headFullName: '', nationalId: '', phoneNumber: '', address: '' })
export const emptyMember = (): MemberValues => ({ fullName: '', relationship: '', dateOfBirth: '' })

export type FieldError = 'required' | 'future'

export function validateHead(values: HeadValues): Partial<Record<HeadField, FieldError>> {
  const errors: Partial<Record<HeadField, FieldError>> = {}
  for (const field of headFields) if (!values[field].trim()) errors[field] = 'required'
  return errors
}

export function validateMember(values: MemberValues, now = Date.now()): Partial<Record<MemberField, FieldError>> {
  const errors: Partial<Record<MemberField, FieldError>> = {}
  for (const field of memberFields) if (!values[field].trim()) errors[field] = 'required'
  if (!errors.dateOfBirth && Date.parse(values.dateOfBirth) > now) errors.dateOfBirth = 'future'
  return errors
}

export const memberBody = (values: MemberValues) => ({
  fullName: values.fullName.trim(),
  relationship: values.relationship,
  dateOfBirth: values.dateOfBirth,
})

export const familyBody = (head: HeadValues, members: MemberValues[]) => ({
  headFullName: head.headFullName.trim(),
  nationalId: head.nationalId.trim(),
  phoneNumber: head.phoneNumber.trim(),
  address: head.address.trim(),
  members: members.map(memberBody),
})
