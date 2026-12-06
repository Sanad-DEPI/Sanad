type CoinSlotSize = 'md' | 'lg' | 'cta'

export function CoinSlot({ size = 'md' }: { size?: CoinSlotSize }) {
  return <div className={`coin-slot coin-slot--${size}`} data-coin-slot aria-hidden="true" />
}
