import { parseAmount } from './amount'

export interface NeedValues {
  description: string
  category: string
  estimatedPrice: string
}

export type NeedErrors = Partial<Record<keyof NeedValues, 'required' | 'invalidPrice'>>

export const emptyNeed = (): NeedValues => ({ description: '', category: '', estimatedPrice: '' })

/** Local checks before POST /needs/cases/{caseId}; the backend's own messages are still shown. */
export function validateNeed(values: NeedValues): NeedErrors {
  const errors: NeedErrors = {}
  if (!values.description.trim()) errors.description = 'required'
  if (!values.category.trim()) errors.category = 'required'
  if (!values.estimatedPrice.trim()) errors.estimatedPrice = 'required'
  else if (parseAmount(values.estimatedPrice) === null) errors.estimatedPrice = 'invalidPrice'
  return errors
}

export type PartialProblem = 'choiceRequired' | 'reasonRequired'

/** Partial-assistance form: an answer and a reason are both needed ("whether suitable, and why"). */
export function validatePartial(choice: string, reason: string): PartialProblem | null {
  if (choice !== 'yes' && choice !== 'no') return 'choiceRequired'
  if (!reason.trim()) return 'reasonRequired'
  return null
}
