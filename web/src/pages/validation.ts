// Validarea din formulare, înainte de trimitere. Aceleași reguli ca în backend.

export const MIN_PASSWORD_LENGTH = 10

export function validateRequired(message: string) {
  return (value: string) => (value.trim() ? null : message)
}

export function validateEmail(value: string) {
  const email = value.trim()
  if (!email) return 'Adresa de email este obligatorie.'
  return /^[^\s@]+@[^\s@]+$/.test(email) ? null : 'Adresa de email nu este validă.'
}

export function validatePassword(value: string) {
  if (!value) return 'Parola este obligatorie.'
  return value.length >= MIN_PASSWORD_LENGTH
    ? null
    : `Parola trebuie să aibă cel puțin ${MIN_PASSWORD_LENGTH} caractere.`
}
