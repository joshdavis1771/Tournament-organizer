import { createContext, useContext } from 'react'
import type { Player } from '../api/types'

// Who is signed in, shared with every page through useAuth()
export interface AuthState {
  player: Player | null      // null when nobody is signed in
  loading: boolean           // true while checking a saved session on first load
  signIn: (email: string, password: string) => Promise<void>
  register: (email: string, password: string, gamerTag: string) => Promise<void>
  signOut: () => void
}

export const AuthContext = createContext<AuthState | null>(null)

export function useAuth() {
  const auth = useContext(AuthContext)
  if (!auth) throw new Error('useAuth must be used inside <AuthProvider>')
  return auth
}
