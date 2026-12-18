import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { api } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { EstadoBadge, PrioridadBadge, SlaBadge, SlaBar } from '../components/Badges'
import { formatRelativo } from '../components/format'

const VISTAS_STAFF = [
  { id: 'activos', label: 'Activos' },
  { id: 'mios', label: 'Asignados a mí' },
  { id: 'sinAsignar', label: 'Sin asignar' },
  { id: 'vencidos', label: 'Vencidos' },
  { id: 'todos', label: 'Historial' },
]
const VISTAS_SOLICITANTE = [
  { id: 'activos', label: 'Mis tickets activos' },
  { id: 'todos', label: 'Historial' },
]

export default function Tickets() {
  const { isStaff } = useAuth()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const vista = params.get('vista') ?? 'activos'
  const prioridad = params.get('prioridad') ?? ''
  const q = params.get('q') ?? ''
  const page = Number(params.get('page') ?? 1)
  const [search, setSearch] = useState(q)

  const { data, error, isFetching } = useQuery({
    queryKey: ['tickets', vista, prioridad, q, page],
    queryFn: () => api.tickets({ vista, prioridad, q, page, pageSize: 15 }),
    placeholderData: keepPreviousData,
  })

  function update(changes: Record<string, string>) {
    const next = new URLSearchParams(params)
    for (const [k, v] of Object.entries(changes)) if (v) next.set(k, v); else next.delete(k)
    if (!('page' in changes)) next.delete('page')
    setParams(next)
  }

  function submitSearch(e: FormEvent) {
    e.preventDefault()
    update({ q: search })
  }

  const totalPages = data ? Math.max(1, Math.ceil(data.total / data.pageSize)) : 1

  return (
    <>
      <div className="page-header">
        <div>
          <h1>Tickets</h1>
          <p className="muted">{isStaff ? 'Ordenados por vencimiento: lo más urgente primero.' : 'Sus solicitudes de soporte.'}</p>
        </div>
        <Link className="button" to="/tickets/nuevo">+ Nuevo ticket</Link>
      </div>

      <div className="tabs">
        {(isStaff ? VISTAS_STAFF : VISTAS_SOLICITANTE).map((v) => (
          <button key={v.id} className={vista === v.id ? 'tab active' : 'tab'} onClick={() => update({ vista: v.id })}>
            {v.label}
          </button>
        ))}
      </div>

      <div className="card">
        <form className="filters" onSubmit={submitSearch}>
          <input placeholder="Buscar por título o #número" value={search} onChange={(e) => setSearch(e.target.value)} />
          <select value={prioridad} onChange={(e) => update({ prioridad: e.target.value })}>
            <option value="">Todas las prioridades</option>
            <option value="Critica">Crítica</option>
            <option value="Alta">Alta</option>
            <option value="Media">Media</option>
            <option value="Baja">Baja</option>
          </select>
          <button type="submit" className="ghost">Buscar</button>
          {isFetching && <span className="muted">Actualizando…</span>}
        </form>

        {error && <div className="alert error">{error.message}</div>}

        <table>
          <thead>
            <tr>
              <th>#</th><th>Título</th><th>Prioridad</th><th>Estado</th>
              {isStaff && <th>Agente</th>}
              <th>SLA</th><th>Vence</th>
            </tr>
          </thead>
          <tbody>
            {data?.items.map((t) => (
              <tr key={t.id} onClick={() => navigate(`/tickets/${t.id}`)}>
                <td className="muted">#{t.id}</td>
                <td>
                  <strong>{t.titulo}</strong>
                  <div className="muted small">{t.categoria} · {t.solicitante}</div>
                </td>
                <td><PrioridadBadge prioridad={t.prioridad} /></td>
                <td><EstadoBadge estado={t.estado} /></td>
                {isStaff && <td>{t.agente ?? <span className="muted">—</span>}</td>}
                <td>
                  <SlaBadge sla={t.sla} escalado={t.escalado} />
                  <SlaBar consumo={t.consumoSla} sla={t.sla} />
                </td>
                <td className="small">{formatRelativo(t.venceEn)}</td>
              </tr>
            ))}
            {data?.items.length === 0 && (
              <tr><td colSpan={7} className="empty">No hay tickets en esta vista</td></tr>
            )}
          </tbody>
        </table>

        {data && data.total > 0 && (
          <div className="pager">
            <span className="muted">{data.total} tickets · página {page} de {totalPages}</span>
            <div>
              <button className="ghost small" disabled={page <= 1} onClick={() => update({ page: String(page - 1) })}>Anterior</button>
              <button className="ghost small" disabled={page >= totalPages} onClick={() => update({ page: String(page + 1) })}>Siguiente</button>
            </div>
          </div>
        )}
      </div>
    </>
  )
}
