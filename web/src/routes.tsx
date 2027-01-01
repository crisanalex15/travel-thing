import type { RouteObject } from 'react-router'
import { RequireAuth } from './auth/RequireAuth'
import { AccountPage } from './pages/AccountPage'
import { ConfirmEmailPage } from './pages/ConfirmEmailPage'
import { ForgotPasswordPage } from './pages/ForgotPasswordPage'
import { LoginPage } from './pages/LoginPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { RegisterPage } from './pages/RegisterPage'
import { ResendConfirmationPage } from './pages/ResendConfirmationPage'
import { ResetPasswordPage } from './pages/ResetPasswordPage'
import { PlannerPage } from './planner/PlannerPage'

// /confirmare, /resetare și /parola-uitata apar în emailurile trimise de backend.
// `/` e planificarea, publică; contul e pe `/cont` (planificare-web, decizia 9).
export const routes: RouteObject[] = [
  { path: '/', element: <PlannerPage /> },
  {
    path: '/cont',
    element: (
      <RequireAuth>
        <AccountPage />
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
