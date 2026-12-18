import { useQuery } from '@tanstack/react-query'
import { Bar, BarChart, CartesianGrid, Legend, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { Link } from 'react-router-dom'
import { api } from '../api/client'

const dia = (iso: string) => new Date(`${iso}T00:00:00`).toLocaleDateString('es-PE', { day: '2-digit', month: 'short' })

export default function Dashboard() {
  // Se refresca cada minuto para reflejar tickets que entran en riesgo o vencen.
  const { data, error, isLoading } = useQuery({ queryKey: ['kpis'], queryFn: api.kpis, refetchInterval: 60_000 })

  if (isLoading) return <p className="muted">Cargando…</p>
  if (error) return <div className="alert error">{error.message}</div>
  if (!data) return null

  const tendencia = data.tendencia.map((t) => ({ ...t, dia: dia(t.fecha) }))

  return (
    <>
      <div className="page-header">
        <div>
          <h1>Dashboard de soporte</h1>
          <p className="muted">Tickets activos en tiempo real · indicadores de los últimos 30 días</p>
        </div>
      </div>

      <section className="kpis">
        <Kpi label="Tickets activos" value={data.activos} />
        <Kpi label="Vencidos" value={data.vencidos} tone={data.vencidos > 0 ? 'bad' : undefined} link="/tickets?vista=vencidos" />
        <Kpi label="En riesgo (≥75 % del plazo)" value={data.enRiesgo} tone={data.enRiesgo > 0 ? 'warn' : undefined} />
        <Kpi label="Sin asignar" value={data.sinAsignar} link="/tickets?vista=sinAsignar" />
        <Kpi label="Cumplimiento SLA" value={`${data.cumplimientoSla} %`} tone={data.cumplimientoSla >= 90 ? 'good' : 'warn'} />
        <Kpi label="Resolución promedio" value={`${data.horasPromedioResolucion} h`} />
        <Kpi label="Primera respuesta promedio" value={`${data.horasPromedioPrimeraRespuesta} h`} />
        <Kpi label="Resueltos (30 días)" value={data.resueltosPeriodo} />
      </section>

      <section className="grid-2">
        <div className="card">
          <h2>Creados vs. resueltos (14 días)</h2>
          <ResponsiveContainer width="100%" height={260}>
            <LineChart data={tendencia}>
              <CartesianGrid strokeDasharray="3 3" stroke="#e5e7eb" />
              <XAxis dataKey="dia" fontSize={12} />
              <YAxis allowDecimals={false} fontSize={12} />
              <Tooltip />
              <Legend />
              <Line type="monotone" dataKey="creados" name="Creados" stroke="#6366f1" strokeWidth={2} dot={false} />
              <Line type="monotone" dataKey="resueltos" name="Resueltos" stroke="#10b981" strokeWidth={2} dot={false} />
            </LineChart>
          </ResponsiveContainer>
        </div>

        <div className="card">
          <h2>Cumplimiento SLA por prioridad (%)</h2>
          <ResponsiveContainer width="100%" height={260}>
            <BarChart data={data.cumplimientoPorPrioridad}>
              <CartesianGrid strokeDasharray="3 3" stroke="#e5e7eb" />
              <XAxis dataKey="nombre" fontSize={12} />
              <YAxis domain={[0, 100]} fontSize={12} />
              <Tooltip formatter={(v) => `${v} %`} />
              <Bar dataKey="cantidad" name="Cumplimiento" fill="#6366f1" radius={[4, 4, 0, 0]} />
            </BarChart>
          </ResponsiveContainer>
        </div>

        <div className="card">
          <h2>Carga activa por agente</h2>
          <BarList items={data.cargaPorAgente} empty="Sin tickets asignados" />
        </div>

        <div className="card">
          <h2>Activos por categoría</h2>
          <BarList items={data.activosPorCategoria} empty="Sin tickets activos" />
        </div>
      </section>
    </>
  )
}

function Kpi({ label, value, tone, link }: { label: string; value: string | number; tone?: 'good' | 'warn' | 'bad'; link?: string }) {
  const body = (
    <>
      <span>{label}</span>
      <strong>{value}</strong>
    </>
  )
  return link ? <Link to={link} className={`card kpi ${tone ?? ''}`}>{body}</Link> : <div className={`card kpi ${tone ?? ''}`}>{body}</div>
}

function BarList({ items, empty }: { items: { nombre: string; cantidad: number }[]; empty: string }) {
  if (items.length === 0) return <p className="muted">{empty}</p>
  const max = Math.max(...items.map((i) => i.cantidad))
  return (
    <ul className="bar-list">
      {items.map((i) => (
        <li key={i.nombre}>
          <span>{i.nombre}</span>
          <div className="track"><div style={{ width: `${(i.cantidad / max) * 100}%` }} /></div>
          <strong>{i.cantidad}</strong>
        </li>
      ))}
    </ul>
  )
}
