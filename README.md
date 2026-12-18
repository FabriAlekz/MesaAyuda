# MesaAyuda

Mesa de ayuda para el área de TI. Los usuarios reportan problemas, los agentes los atienden y cada ticket tiene un plazo de resolución (SLA) que depende de su prioridad. Si un plazo vence, un servicio en segundo plano escala el ticket al supervisor. La API está hecha en .NET 8 y el frontend en React con TypeScript.

![Recorrido animado por MesaAyuda](docs/demo.gif)

[Ver el recorrido en MP4](docs/demo.mp4) (32 segundos, sin audio).

## Qué hace

Un usuario crea un ticket y elige la prioridad. El plazo sale de ahí: 4 horas para una crítica, 8 para una alta, 24 para una media y 72 para una baja. Los agentes ven la cola ordenada por vencimiento, con un semáforo que pasa a ámbar cuando se consume el 75 % del plazo y a rojo cuando vence. Un agente toma el ticket, conversa con el usuario y deja notas internas que el usuario nunca ve. El supervisor reparte el trabajo y sigue los indicadores en el dashboard.

| Rol | Puede |
|---|---|
| Solicitante | Crear tickets, ver solo los suyos y responder en ellos |
| Agente | Ver la cola, tomar tickets, cambiar su estado y dejar notas internas |
| Supervisor | Lo mismo que un agente, además de asignar tickets y ver el dashboard |

Un ticket sigue estos estados: `Abierto → EnProgreso ⇄ EnEspera → Resuelto → Cerrado`. Un ticket resuelto se puede reabrir. Las transiciones las valida el dominio, así que la API rechaza, por ejemplo, cerrar un ticket que nadie atendió.

| Cola de tickets | Conversación con nota interna |
|---|---|
| ![Lista de tickets con semáforo SLA](docs/video/shots/ma-tickets.png) | ![Detalle de un ticket](docs/video/shots/ma-detail.png) |

## Tecnologías

| Parte | Cómo está hecha |
|---|---|
| API | .NET 8 con Minimal APIs organizadas por casos de uso (vertical slices), EF Core 8, FluentValidation y JWT |
| Base de datos | SQL Server con migraciones. Las pruebas usan SQLite en memoria |
| Tareas en segundo plano | Un `BackgroundService` con `PeriodicTimer` revisa los tickets vencidos cada minuto |
| Frontend | React 19 con TypeScript, Vite, TanStack Query, React Router y Recharts |
| Pruebas | 25 pruebas con xUnit y FluentAssertions, incluidas pruebas de integración con `WebApplicationFactory` y `FakeTimeProvider` |
| Despliegue | Dockerfile multi-stage, `docker-compose` con SQL Server, health checks y GitHub Actions |

## Organización del código

Cada caso de uso vive en un archivo con su request, su validador y su endpoint. Para agregar una función nueva casi siempre basta con crear un archivo en `Features`.

```
src/MesaAyuda.Api/
├── Domain/          Entidades y reglas: Ticket, SlaPolicy, transiciones de estado
├── Data/            DbContext, migraciones y datos de ejemplo
├── Common/          JWT, manejo de errores y registro automático de endpoints
├── Features/
│   ├── Auth/Login.cs
│   ├── Tickets/     CreateTicket, ListTickets, GetTicket, UpdateTicket (assign, take, status, comments)
│   └── Dashboard/GetKpis.cs
└── Sla/SlaMonitor.cs   Servicio que escala los tickets vencidos
```

## Decisiones técnicas

- Todo cálculo de SLA recibe la hora de un `TimeProvider` inyectado. En las pruebas se usa `FakeTimeProvider`, que adelanta el reloj cinco horas para comprobar el escalamiento sin esperar.
- La entidad `Ticket` controla sus propias reglas: no deja iniciar la atención sin agente ni cerrar un ticket abierto. Los endpoints cargan datos, llaman al dominio y guardan.
- Los errores salen en formato ProblemDetails (RFC 7807): 400 si los datos no pasan la validación o el JSON está mal formado, 422 si se rompe una regla de negocio, 403 si el rol no alcanza y 404 si el recurso no existe.
- Pedir el ticket de otro usuario devuelve 404 y no 403. Así la API no confirma que ese ticket existe.
- Las notas internas se filtran en la API. El navegador del solicitante nunca las recibe.
- Cada endpoint implementa `IEndpoint` y se registra por reflexión al arrancar.

## Cómo ejecutarlo

Necesitas .NET SDK 8 o superior, Node.js 20 o superior y SQL Server (LocalDB viene con Visual Studio). Con Docker no hace falta nada más.

### Con Visual Studio 2022

1. Abre `MesaAyuda.sln`.
2. Marca `MesaAyuda.Api` como proyecto de inicio y elige el perfil `http`.
3. Pulsa F5. La primera vez se crea la base de datos y se cargan 60 días de tickets de ejemplo. Swagger queda en `http://localhost:5090/swagger`.

### Desde la terminal

```bash
dotnet run --project src/MesaAyuda.Api --launch-profile http
```

En otra terminal, el frontend:

```bash
cd web
npm install
npm run dev      # http://localhost:5173
```

### Con Docker

Levanta SQL Server, la API y el frontend servido con nginx:

```bash
docker compose up --build     # http://localhost:8080
```

### Usuarios de prueba

Todos usan la contraseña `Demo123!`.

| Correo | Rol |
|---|---|
| `supervisor@demo.pe` | Supervisor |
| `agente1@demo.pe` | Agente |
| `usuario@demo.pe` | Solicitante |

## Pruebas

```bash
dotnet test
```

En Visual Studio también se ejecutan desde Prueba > Explorador de pruebas.

Las pruebas de dominio revisan el vencimiento según la prioridad, las transiciones permitidas y prohibidas, el registro de la primera respuesta y el escalamiento. Las de integración levantan la API completa en memoria con SQLite. Prueban el inicio de sesión, que un solicitante no vea tickets ajenos y los permisos por rol. También recorren el flujo completo de tomar, comentar y resolver, verifican que las notas internas queden ocultas y que el escalamiento funcione con el reloj simulado. Por último revisan los indicadores, el health check y la respuesta ante un JSON mal formado.

## Endpoints principales

| Método | Ruta | Acceso |
|---|---|---|
| POST | `/api/auth/login` | Público |
| GET / POST | `/api/tickets` | Autenticado (`?vista=activos\|mios\|sinAsignar\|vencidos\|todos`) |
| GET | `/api/tickets/{id}` | Dueño del ticket o staff |
| POST | `/api/tickets/{id}/take` | Agente o supervisor |
| POST | `/api/tickets/{id}/assign` | Supervisor |
| POST | `/api/tickets/{id}/status` | Agente asignado o supervisor |
| POST | `/api/tickets/{id}/comments` | Dueño del ticket o staff |
| GET | `/api/dashboard/kpis` | Agente o supervisor |
| GET | `/health` | Público |

## Sobre el video

El recorrido animado se genera con código a partir de capturas reales de la aplicación. En `docs/video` están la página que dibuja cada cuadro, el guion de escenas y el script que graba los cuadros con Playwright y arma el MP4 y el GIF con ffmpeg. Las instrucciones para regenerarlo están en [docs/video/README.md](docs/video/README.md).
