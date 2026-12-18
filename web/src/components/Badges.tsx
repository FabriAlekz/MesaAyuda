import { ESTADO_LABEL, SLA_LABEL, type Estado, type EstadoSla, type Prioridad } from '../api/types'

export function SlaBadge({ sla, escalado }: { sla: EstadoSla; escalado?: boolean }) {
  return (
    <span className={`badge sla-${sla}`} title={escalado ? 'Escalado al supervisor' : undefined}>
      {SLA_LABEL[sla]}{escalado ? ' ⚑' : ''}
    </span>
  )
}

export function PrioridadBadge({ prioridad }: { prioridad: Prioridad }) {
  return <span className={`badge prio-${prioridad}`}>{prioridad === 'Critica' ? 'Crítica' : prioridad}</span>
}

export function EstadoBadge({ estado }: { estado: Estado }) {
  return <span className="badge estado">{ESTADO_LABEL[estado]}</span>
}

/** Barra de consumo del plazo SLA (0 % a 100 % o más). */
export function SlaBar({ consumo, sla }: { consumo: number; sla: EstadoSla }) {
  const pct = Math.min(consumo, 1) * 100
  return (
    <div className="sla-bar" title={`${Math.round(consumo * 100)} % del plazo consumido`}>
      <div className={`fill sla-${sla}`} style={{ width: `${pct}%` }} />
    </div>
  )
}
