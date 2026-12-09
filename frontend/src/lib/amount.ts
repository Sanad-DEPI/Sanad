const arabicIndic = '٠١٢٣٤٥٦٧٨٩'

/** Parses a typed amount, accepting Arabic-Indic digits and separators. Returns null when invalid. */
export function parseAmount(input: string): number | null {
  const normalized = input
    .trim()
    .replace(/[٠-٩]/g, (digit) => String(arabicIndic.indexOf(digit)))
    .replace(/[٬,\s]/g, '')
    .replace(/٫/g, '.')
  if (!/^\d+(\.\d{1,2})?$/.test(normalized)) return null
  const value = Number(normalized)
  return value > 0 ? value : null
}
