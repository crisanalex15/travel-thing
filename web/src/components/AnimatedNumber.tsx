import { useEffect, useRef, useState } from 'react'
import { easeOutCubic } from './easing'

const DURATION_MS = 600

const prefersReducedMotion = () => window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false

interface AnimatedNumberProps {
  value: number
  format: (value: number) => string
}

/**
 * Un număr care „curge” spre valoarea nouă: de la 0 când apare, apoi de la valoarea veche la fiecare schimbare.
 * Cu „mișcare redusă”, arată direct valoarea finală.
 */
export function AnimatedNumber({ value, format }: AnimatedNumberProps) {
  const reduce = prefersReducedMotion()
  const [shown, setShown] = useState(0)
  const current = useRef(0)

  useEffect(() => {
    if (reduce) {
      return
    }
    const from = current.current
    const start = performance.now()
    let frame = 0
    const step = (now: number) => {
      const t = Math.min(1, (now - start) / DURATION_MS)
      const next = t === 1 ? value : from + (value - from) * easeOutCubic(t)
      current.current = next
      setShown(next)
      if (t < 1) {
        frame = requestAnimationFrame(step)
      }
    }
    frame = requestAnimationFrame(step)
    return () => cancelAnimationFrame(frame)
  }, [value, reduce])

  return <span style={{ fontVariantNumeric: 'tabular-nums' }}>{format(reduce ? value : shown)}</span>
}
