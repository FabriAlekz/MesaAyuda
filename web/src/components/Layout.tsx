import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

export default function Layout() {
  const { session, isStaff, logout } = useAuth()
  const navigate = useNavigate()

  return (
    <div className="layout">
      <header className="topbar">
        <div className="brand">Mesa<span>Ayuda</span></div>
        <nav>
          {isStaff && <NavLink to="/dashboard">Dashboard</NavLink>}
          <NavLink to="/tickets" end>Tickets</NavLink>
          <NavLink to="/tickets/nuevo">Nuevo ticket</NavLink>
        </nav>
        <div className="user">
          <span>{session?.nombre} · <strong>{session?.rol}</strong></span>
          <button className="ghost" onClick={() => { logout(); navigate('/login') }}>Salir</button>
        </div>
      </header>
      <main className="content">
        <Outlet />
      </main>
    </div>
  )
}
