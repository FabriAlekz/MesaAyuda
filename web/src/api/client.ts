import type { Agent, Kpis, Session, TicketDetail, TicketPage } from './types'

const SESSION_KEY = 'mesaayuda.session'

export function loadSession(): Session | null {
  const raw = localStorage.getItem(SESSION_KEY)
  return raw ? (JSON.parse(raw) as Session) : null
}

export function saveSession(session: Session | null) {
  if (session) localStorage.setItem(SESSION_KEY, JSON.stringify(session))
  else localStorage.removeItem(SESSION_KEY)
}

/** Error de la API con el detalle de ProblemDetails (RFC 7807). */
export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const token = loadSession()?.token
  const response = await fetch(`/api${path}`, {
    ...init,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...init?.headers,
    },
  })

  if (response.status === 401 && token) {
    saveSession(null)
    window.location.assign('/login')
  }
  if (!response.ok) {
    const problem = await response.json().catch(() => null)
    const fieldErrors = problem?.errors ? Object.values<string[]>(problem.errors).flat().join(' ') : null
    const message =
      fieldErrors ?? problem?.detail ?? (response.status === 403 ? 'Su rol no tiene permiso para esta acción.' : 'Error inesperado.')
    throw new ApiError(response.status, message)
  }
  return (await response.json()) as T
}

const post = <T>(path: string, body?: unknown) =>
  request<T>(path, { method: 'POST', body: body === undefined ? undefined : JSON.stringify(body) })

export const api = {
  login: (email: string, password: string) => post<Session>('/auth/login', { email, password }),
  kpis: () => request<Kpis>('/dashboard/kpis'),
  agents: () => request<Agent[]>('/agents'),
  tickets: (params: Record<string, string | number | undefined>) => {
    const query = new URLSearchParams()
    for (const [k, v] of Object.entries(params)) if (v !== undefined && v !== '') query.set(k, String(v))
    return request<TicketPage>(`/tickets?${query}`)
  },
  ticket: (id: number) => request<TicketDetail>(`/tickets/${id}`),
  createTicket: (body: { titulo: string; descripcion: string; categoria: string; prioridad: string }) =>
    post<TicketDetail>('/tickets', body),
  take: (id: number) => post<TicketDetail>(`/tickets/${id}/take`),
  assign: (id: number, agenteId: number) => post<TicketDetail>(`/tickets/${id}/assign`, { agenteId }),
  changeStatus: (id: number, estado: string) => post<TicketDetail>(`/tickets/${id}/status`, { estado }),
  comment: (id: number, texto: string, interno: boolean) => post<TicketDetail>(`/tickets/${id}/comments`, { texto, interno }),
}
