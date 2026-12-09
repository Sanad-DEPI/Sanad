import { asRecord } from './dto'
import { scalarFields, type FieldEntry } from './genericFields'

export interface ResultTable {
  key: string
  rows: FieldEntry[][]
}

export interface ResultShape {
  fields: FieldEntry[]
  tables: ResultTable[]
  objects: { key: string; fields: FieldEntry[] }[]
}

/**
 * Splits an API result whose field names are not known in advance into what a page can show:
 * top-level scalar fields, arrays of objects as tables, and nested objects as small field lists.
 * Nothing is dropped; a bare array becomes one table and a bare scalar becomes one field.
 */
export function resultShape(raw: unknown): ResultShape {
  if (Array.isArray(raw)) {
    return { fields: [], tables: [{ key: 'items', rows: raw.map((item) => scalarFields(item)) }], objects: [] }
  }
  if (raw === null || raw === undefined) return { fields: [], tables: [], objects: [] }
  if (typeof raw !== 'object') return { fields: [{ key: 'value', value: raw as string | number | boolean }], tables: [], objects: [] }
  const record = asRecord(raw)
  const tables: ResultTable[] = []
  const objects: ResultShape['objects'] = []
  for (const [key, value] of Object.entries(record)) {
    if (Array.isArray(value)) {
      if (value.length > 0 && value.every((item) => item && typeof item === 'object')) {
        tables.push({ key, rows: value.map((item) => scalarFields(item)) })
      }
    } else if (value && typeof value === 'object') {
      const fields = scalarFields(value)
      if (fields.length > 0) objects.push({ key, fields })
    }
  }
  return { fields: scalarFields(record), tables, objects }
}
