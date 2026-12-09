import { useCallback, useEffect, useState } from 'react'

/** Blocks repeated submits for a short time after a 429 response. */
export function useCooldown() {
  const [seconds, setSeconds] = useState(0)

  useEffect(() => {
    if (seconds <= 0) return
    const id = window.setTimeout(() => setSeconds((value) => value - 1), 1000)
    return () => window.clearTimeout(id)
  }, [seconds])

  const start = useCallback((value: number | null) => setSeconds(value && value > 0 ? value : 30), [])
  return { seconds, active: seconds > 0, start }
}
