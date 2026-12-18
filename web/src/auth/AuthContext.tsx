import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react'
import { loadSession, saveSession } from '../api/client'
import type { Session } from '../api/types'

interface AuthValue {
  session: Session | null
  isStaff: boolean
  login: (session: Session) => void
  logout: () => void
}

const AuthContext = createContext<AuthValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(loadSession)

  const login = useCallback((s: Session) => {
    saveSession(s)
    setSession(s)
  }, [])

  const logout = useCallback(() => {
    saveSession(null)
    setSession(null)
  }, [])

  const value = useMemo(
    () => ({ session, isStaff: session?.rol === 'Agente' || session?.rol === 'Supervisor', login, logout }),
    [session, login, logout],
  )
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth debe usarse dentro de AuthProvider')
  return ctx
}
