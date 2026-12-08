import type { ReactNode } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { LoadingIndicator } from '../../components/LoadingIndicator'

interface ListStateProps {
  isLoading: boolean
  error: string
  isEmpty: boolean
  emptyText: string
  onRetry: () => void
  children: ReactNode
}

export function ListState({ isLoading, error, isEmpty, emptyText, onRetry, children }: ListStateProps) {
  if (isLoading) return <LoadingIndicator label="جارٍ التحميل…" />
  if (error) {
    return (
      <>
        <Alert variant="error">{error}</Alert>
        <Button variant="secondary" size="sm" onClick={onRetry}>
          إعادة المحاولة
        </Button>
      </>
    )
  }
  if (isEmpty) return <p className="muted">{emptyText}</p>
  return <>{children}</>
}

export function formatDate(value: string): string {
  return new Date(value).toLocaleDateString('ar-EG', { timeZone: 'UTC' })
}
