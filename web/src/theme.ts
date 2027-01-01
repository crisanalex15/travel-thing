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

// Overpass: inspirat din fontul indicatoarelor rutiere; are ă, â, î, ș și ț și cifre de lățime egală.
const font = "'Overpass Variable', system-ui, sans-serif"

export const theme = createTheme({
  primaryColor: 'itinerar',
  // #388e3c: textul alb de pe butoane rămâne lizibil.
  primaryShade: 7,
  colors: { itinerar },
  fontFamily: font,
  headings: { fontFamily: font, fontWeight: '700' },
  defaultRadius: 'md',
  black: '#1f2d27',
  focusRing: 'auto',
  shadows: {
    sm: '0 1px 2px rgba(22, 48, 32, 0.06), 0 2px 6px rgba(22, 48, 32, 0.05)',
    md: '0 1px 2px rgba(22, 48, 32, 0.06), 0 8px 24px rgba(22, 48, 32, 0.1)',
  },
})
