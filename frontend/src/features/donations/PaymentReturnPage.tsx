import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { useTranslation } from '../../i18n/languageContext'
import { readPendingDonation, type PendingDonation } from '../../lib/pendingDonation'
import { getGuestReceipt, getReceipt } from '../../services/donationService'
import { isApiError } from '../../services/errors'
import { useAuth } from '../auth/authContext'

const intervalMs = 3000
const maxAttempts = 10

type Phase = 'checking' | 'success' | 'pending' | 'timeout' | 'failed' | 'missing'

/**
 * Confirms a payment by polling the receipt endpoint. The webhook is server-to-server and is
 * never called here: a receipt exists only once the backend has confirmed the payment, and
 * the receipt endpoints answer 409 while the donation is pending or failed.
 */
export function PaymentReturnPage() {
  const { t } = useTranslation()
  const { isAuthenticated, status } = useAuth()
  const [params] = useSearchParams()
  const [phase, setPhase] = useState<Phase>('checking')
  const [message, setMessage] = useState<string | null>(null)
  const [round, setRound] = useState(0)
  const attempts = useRef(0)

  const resolve = useCallback((): PendingDonation | null => {
    const saved = readPendingDonation()
    if (saved) return saved
    const donationId = params.get('donationId')
    if (!donationId) return null
    const token = params.get('token') ?? params.get('receiptToken') ?? undefined
    return { kind: token ? 'guest' : 'donor', donationId, receiptToken: token }
  }, [params])

  const target = resolve()

  useEffect(() => {
    if (status === 'loading') return
    if (!target || (target.kind === 'donor' && !isAuthenticated)) {
      setPhase('missing')
      return
    }
    let cancelled = false
    let timer = 0
    attempts.current = 0
    setPhase('checking')

    const check = async () => {
      attempts.current += 1
      try {
        if (target.kind === 'guest') await getGuestReceipt(target.donationId, target.receiptToken ?? '')
        else await getReceipt(target.donationId)
        if (!cancelled) setPhase('success')
      } catch (error) {
        if (cancelled) return
        if (isApiError(error) && error.status === 409) {
          setMessage(error.message || null)
          // The backend answers 409 for pending and failed donations alike; its message tells them apart.
          if (/fail/i.test(error.message)) return setPhase('failed')
          if (attempts.current >= maxAttempts) return setPhase('timeout')
          setPhase('pending')
          timer = window.setTimeout(check, intervalMs)
          return
        }
        setMessage(isApiError(error) ? error.message : null)
        setPhase('failed')
      }
    }
    void check()
    return () => {
      cancelled = true
      window.clearTimeout(timer)
    }
    // `target` is derived from storage/query on each render; its identity is captured by id.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [target?.donationId, target?.kind, target?.receiptToken, isAuthenticated, status, round])

  const receiptPath = !target
    ? '/'
    : target.kind === 'guest'
      ? `/receipts/guest/${target.donationId}`
      : `/donor/donations/${target.donationId}/receipt`
  const retryPath = isAuthenticated ? '/donate' : '/donate/guest'
  // A failed donation can still succeed from the same gateway reference, so retry opens it again.
  // Paymob (and other external gateways) are reopened via the stored payment URL.
  const retryPaymentUrl = target?.paymentUrl ?? (target?.gatewayRef ? `/payments/fake/${target.gatewayRef}` : null)
  const retryPaymentPath = retryPaymentUrl ?? retryPath

  if (phase === 'checking') return <Shell><LoadingIndicator label={t('donation.paymentReturn.checking')} /></Shell>

  return (
    <Shell>
      {phase === 'success' && (
        <State variant="success" title={t('donation.paymentReturn.successTitle')} text={t('donation.paymentReturn.successText')}>
          <div className="payment-return__actions">
            <Link className="button button--primary" to={receiptPath}>{t('donation.viewReceipt')}</Link>
            <Link className="button button--secondary" to="/">{t('donation.paymentReturn.home')}</Link>
          </div>
        </State>
      )}
      {phase === 'pending' && (
        <State variant="info" title={t('donation.paymentReturn.pendingTitle')} text={t('donation.paymentReturn.pendingText')} detail={message}>
          <div className="payment-return__actions">
            <Button onClick={() => setRound((value) => value + 1)}>{t('donation.paymentReturn.checkAgain')}</Button>
            <Link className="button button--secondary" to="/">{t('donation.paymentReturn.home')}</Link>
          </div>
        </State>
      )}
      {phase === 'timeout' && (
        <State variant="info" title={t('donation.paymentReturn.timeoutTitle')} text={t('donation.paymentReturn.timeoutText')} detail={message}>
          <div className="payment-return__actions">
            <Button onClick={() => setRound((value) => value + 1)}>{t('donation.paymentReturn.checkAgain')}</Button>
            <Link className="button button--secondary" to="/">{t('donation.paymentReturn.home')}</Link>
          </div>
        </State>
      )}
      {phase === 'failed' && (
        <State variant="error" title={t('donation.paymentReturn.failedTitle')} text={t('donation.paymentReturn.failedText')} detail={message}>
          <div className="payment-return__actions">
            {target?.paymentUrl ? (
              <a className="button button--primary" href={target.paymentUrl} rel="noopener noreferrer">{t('donation.paymentReturn.retryPayment')}</a>
            ) : (
              <Link className="button button--primary" to={retryPaymentPath}>{t('donation.paymentReturn.retryPayment')}</Link>
            )}
            <Link className="button button--secondary" to="/">{t('donation.paymentReturn.home')}</Link>
          </div>
        </State>
      )}
      {phase === 'missing' && (
        <State variant="error" title={t('donation.paymentReturn.missingTitle')} text={t('donation.paymentReturn.missingText')}>
          <div className="payment-return__actions">
            <Link className="button button--primary" to={retryPath}>{t('donation.paymentReturn.donateAgain')}</Link>
            <Link className="button button--secondary" to="/">{t('donation.paymentReturn.home')}</Link>
          </div>
        </State>
      )}
    </Shell>
  )
}

function Shell({ children }: { children: ReactNode }) {
  return (
    <main className="container page" id="main">
      <section className="card card--centered card--stack" aria-live="polite">{children}</section>
    </main>
  )
}

function State({ variant, title, text, detail, children }: { variant: 'success' | 'info' | 'error'; title: string; text: string; detail?: string | null; children?: ReactNode }) {
  return (
    <>
      <h1 className="card__title">{title}</h1>
      <Alert variant={variant}>{text}</Alert>
      {detail && <p className="muted">{detail}</p>}
      {children}
    </>
  )
}
