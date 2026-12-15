import type { RouteObject } from 'react-router'
import { RequireAuth } from './auth/RequireAuth'
import { ConfirmEmailPage } from './pages/ConfirmEmailPage'
import { ForgotPasswordPage } from './pages/ForgotPasswordPage'
import { HomePage } from './pages/HomePage'
import { LoginPage } from './pages/LoginPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { RegisterPage } from './pages/RegisterPage'
import { ResendConfirmationPage } from './pages/ResendConfirmationPage'
import { ResetPasswordPage } from './pages/ResetPasswordPage'

// Rutele din design (decizia 7). /confirmare, /resetare și /parola-uitata apar în emailurile trimise de backend.
export const routes: RouteObject[] = [
  {
    path: '/',
    element: (
      <RequireAuth>
        <HomePage />
      </RequireAuth>
    ),
  },
  { path: '/autentificare', element: <LoginPage /> },
  { path: '/inregistrare', element: <RegisterPage /> },
  { path: '/confirmare', element: <ConfirmEmailPage /> },
  { path: '/retrimite-confirmarea', element: <ResendConfirmationPage /> },
  { path: '/parola-uitata', element: <ForgotPasswordPage /> },
  { path: '/resetare', element: <ResetPasswordPage /> },
  { path: '*', element: <NotFoundPage /> },
]
