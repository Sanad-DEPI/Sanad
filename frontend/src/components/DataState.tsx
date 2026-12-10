import type { ReactNode } from 'react'
import { useTranslation } from '../i18n/languageContext'
import type { AsyncState } from '../lib/useAsync'
import { Alert } from './Alert'
import { Button } from './Button'
import { LoadingIndicator } from './LoadingIndicator'

interface Props<T> {
  state: AsyncState<T>
  /** Return true when the loaded data counts as empty. */
  isEmpty?: (data: T) => boolean
  emptyText?: string
  children: (data: T) => ReactNode
}

/** Shared loading / error-with-retry / empty / populated states for every data page. */
export function DataState<T>({ state, isEmpty, emptyText, children }: Props<T>) {
  const { t } = useTranslation()
  if (state.loading && state.data === null) return <LoadingIndicator label={t('status.loading')} />
  if (state.error) {
    return (
      <div className="state-block">
        <Alert variant="error">{state.error.message || t('common.loadFailed')}</Alert>
        <Button variant="secondary" size="sm" onClick={state.reload}>
          {t('common.retry')}
        </Button>
      </div>
    )
  }
  if (state.data === null) return null
  if (isEmpty?.(state.data)) return <p className="muted state-block state-block--empty">{emptyText ?? t('common.empty')}</p>
  return <>{children(state.data)}</>
}
