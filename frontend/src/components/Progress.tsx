interface ProgressProps {
  value: number
  max: number
  label: string
  caption?: string
  formatPercent?: (percent: number) => string
}

function defaultFormatPercent(percent: number) {
  return `${percent.toLocaleString('ar-EG')}٪`
}

export function Progress({ value, max, label, caption, formatPercent = defaultFormatPercent }: ProgressProps) {
  const percent = max > 0 ? Math.min(100, Math.round((value / max) * 100)) : 0

  return (
    <div>
      <div
        className="progress"
        role="progressbar"
        aria-valuenow={value}
        aria-valuemin={0}
        aria-valuemax={max}
        aria-label={label}
      >
        <div className="progress__bar" style={{ width: `${percent}%` }} />
      </div>
      <div className="progress-meta">
        <span>{caption}</span>
        <span>{formatPercent(percent)}</span>
      </div>
    </div>
  )
}
