import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router'
import { useAuth } from '../auth/useAuth'

// Wrap a page that needs a signed-in user. Others are sent to sign in, then back here.
export function RequireAuth({ children }: { children: ReactNode }) {
  const { player, loading } = useAuth()
  const location = useLocation()

  if (loading) return <p className="muted">Loading…</p>
  if (!player) return <Navigate to="/sign-in" replace state={{ from: location.pathname }} />
  return children
}
