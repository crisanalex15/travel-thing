import { Box } from '@mantine/core'
import { useEffect, useRef } from 'react'
import { googleClientId } from './googleClientId'

// Google Identity Services (design, decizia 8): https://developers.google.com/identity/gsi/web
interface GoogleCredentialResponse {
  credential: string
}

interface GoogleAccountsId {
  initialize(config: { client_id: string; callback: (response: GoogleCredentialResponse) => void }): void
  renderButton(parent: HTMLElement, options: Record<string, unknown>): void
}

/**
 * `window.google` are deja tipul din Maps JavaScript API (`@types/google.maps`); Google Identity Services
 * adaugă `google.accounts`, citit aici separat.
 */
function googleAccountsId(): GoogleAccountsId | undefined {
  return (window as unknown as { google?: { accounts?: { id?: GoogleAccountsId } } }).google?.accounts?.id
}

const SCRIPT_URL = 'https://accounts.google.com/gsi/client'

let scriptLoading: Promise<void> | null = null

/** Încarcă scriptul Google o singură dată pe pagină. */
function loadGoogleIdentity(): Promise<void> {
  if (googleAccountsId()) {
    return Promise.resolve()
  }
  scriptLoading ??= new Promise<void>((resolve, reject) => {
    const script = document.createElement('script')
    script.src = SCRIPT_URL
    script.async = true
    script.onload = () => resolve()
    script.onerror = () => {
      scriptLoading = null
      script.remove()
      reject(new Error('Scriptul Google nu s-a încărcat.'))
    }
    document.head.appendChild(script)
  })
  return scriptLoading
}

/**
 * Butonul standard „Continuă cu Google”. Primește ID token-ul Google prin `onCredential`.
 * Fără client ID configurat nu desenează nimic.
 */
export function GoogleButton({ onCredential }: { onCredential: (credential: string) => void }) {
  const container = useRef<HTMLDivElement>(null)
  const callback = useRef(onCredential)
  const clientId = googleClientId()

  useEffect(() => {
    callback.current = onCredential
  })

  useEffect(() => {
    if (!clientId) return
    let cancelled = false

    loadGoogleIdentity()
      .then(() => {
        const accountsId = googleAccountsId()
        const parent = container.current
        if (cancelled || !accountsId || !parent) return
        accountsId.initialize({
          client_id: clientId,
          callback: (response) => callback.current(response.credential),
        })
        accountsId.renderButton(parent, {
          type: 'standard',
          theme: 'outline',
          size: 'large',
          text: 'continue_with',
          shape: 'rectangular',
          logo_alignment: 'center',
          locale: 'ro',
          width: Math.min(400, Math.max(200, parent.offsetWidth || 320)),
        })
      })
      .catch(() => {
        // Blocat de o extensie sau fără rețea: rămâne formularul cu email și parolă.
      })

    return () => {
      cancelled = true
    }
  }, [clientId])

  if (!clientId) {
    return null
  }

  return <Box ref={container} data-testid="google-button" mih={44} w="100%" style={{ display: 'flex', justifyContent: 'center' }} />
}
