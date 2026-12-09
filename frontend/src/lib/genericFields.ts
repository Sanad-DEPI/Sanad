import { asRecord, type Dto } from './dto'

/** A value the page can show as-is. Nested objects and arrays are handled separately. */
export type Primitive = string | number | boolean

export interface FieldEntry {
  key: string
  value: Primitive
}

const isPrimitive = (value: unknown): value is Primitive =>
  typeof value === 'string' || typeof value === 'number' || typeof value === 'boolean'

/**
 * Top-level scalar fields of a response, in the order the API returned them.
 * Staff roles get different projections of the same DTO, so these pages show exactly what
 * came back instead of assuming which identity fields exist. Empty strings and nulls are skipped.
 */
export function scalarFields(raw: unknown, skip: string[] = []): FieldEntry[] {
  const record = asRecord(raw)
  return Object.entries(record)
    .filter(([key, value]) => !skip.includes(key) && isPrimitive(value) && value !== '')
    .map(([key, value]) => ({ key, value: value as Primitive }))
}

/** "memberCount" -> "Member count": fallback label for fields without a translation. */
export function humanizeKey(key: string): string {
  const spaced = key
    .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
    .replace(/[_-]+/g, ' ')
    .trim()
    .toLowerCase()
  return spaced.charAt(0).toUpperCase() + spaced.slice(1)
}

const isoDate = /^\d{4}-\d{2}-\d{2}(T|$)/
export const looksLikeDate = (value: Primitive) => typeof value === 'string' && isoDate.test(value)

/** Array fields of objects (for example family members), each reduced to its scalar fields. */
export function listOfRecords(raw: unknown, names: string[]): FieldEntry[][] {
  const record: Dto = asRecord(raw)
  for (const name of names) {
    const value = record[name]
    if (Array.isArray(value)) return value.map((item) => scalarFields(item))
  }
  return []
}
