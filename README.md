# MesaAyuda: mesa de ayuda con control de SLA

Sistema de tickets de soporte TI. Cada ticket tiene un **plazo de atención (SLA)** según su prioridad. Un servicio en segundo plano **escala automáticamente** los tickets vencidos, y un **dashboard** muestra el cumplimiento en tiempo real.

![Dashboard](docs/dashboard.jpg)

## Funcionalidades

| Rol | Puede |
|-----|-------|
| **Solicitante** | Crear tickets, ver **solo los suyos**, conversar con soporte |
| **Agente** | Ver la cola ordenada por vencimiento, tomar tickets, cambiar estado, dejar **notas internas** |
| **Supervisor** | Todo lo anterior, además de **asignar** tickets a agentes y ver el dashboard de KPIs |

- **SLA por prioridad**: Crítica 4 h, Alta 8 h, Media 24 h, Baja 72 h. Semáforo *En plazo / En riesgo (≥75 %) / Vencido*.
- **Máquina de estados** validada en el dominio: `Abierto → EnProgreso ⇄ EnEspera → Resuelto → Cerrado`, con reapertura.
- **Escalamiento automático**: un `BackgroundService` con `PeriodicTimer` marca los tickets vencidos.
- **Métricas**: cumplimiento SLA, tiempo de resolución, tiempo de primera respuesta, carga por agente y tendencia de 14 días.
- **Notas internas**: el solicitante nunca las recibe. El filtrado lo hace la API, no la interfaz.

![Tickets](docs/tickets.jpg)

## Stack

| Capa | Tecnología |
|------|-----------|
| API | .NET 8, **Minimal APIs** organizadas en *vertical slices*, EF Core 8, FluentValidation, JWT |
| Base de datos | SQL Server (migraciones) · SQLite (pruebas) |
| Frontend | React 19 + TypeScript, Vite, TanStack Query, React Router, Recharts |
| Calidad | xUnit, FluentAssertions, `WebApplicationFactory`, `FakeTimeProvider` |
| DevOps | Docker multi-stage, docker-compose, GitHub Actions, health checks |

## Arquitectura: vertical slices

Cada caso de uso vive en un solo archivo, con su request, su validador y su endpoint. Así, agregar una funcionalidad no obliga a tocar cinco capas.

```
src/MesaAyuda.Api/
├── Domain/          Entidades y reglas: Ticket, SlaPolicy, transiciones
├── Data/            DbContext, migraciones, datos demo
├── Common/          JWT, ProblemDetails, registro automático de endpoints
├── Features/
│   ├── Auth/Login.cs
│   ├── Tickets/     CreateTicket, ListTickets, GetTicket, UpdateTicket (assign/take/status/comments)
│   └── Dashboard/GetKpis.cs
└── Sla/SlaMonitor.cs   BackgroundService de escalamiento
```

Decisiones destacadas:

- **`TimeProvider` inyectado**: toda la lógica de SLA depende del reloj. En las pruebas se usa `FakeTimeProvider` para "adelantar" 5 horas y verificar el escalamiento sin esperar.
- **Reglas en el dominio**: `Ticket` protege sus invariantes (no se puede cerrar un ticket abierto, ni iniciar sin agente). Los endpoints solo orquestan.
- **Errores RFC 7807**: validación → 400 con errores por campo, regla de negocio → 422, sin permiso → 403, no encontrado → 404.
- **Privacidad por diseño**: el ticket de otro usuario responde 404, no 403, para no revelar que existe.
- **Endpoints autodescubiertos**: cada slice implementa `IEndpoint` y se registra por reflexión.

## Ejecutar en local

Requisitos: .NET SDK 9 o superior (el proyecto apunta a net8.0), Node 20+ y SQL Server LocalDB, o Docker.

```bash
# API: crea la BD, aplica migraciones y carga 60 días de datos demo
dotnet run --project src/MesaAyuda.Api --launch-profile http   # http://localhost:5090/swagger

# Frontend (en otra terminal)
cd web && npm install && npm run dev                            # http://localhost:5173
```

Con Docker (SQL Server + API + frontend con nginx):

```bash
docker compose up --build     # http://localhost:8080
```

### Usuarios demo (contraseña `Demo123!`)

| Correo | Rol |
|--------|-----|
| supervisor@demo.pe | Supervisor |
| agente1@demo.pe | Agente |
| usuario@demo.pe | Solicitante |

## Pruebas

```bash
dotnet test
```

24 pruebas en total:

- **Unitarias de dominio**: cálculo de vencimiento por prioridad, transiciones válidas e inválidas, primera respuesta, escalamiento.
- **Integración de punta a punta**: la API completa en memoria con SQLite. Cubren autenticación, aislamiento entre solicitantes, autorización por rol, el flujo completo (tomar, comentar, resolver), notas internas ocultas, escalamiento con reloj simulado, KPIs y health check.

## Endpoints principales

| Método | Ruta | Acceso |
|--------|------|--------|
| POST | `/api/auth/login` | público |
| GET/POST | `/api/tickets` | autenticado (`?vista=activos\|mios\|sinAsignar\|vencidos\|todos`) |
| GET | `/api/tickets/{id}` | dueño o staff |
| POST | `/api/tickets/{id}/take` | agente o supervisor |
| POST | `/api/tickets/{id}/assign` | supervisor |
| POST | `/api/tickets/{id}/status` | agente asignado o supervisor |
| POST | `/api/tickets/{id}/comments` | dueño o staff |
| GET | `/api/dashboard/kpis` | agente o supervisor |
| GET | `/health` | público |
