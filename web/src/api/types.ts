export type Rol = 'Solicitante' | 'Agente' | 'Supervisor'
export type Prioridad = 'Baja' | 'Media' | 'Alta' | 'Critica'
export type Categoria = 'Hardware' | 'Software' | 'Redes' | 'Accesos' | 'Otros'
export type Estado = 'Abierto' | 'EnProgreso' | 'EnEspera' | 'Resuelto' | 'Cerrado'
export type EstadoSla = 'EnPlazo' | 'EnRiesgo' | 'Vencido' | 'Cumplido' | 'Incumplido'

export interface Session {
  token: string
  userId: number
  nombre: string
  rol: Rol
}

export interface TicketSummary {
  id: number
  titulo: string
  categoria: Categoria
  prioridad: Prioridad
  estado: Estado
  solicitante: string
  agente: string | null
  creadoEn: string
  venceEn: string
  sla: EstadoSla
  consumoSla: number
  escalado: boolean
}

export interface Comment {
  id: number
  autor: string
  rolAutor: Rol
  texto: string
  interno: boolean
  creadoEn: string
}

export interface TicketDetail {
  resumen: TicketSummary
  descripcion: string
  agenteId: number | null
  primeraRespuestaEn: string | null
  resueltoEn: string | null
  estadosPermitidos: Estado[]
  comentarios: Comment[]
}

export interface TicketPage {
  items: TicketSummary[]
  page: number
  pageSize: number
  total: number
}

export interface CountItem {
  nombre: string
  cantidad: number
}

export interface Kpis {
  activos: number
  vencidos: number
  enRiesgo: number
  sinAsignar: number
  cumplimientoSla: number
  horasPromedioResolucion: number
  horasPromedioPrimeraRespuesta: number
  resueltosPeriodo: number
  activosPorCategoria: CountItem[]
  cargaPorAgente: CountItem[]
  cumplimientoPorPrioridad: CountItem[]
  tendencia: { fecha: string; creados: number; resueltos: number }[]
}

export interface Agent {
  id: number
  nombre: string
  rol: Rol
}

export const ESTADO_LABEL: Record<Estado, string> = {
  Abierto: 'Abierto',
  EnProgreso: 'En progreso',
  EnEspera: 'En espera',
  Resuelto: 'Resuelto',
  Cerrado: 'Cerrado',
}

export const SLA_LABEL: Record<EstadoSla, string> = {
  EnPlazo: 'En plazo',
  EnRiesgo: 'En riesgo',
  Vencido: 'Vencido',
  Cumplido: 'Cumplido',
  Incumplido: 'Incumplido',
}
