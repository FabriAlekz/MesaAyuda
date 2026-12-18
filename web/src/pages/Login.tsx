import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { api } from '../api/client'
import { useAuth } from '../auth/AuthContext'

const DEMO = [
  { email: 'supervisor@demo.pe', label: 'Supervisor' },
  { email: 'agente1@demo.pe', label: 'Agente' },
  { email: 'usuario@demo.pe', label: 'Solicitante' },
]

export default function Login() {
  const { session, login } = useAuth()
  const navigate = useNavigate()
  const [email, setEmail] = useState('supervisor@demo.pe')
  const [password, setPassword] = useState('Demo123!')
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)

  if (session) return <Navigate to="/" replace />

  async function submit(e: FormEvent) {
    e.preventDefault()
    setLoading(true)
    setError(null)
    try {
      login(await api.login(email, password))
      navigate('/')
    } catch (err) {
      setError(err instanceof Error ? err.message : 'No se pudo iniciar sesión.')
      setLoading(false)
    }
  }

  return (
    <div className="login-page">
      <form className="card login" onSubmit={submit}>
        <div className="brand big">Mesa<span>Ayuda</span></div>
        <p className="muted">Soporte TI con control de SLA</p>
        {error && <div className="alert error">{error}</div>}
        <label>Correo<input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required /></label>
        <label>Contraseña<input type="password" value={password} onChange={(e) => setPassword(e.target.value)} required /></label>
        <button type="submit" disabled={loading}>{loading ? 'Ingresando…' : 'Ingresar'}</button>
        <div className="demo">
          <span className="muted">Demo (contraseña <code>Demo123!</code>):</span>
          {DEMO.map((d) => (
            <button key={d.email} type="button" className="ghost small" onClick={() => { setEmail(d.email); setPassword('Demo123!') }}>
              {d.label}
            </button>
          ))}
        </div>
      </form>
    </div>
  )
}
