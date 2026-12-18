import { lazy, Suspense, type ReactNode } from 'react'
import { Navigate, Route, Routes } from 'react-router-dom'
import { useAuth } from './auth/AuthContext'
import Layout from './components/Layout'
import Login from './pages/Login'
import NewTicket from './pages/NewTicket'
import TicketDetail from './pages/TicketDetail'
import Tickets from './pages/Tickets'

// Recharts es pesado: el dashboard se carga bajo demanda.
const Dashboard = lazy(() => import('./pages/Dashboard'))

function RequireAuth({ children, staff = false }: { children: ReactNode; staff?: boolean }) {
  const { session, isStaff } = useAuth()
  if (!session) return <Navigate to="/login" replace />
  if (staff && !isStaff) return <Navigate to="/tickets" replace />
  return children
}

export default function App() {
  const { isStaff } = useAuth()
  return (
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route element={<RequireAuth><Layout /></RequireAuth>}>
        <Route index element={<Navigate to={isStaff ? '/dashboard' : '/tickets'} replace />} />
        <Route path="dashboard" element={<RequireAuth staff><Suspense fallback={<p className="muted">Cargando…</p>}><Dashboard /></Suspense></RequireAuth>} />
        <Route path="tickets" element={<Tickets />} />
        <Route path="tickets/nuevo" element={<NewTicket />} />
        <Route path="tickets/:id" element={<TicketDetail />} />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
