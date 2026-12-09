import { useState, type FormEvent } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { DataState } from '../../components/DataState'
import { FormField } from '../../components/FormField'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { scalarFields } from '../../lib/genericFields'
import { isGuid } from '../../lib/guid'
import { useAsync } from '../../lib/useAsync'
import { listAllocations, releaseCaseAllocations, runAllocations } from '../../services/allocationService'
import { toApiError } from '../../services/errors'
import { staffPageSize } from '../../services/staffService'
import { ResultView, RowsTable } from '../manager/ResultView'
import { Pager } from '../staff/Pager'

/** Run the allocation engine, browse allocations per case, and retry the release of a withdrawn case's allocations. */
export function AllocationsPage() {
  const { t, formatNumber } = useTranslation()

  // Browse
  const [caseInput, setCaseInput] = useState('')
  const [caseFilter, setCaseFilter] = useState('')
  const [filterError, setFilterError] = useState<string | null>(null)
  const [page, setPage] = useState(1)
  const list = useAsync(() => listAllocations(caseFilter, page), [caseFilter, page])

  function applyFilter(event: FormEvent) {
    event.preventDefault()
    const trimmed = caseInput.trim()
    if (trimmed && !isGuid(trimmed)) {
      setFilterError(t('allocations.invalidCase'))
      return
    }
    setFilterError(null)
    setPage(1)
    setCaseFilter(trimmed)
  }

  // Run
  const [confirmRun, setConfirmRun] = useState(false)
  const [running, setRunning] = useState(false)
  const [runError, setRunError] = useState<string | null>(null)
  const [runResult, setRunResult] = useState<{ data: unknown } | null>(null)

  async function run() {
    if (running) return
    setRunning(true)
    setRunError(null)
    try {
      setRunResult({ data: await runAllocations() })
      setConfirmRun(false)
      list.reload()
    } catch (reason) {
      setRunError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setRunning(false)
    }
  }

  // Release
  const [releaseInput, setReleaseInput] = useState('')
  const [releaseCase, setReleaseCase] = useState<string | null>(null)
  const [releaseFieldError, setReleaseFieldError] = useState<string | null>(null)
  const [releasing, setReleasing] = useState(false)
  const [releaseError, setReleaseError] = useState<string | null>(null)
  const [released, setReleased] = useState<number | null>(null)

  function askRelease(event: FormEvent) {
    event.preventDefault()
    const trimmed = releaseInput.trim()
    setReleased(null)
    if (!isGuid(trimmed)) {
      setReleaseFieldError(t('allocations.invalidCase'))
      return
    }
    setReleaseFieldError(null)
    setReleaseCase(trimmed)
  }

  async function release() {
    if (releasing || !releaseCase) return
    setReleasing(true)
    setReleaseError(null)
    try {
      setReleased(await releaseCaseAllocations(releaseCase))
      setReleaseCase(null)
      list.reload()
    } catch (reason) {
      setReleaseError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setReleasing(false)
    }
  }

  return (
    <div className="page">
      <PageHeader title={t('allocations.title')} intro={t('allocations.intro')} />

      <section className="card card--stack" aria-labelledby="run-title">
        <h2 id="run-title" className="card__title">{t('allocations.run.title')}</h2>
        <p className="muted">{t('allocations.run.intro')}</p>
        {runError && <Alert variant="error">{runError}</Alert>}
        {confirmRun ? (
          <ConfirmPanel
            title={t('allocations.run.confirmTitle')}
            message={t('allocations.run.confirmMessage')}
            confirmLabel={t('allocations.run.confirm')}
            busy={running}
            onConfirm={() => void run()}
            onCancel={() => setConfirmRun(false)}
          />
        ) : (
          <div><Button onClick={() => { setRunResult(null); setConfirmRun(true) }}>{t('allocations.run.start')}</Button></div>
        )}
        {runResult && (
          <div className="card--stack">
            <Alert variant="success">{t('allocations.run.done')}</Alert>
            <ResultView data={runResult.data} />
          </div>
        )}
      </section>

      <section className="card card--stack" aria-labelledby="browse-title">
        <h2 id="browse-title" className="card__title">{t('allocations.browse.title')}</h2>
        <form onSubmit={applyFilter} noValidate className="filter-row">
          <FormField id="allocation-case" label={t('allocations.browse.case')} value={caseInput} onChange={setCaseInput} error={filterError ?? undefined} hint={t('allocations.browse.caseHint')} />
          <Button type="submit" variant="secondary">{t('allocations.browse.apply')}</Button>
        </form>
        <DataState state={list} isEmpty={(rows) => rows.length === 0} emptyText={t('allocations.browse.empty')}>
          {(rows) => (
            <>
              <RowsTable rows={rows.map((row) => scalarFields(row))} />
              <Pager page={page} hasMore={rows.length >= staffPageSize} onPage={setPage} />
            </>
          )}
        </DataState>
      </section>

      <section className="card card--stack" aria-labelledby="release-title">
        <h2 id="release-title" className="card__title">{t('allocations.release.title')}</h2>
        <p className="muted">{t('allocations.release.intro')}</p>
        {releaseError && <Alert variant="error">{releaseError}</Alert>}
        {released !== null && (
          <Alert variant="success">{released === 0 ? t('allocations.release.nothing') : t('allocations.release.done', { count: formatNumber(released) })}</Alert>
        )}
        {releaseCase ? (
          <ConfirmPanel
            title={t('allocations.release.confirmTitle')}
            message={t('allocations.release.confirmMessage', { caseId: releaseCase })}
            confirmLabel={t('allocations.release.confirm')}
            busy={releasing}
            onConfirm={() => void release()}
            onCancel={() => setReleaseCase(null)}
          />
        ) : (
          <form onSubmit={askRelease} noValidate className="filter-row">
            <FormField id="release-case" label={t('allocations.browse.case')} value={releaseInput} onChange={setReleaseInput} error={releaseFieldError ?? undefined} required />
            <Button type="submit" variant="secondary">{t('allocations.release.start')}</Button>
          </form>
        )}
      </section>
    </div>
  )
}
