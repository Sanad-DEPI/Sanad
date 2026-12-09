import { maxUploadBytes } from '../services/beneficiaryService'

export type UploadError = 'typeRequired' | 'fileRequired' | 'tooLarge' | 'empty'

/** Pure check used by the form and by tests. */
export function validateUpload(type: string, file: File | null): UploadError | null {
  if (!type) return 'typeRequired'
  if (!file) return 'fileRequired'
  if (file.size === 0) return 'empty'
  if (file.size > maxUploadBytes) return 'tooLarge'
  return null
}
