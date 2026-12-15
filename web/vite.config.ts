/// <reference types="vitest/config" />
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// Backend-ul pornit cu profilul „http” (dotnet run --launch-profile http).
const backend = 'http://localhost:5133'

export default defineConfig({
  plugins: [react()],
  server: {
    // Portul apare în linkurile din emailuri (Web:BaseUrl) și în originea permisă de Google: nu se schimbă singur.
    port: 5173,
    strictPort: true,
    // Pentru browser, API-ul e pe aceeași origine: cookie-ul de refresh (SameSite=Strict, Path=/auth) circulă,
    // iar CORS nu e necesar (design, decizia 3).
    proxy: {
      '/auth': backend,
      '/api': backend,
    },
  },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    css: false,
    restoreMocks: true,
    // Cu cache-ul de rezultate (implicit în Vitest 5), un fișier de test nou face toată rularea să pice cu
    // „Vitest failed to find the runner”, iar eroarea rămâne până la ștergerea cache-ului. Suita e mică.
    cache: false,
  },
})
