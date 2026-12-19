import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { clearTokens, getTokens, onSignedOut, saveTokens } from '../api/client'
import * as api from '../api/endpoints'
import type { Player } from '../api/types'
import { AuthContext } from './useAuth'

// Keeps track of who is signed in. Wraps the whole app in main.tsx.
export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [player, setPlayer] = useState<Player | null>(null)
  const [loading, setLoading] = useState(() => getTokens() !== null)

  // Pages show different things to different people (join codes, report buttons),
  // so throw away cached data whenever the signed-in user changes
  const changeUser = useCallback(
    (next: Player | null) => {
      setPlayer(next)
      queryClient.resetQueries()
    },
    [queryClient],
  )

  // On first load, pick up a session saved by an earlier visit
  useEffect(() => {
    if (!getTokens()) return
    api
      .getMe()
      .then(setPlayer)
      .catch(() => clearTokens())
      .finally(() => setLoading(false))
  }, [])

  // The API client calls this when a session has expired and can't be refreshed
  useEffect(() => onSignedOut(() => changeUser(null)), [changeUser])

  const signIn = useCallback(
    async (email: string, password: string) => {
      saveTokens(await api.login(email, password))
      changeUser(await api.getMe())
    },
    [changeUser],
  )

  const register = useCallback(
    async (email: string, password: string, gamerTag: string) => {
      saveTokens(await api.register(email, password, gamerTag))
      changeUser(await api.getMe())
    },
    [changeUser],
  )

  const signOut = useCallback(() => {
    clearTokens()
    changeUser(null)
  }, [changeUser])

  const value = useMemo(
    () => ({ player, loading, signIn, register, signOut }),
    [player, loading, signIn, register, signOut],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
