import { NumberInput, type NumberInputProps } from '@mantine/core'
import { useState } from 'react'

type DecimalInputProps = Omit<NumberInputProps, 'value' | 'onChange'> & {
  value: number | null
  onChange: (value: number | null) => void
}

/**
 * Un număr zecimal cu virgulă („6,5”). Ține textul scris, ca stările intermediare („6,”) să nu șteargă câmpul,
 * și trimite mai departe doar numerele complete (sau null, când câmpul e gol).
 */
export function DecimalInput({ value, onChange, ...props }: DecimalInputProps) {
  const [text, setText] = useState<string | number>(value ?? '')
  const [shown, setShown] = useState(value)
  if (value !== shown) {
    setShown(value)
    setText(value ?? '')
  }

  return (
    <NumberInput
      decimalSeparator=","
      {...props}
      value={text}
      onChange={(next) => {
        setText(next)
        if (typeof next === 'number' || next === '') {
          const number = typeof next === 'number' ? next : null
          setShown(number)
          onChange(number)
        }
      }}
    />
  )
}
