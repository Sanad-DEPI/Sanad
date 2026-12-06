import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { useLanguage } from '../../app/i18n/useLanguage'
import { homeContent } from './homeContent'

const presets = [100, 250, 500, 1000]
const arabicDigits = '٠١٢٣٤٥٦٧٨٩'

function parseAmount(raw: string) {
  const normalized = raw
    .replace(/[٠-٩]/g, (digit) => String(arabicDigits.indexOf(digit)))
    .replace(/[٬,\s]/g, '')
  if (!/^\d+$/.test(normalized)) return null
  const value = Number(normalized)
  return value > 0 ? value : null
}

export function GiveCard() {
  const { language, formatNumber, formatMoney } = useLanguage()
  const give = homeContent[language].hero.give
  const navigate = useNavigate()
  const [frequency, setFrequency] = useState<'once' | 'monthly'>('once')
  const [preset, setPreset] = useState<number | null>(250)
  const [custom, setCustom] = useState('')
  const [error, setError] = useState(false)

  const amount = custom.trim() ? parseAmount(custom) : preset

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (!amount) {
      setError(true)
      return
    }
    setError(false)
    navigate(`/donate?amount=${amount}&frequency=${frequency}`)
  }

  return (
    <form className="give" onSubmit={handleSubmit} noValidate>
      <h2 className="give__title">{give.title}</h2>

      <div className="give__toggle" role="group" aria-label={give.title}>
        {(['once', 'monthly'] as const).map((value) => (
          <button
            key={value}
            type="button"
            className={frequency === value ? 'give__toggle-button give__toggle-button--active' : 'give__toggle-button'}
            aria-pressed={frequency === value}
            onClick={() => setFrequency(value)}
          >
            {value === 'once' ? give.once : give.monthly}
          </button>
        ))}
      </div>

      <div className="give__amounts">
        {presets.map((value) => (
          <button
            key={value}
            type="button"
            className={preset === value && !custom.trim() ? 'give__amount give__amount--active' : 'give__amount'}
            aria-pressed={preset === value && !custom.trim()}
            onClick={() => {
              setPreset(value)
              setCustom('')
              setError(false)
            }}
          >
            {formatNumber(value)}
          </button>
        ))}
      </div>

      <label className="give__field">
        <span className="give__label">{give.other}</span>
        <span className="give__input-wrap">
          <span className="give__currency">{give.currency}</span>
          <input
            className="give__input"
            inputMode="numeric"
            autoComplete="off"
            value={custom}
            aria-invalid={error}
            onChange={(event) => {
              setCustom(event.target.value)
              setError(false)
            }}
          />
        </span>
      </label>

      {error && (
        <p className="give__error" role="alert">
          {give.invalid}
        </p>
      )}

      <button type="submit" className="button button--accent button--lg button--full">
        {give.button} {amount ? formatMoney(amount) : ''}
      </button>

      <p className="give__note">{give.note}</p>
    </form>
  )
}
