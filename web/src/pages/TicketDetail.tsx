import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import { api } from '../api/client'
import { ESTADO_LABEL, type TicketDetail as Detail } from '../api/types'
import { useAuth } from '../auth/AuthContext'
import { EstadoBadge, PrioridadBadge, SlaBadge, SlaBar } from '../components/Badges'
import { formatFecha, formatRelativo } from '../components/format'

export default function TicketDetail() {
  const id = Number(useParams().id)
  const { session, isStaff } = useAuth()
  const queryClient = useQueryClient()
  const [texto, setTexto] = useState('')
  const [interno, setInterno] = useState(false)

  const { data, error, isLoading } = useQuery({ queryKey: ['ticket', id], queryFn: () => api.ticket(id) })
  const agents = useQuery({ queryKey: ['agents'], queryFn: api.agents, enabled: session?.rol === 'Supervisor' })

  // Todas las acciones devuelven el ticket actualizado: se guarda directamente en la caché.
  const action = useMutation({
    mutationFn: (fn: () => Promise<Detail>) => fn(),
    onSuccess: (ticket) => {
      queryClient.setQueryData(['ticket', id], ticket)
      queryClient.invalidateQueries({ queryKey: ['tickets'] })
      queryClient.invalidateQueries({ queryKey: ['kpis'] })
    },
  })

  if (isLoading) return <p className="muted">Cargando…</p>
  if (error) return <div className="alert error">{error.message} <Link to="/tickets">Volver</Link></div>
  if (!data) return null
  const t = data.resumen

  function comentar(e: FormEvent) {
    e.preventDefault()
    action.mutate(() => api.comment(id, texto, interno), { onSuccess: () => { setTexto(''); setInterno(false) } })
  }

  return (
    <>
      <Link to="/tickets" className="back">← Tickets</Link>
      <div className="page-header">
        <div>
          <h1><span className="muted">#{t.id}</span> {t.titulo}</h1>
          <div className="badges">
            <PrioridadBadge prioridad={t.prioridad} />
            <EstadoBadge estado={t.estado} />
            <SlaBadge sla={t.sla} escalado={t.escalado} />
            <span className="muted small">{t.categoria}</span>
          </div>
        </div>
      </div>

      {action.error && <div className="alert error">{action.error.message}</div>}

      <div className="detail-grid">
        <section>
          <div className="card">
            <p className="descripcion">{data.descripcion}</p>
            <p className="muted small">Reportado por {t.solicitante} · {formatFecha(t.creadoEn)}</p>
          </div>

          <h2 className="section-title">Conversación</h2>
          <div className="timeline">
            {data.comentarios.map((c) => (
              <article key={c.id} className={`comment ${c.interno ? 'interno' : ''} ${c.rolAutor === 'Solicitante' ? 'cliente' : ''}`}>
                <header>
                  <strong>{c.autor}</strong> <span className="muted small">{c.rolAutor} · {formatFecha(c.creadoEn)}</span>
                  {c.interno && <span className="badge interno-tag">Nota interna</span>}
                </header>
                <p>{c.texto}</p>
              </article>
            ))}
            {data.comentarios.length === 0 && <p className="muted">Aún no hay comentarios.</p>}
          </div>

          {t.estado !== 'Cerrado' && (
            <form className="card comment-form" onSubmit={comentar}>
              <textarea rows={3} value={texto} onChange={(e) => setTexto(e.target.value)} placeholder="Escriba una respuesta…" required />
              <div className="row between">
                {isStaff ? (
                  <label className="check"><input type="checkbox" checked={interno} onChange={(e) => setInterno(e.target.checked)} /> Nota interna (no la ve el solicitante)</label>
                ) : <span />}
                <button type="submit" disabled={action.isPending || !texto.trim()}>Enviar</button>
              </div>
            </form>
          )}
        </section>

        <aside className="card side">
          <h2>SLA</h2>
          <SlaBar consumo={t.consumoSla} sla={t.sla} />
          <dl>
            <dt>Vence</dt><dd>{formatFecha(t.venceEn)}<br /><span className="muted small">{formatRelativo(t.venceEn)}</span></dd>
            <dt>Primera respuesta</dt><dd>{data.primeraRespuestaEn ? formatFecha(data.primeraRespuestaEn) : '—'}</dd>
            <dt>Resuelto</dt><dd>{data.resueltoEn ? formatFecha(data.resueltoEn) : '—'}</dd>
            <dt>Agente</dt><dd>{t.agente ?? 'Sin asignar'}</dd>
          </dl>

          {isStaff && t.estado !== 'Cerrado' && t.estado !== 'Resuelto' && data.agenteId !== session?.userId && (
            <button className="ghost" disabled={action.isPending} onClick={() => action.mutate(() => api.take(id))}>
              Tomar ticket
            </button>
          )}

          {session?.rol === 'Supervisor' && agents.data && t.estado !== 'Cerrado' && t.estado !== 'Resuelto' && (
            <label>Asignar a
              <select value={data.agenteId ?? ''} onChange={(e) => action.mutate(() => api.assign(id, Number(e.target.value)))}>
                <option value="" disabled>Seleccione…</option>
                {agents.data.map((a) => <option key={a.id} value={a.id}>{a.nombre}</option>)}
              </select>
            </label>
          )}

          {data.estadosPermitidos.length > 0 && (
            <div className="actions">
              <span className="muted small">Cambiar estado</span>
              {data.estadosPermitidos.map((e) => (
                <button key={e} className={e === 'Resuelto' ? '' : 'ghost'} disabled={action.isPending}
                  onClick={() => action.mutate(() => api.changeStatus(id, e))}>
                  {e === 'EnProgreso' && t.estado === 'Resuelto' ? 'Reabrir' : ESTADO_LABEL[e]}
                </button>
              ))}
            </div>
          )}
        </aside>
      </div>
    </>
  )
}
