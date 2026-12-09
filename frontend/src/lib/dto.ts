// Response DTO files were not part of the upload, so field names for several donation
// and notification payloads are read tolerantly. Every guess lives in the normalizers
// that use these helpers; if the backend names differ, fix them there only.
export type Dto = Record<string, unknown>

export function asRecord(value: unknown): Dto {
  return value && typeof value === 'object' && !Array.isArray(value) ? (value as Dto) : {}
}

export function str(record: Dto, names: string[]): string | null {
  for (const name of names) {
    const value = record[name]
    if (typeof value === 'string' && value) return value
  }
  return null
}

export function num(record: Dto, names: string[]): number | null {
  for (const name of names) {
    const value = record[name]
    if (typeof value === 'number' && Number.isFinite(value)) return value
    if (typeof value === 'string' && value.trim() && Number.isFinite(Number(value))) return Number(value)
  }
  return null
}
