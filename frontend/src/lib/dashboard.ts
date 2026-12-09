import { asRecord } from './dto'
import { scalarFields, type FieldEntry } from './genericFields'

// The dashboard DTO was not in the upload. These helpers read whatever sections the API returns
// (families, cases, donations, fund allocation, payouts, needs, documents, notifications, audit,
// needs-attention) without assuming exact field names.

export type RangeResult = { ok: true; from?: string; to?: string } | { ok: false; error: 'rangeInvalid' }

/**
 * Turns two calendar dates (YYYY-MM-DD) into the UTC query the endpoint expects:
 * `from` is inclusive, `to` is exclusive, so the chosen end day is included by sending the next day's start.
 */
export function toRange(fromDate: string, toDate: string): RangeResult {
  const from = fromDate ? new Date(`${fromDate}T00:00:00Z`) : null
  const toStart = toDate ? new Date(`${toDate}T00:00:00Z`) : null
  if ((from && Number.isNaN(from.getTime())) || (toStart && Number.isNaN(toStart.getTime()))) return { ok: false, error: 'rangeInvalid' }
  const to = toStart ? new Date(toStart.getTime() + 24 * 60 * 60 * 1000) : null
  if (from && to && from.getTime() >= to.getTime()) return { ok: false, error: 'rangeInvalid' }
  return { ok: true, from: from?.toISOString(), to: to?.toISOString() }
}

export interface DashboardGroup {
  key: string
  fields: FieldEntry[]
}

export interface DashboardList {
  key: string
  rows: FieldEntry[][]
}

export interface DashboardSection {
  key: string
  fields: FieldEntry[]
  groups: DashboardGroup[]
  lists: DashboardList[]
}

const isObject = (value: unknown): value is Record<string, unknown> => !!value && typeof value === 'object' && !Array.isArray(value)

function buildSection(key: string, value: Record<string, unknown>): DashboardSection {
  const groups: DashboardGroup[] = []
  const lists: DashboardList[] = []
  for (const [childKey, child] of Object.entries(value)) {
    if (isObject(child)) {
      const fields = scalarFields(child)
      if (fields.length > 0) groups.push({ key: childKey, fields })
    } else if (Array.isArray(child)) {
      const rows = child.filter(isObject).map((item) => scalarFields(item))
      if (rows.length > 0) lists.push({ key: childKey, rows })
    }
  }
  return { key, fields: scalarFields(value), groups, lists }
}

/** Splits the dashboard into one section per top-level object; top-level scalars form a leading summary section. */
export function dashboardSections(raw: unknown): DashboardSection[] {
  const record = asRecord(raw)
  const sections: DashboardSection[] = []
  const top = scalarFields(record)
  if (top.length > 0) sections.push({ key: 'summary', fields: top, groups: [], lists: [] })
  for (const [key, value] of Object.entries(record)) {
    if (isObject(value)) {
      const section = buildSection(key, value)
      if (section.fields.length + section.groups.length + section.lists.length > 0) sections.push(section)
    } else if (Array.isArray(value)) {
      const rows = value.filter(isObject).map((item) => scalarFields(item))
      if (rows.length > 0) sections.push({ key, fields: [], groups: [], lists: [{ key, rows }] })
    }
  }
  return sections
}

/** Amount-like fields are shown as money; counts, percentages and rates never are. */
export function isMoneyKey(key: string): boolean {
  return /(amount|fees?|price|raised|funded|balance|egp)/i.test(key) && !/(count|number|percent|rate|ratio)/i.test(key)
}

export interface Bar {
  key: string
  value: number
}

/** Bars only for a group of two or more non-negative counts; money and percentages are not charted together. */
export function chartBars(fields: FieldEntry[]): Bar[] {
  const numeric = fields.filter((field): field is { key: string; value: number } => typeof field.value === 'number' && field.value >= 0)
  if (numeric.length < 2 || numeric.length !== fields.length) return []
  if (numeric.some((field) => isMoneyKey(field.key) || /(percent|rate|ratio)/i.test(field.key))) return []
  return numeric.map((field) => ({ key: field.key, value: field.value }))
}

export interface AttentionItem {
  key: string
  count: number
  to: string | null
}

const attentionRoutes: Array<[RegExp, string]> = [
  [/payout/i, '/payouts'],
  [/refund|donation/i, '/donations'],
  [/purchase|need/i, '/manager/needs'],
  [/allocation|fund/i, '/manager/allocations'],
  [/famil/i, '/manager/families'],
  [/score|rule/i, '/scoring-rules'],
  [/case|eligib|review|document/i, '/manager/cases'],
]

export function attentionRoute(key: string): string | null {
  return attentionRoutes.find(([pattern]) => pattern.test(key))?.[1] ?? null
}

/** Finds the needs-attention part of the dashboard and links each counted item to its operational page. */
export function attentionItems(raw: unknown): AttentionItem[] {
  const record = asRecord(raw)
  const entry = Object.entries(record).find(([key]) => /attention/i.test(key))
  if (!entry) return []
  const [, value] = entry
  const items: AttentionItem[] = []
  const add = (key: string, count: unknown) => {
    if (typeof count === 'number' && Number.isFinite(count)) items.push({ key, count, to: attentionRoute(key) })
  }
  if (isObject(value)) {
    for (const [key, count] of Object.entries(value)) add(key, count)
  } else if (Array.isArray(value)) {
    for (const row of value.filter(isObject)) {
      const label = Object.values(row).find((v): v is string => typeof v === 'string' && v !== '')
      const count = Object.values(row).find((v): v is number => typeof v === 'number')
      if (label !== undefined && count !== undefined) add(label, count)
    }
  }
  return items.filter((item) => item.count > 0)
}
