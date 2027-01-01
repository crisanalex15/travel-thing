import { act, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { AnimatedNumber } from './AnimatedNumber'
import { easeOutCubic } from './easing'

const format = (value: number) => `${Math.round(value)} lei`

/** Cadrele de animație, rulate de mână: fiecare `frame(ms)` e un cadru la momentul dat. */
let frames: FrameRequestCallback[] = []
const frame = (at: number) =>
  act(() => {
    const due = frames
    frames = []
    due.forEach((callback) => callback(at))
  })

function allowMotion(allowed: boolean) {
  const original = window.matchMedia
  vi.spyOn(window, 'matchMedia').mockImplementation((query) => ({
    ...original(query),
    matches: allowed ? false : original(query).matches,
  }))
}

describe('numerele care „curg”', () => {
  beforeEach(() => {
    frames = []
    vi.spyOn(performance, 'now').mockReturnValue(0)
    vi.stubGlobal('requestAnimationFrame', (callback: FrameRequestCallback) => frames.push(callback))
    vi.stubGlobal('cancelAnimationFrame', () => {})
  })
  afterEach(() => vi.restoreAllMocks())

  it('la apariție urcă de la 0, apoi de la valoarea veche la cea nouă', () => {
    allowMotion(true)
    const { rerender } = render(<AnimatedNumber value={1000} format={format} />)

    expect(screen.getByText('0 lei')).toBeInTheDocument()
    frame(300)
    expect(screen.getByText(`${Math.round(1000 * easeOutCubic(0.5))} lei`)).toBeInTheDocument()
    frame(600)
    expect(screen.getByText('1000 lei')).toBeInTheDocument()

    rerender(<AnimatedNumber value={500} format={format} />)
    frame(300)
    expect(screen.getByText(`${Math.round(1000 - 500 * easeOutCubic(0.5))} lei`)).toBeInTheDocument()
    frame(600)
    expect(screen.getByText('500 lei')).toBeInTheDocument()
  })

  it('cu „mișcare redusă”, arată direct valoarea finală', () => {
    allowMotion(false)
    const { rerender } = render(<AnimatedNumber value={1000} format={format} />)

    expect(screen.getByText('1000 lei')).toBeInTheDocument()
    rerender(<AnimatedNumber value={500} format={format} />)
    expect(screen.getByText('500 lei')).toBeInTheDocument()
  })
})
