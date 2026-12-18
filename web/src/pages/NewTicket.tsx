import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { api } from '../api/client'

const SLA_HORAS = { Critica: 4, Alta: 8, Media: 24, Baja: 72 } as const

export default function NewTicket() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [form, setForm] = useState({ titulo: '', descripcion: '', categoria: 'Software', prioridad: 'Media' as keyof typeof SLA_HORAS })

  const create = useMutation({
    mutationFn: api.createTicket,
    onSuccess: (ticket) => {
      queryClient.invalidateQueries({ queryKey: ['tickets'] })
      navigate(`/tickets/${ticket.resumen.id}`)
    },
  })

  function submit(e: FormEvent) {
    e.preventDefault()
    create.mutate(form)
  }

  return (
    <>
      <div className="page-header">
        <div>
          <h1>Nuevo ticket</h1>
          <p className="muted">Describa el problema. El plazo de atención depende de la prioridad.</p>
        </div>
      </div>

      <form className="card form" onSubmit={submit}>
        {create.error && <div className="alert error">{create.error.message}</div>}
        <label>Título
          <input value={form.titulo} onChange={(e) => setForm({ ...form, titulo: e.target.value })} placeholder="Ej. No puedo acceder a la VPN" required minLength={5} maxLength={150} />
        </label>
        <div className="row">
          <label>Categoría
            <select value={form.categoria} onChange={(e) => setForm({ ...form, categoria: e.target.value })}>
              {['Hardware', 'Software', 'Redes', 'Accesos', 'Otros'].map((c) => <option key={c}>{c}</option>)}
            </select>
          </label>
          <label>Prioridad
            <select value={form.prioridad} onChange={(e) => setForm({ ...form, prioridad: e.target.value as keyof typeof SLA_HORAS })}>
              <option value="Baja">Baja</option>
              <option value="Media">Media</option>
              <option value="Alta">Alta</option>
              <option value="Critica">Crítica (servicio detenido)</option>
            </select>
          </label>
        </div>
        <p className="hint">Plazo de resolución: <strong>{SLA_HORAS[form.prioridad]} horas</strong></p>
        <label>Descripción
          <textarea rows={6} value={form.descripcion} onChange={(e) => setForm({ ...form, descripcion: e.target.value })} placeholder="¿Qué ocurre? ¿Desde cuándo? ¿Qué mensaje de error aparece?" required />
        </label>
        <div>
          <button type="submit" disabled={create.isPending}>{create.isPending ? 'Enviando…' : 'Crear ticket'}</button>
        </div>
      </form>
    </>
  )
}
