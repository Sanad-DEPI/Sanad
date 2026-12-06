import type { CSSProperties, ElementType, ReactNode } from 'react'
import { useInView } from './hooks'

interface RevealProps {
  as?: ElementType
  className?: string
  delay?: number
  children: ReactNode
}

export function Reveal({ as: Tag = 'div', className, delay = 0, children }: RevealProps) {
  const [ref, visible] = useInView<HTMLElement>(0.15)
  const classes = ['reveal', visible && 'reveal--visible', className].filter(Boolean).join(' ')
  const style = { '--reveal-delay': `${delay}ms` } as CSSProperties

  return (
    <Tag ref={ref} className={classes} style={style}>
      {children}
    </Tag>
  )
}
