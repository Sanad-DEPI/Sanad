import { useCallback, useEffect, useRef, useState } from 'react'
import { getApiErrorMessage } from '../../services/errors'

export function useList<T>(load: () => Promise<T[]>, fallback: string) {
  const [rows, setRows] = useState<T[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')
  const latest = useRef(0)

  const reload = useCallback(() => {
    const request = ++latest.current
    setIsLoading(true)
    setError('')
    load()
      .then((result) => {
        if (request === latest.current) setRows(result)
      })
      .catch((reason: unknown) => {
        if (request === latest.current) setError(getApiErrorMessage(reason, fallback))
      })
      .finally(() => {
        if (request === latest.current) setIsLoading(false)
      })
  }, [load, fallback])

  useEffect(() => {
    reload()
    return () => {
      latest.current++
    }
  }, [reload])

  return { rows, setRows, isLoading, error, reload }
}
