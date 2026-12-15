import { createTheme, type MantineColorsTuple } from '@mantine/core'

// Verdele din aplicația veche (legacy/web): #4caf50, cu nuanțele închise #388e3c și #2e7d32 și fundalul #e8f5e9.
const itinerar: MantineColorsTuple = [
  '#e8f5e9',
  '#c8e6c9',
  '#a5d6a7',
  '#81c784',
  '#66bb6a',
  '#4caf50',
  '#43a047',
  '#388e3c',
  '#2e7d32',
  '#1b5e20',
]

export const theme = createTheme({
  primaryColor: 'itinerar',
  // #388e3c: textul alb de pe butoane rămâne lizibil.
  primaryShade: 7,
  colors: { itinerar },
  fontFamily: 'Roboto, system-ui, sans-serif',
  headings: { fontFamily: 'Roboto, system-ui, sans-serif', fontWeight: '500' },
  defaultRadius: 'md',
  black: '#2c3e50',
})
