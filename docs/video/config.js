// Guion del video de MesaAyuda. Coordenadas en píxeles de las capturas (1440×860).
window.FILM = {
  title: 'Mesa<span>Ayuda</span>',
  tagline: 'Soporte TI con plazos SLA y escalamiento automático',
  accent: '#818cf8', glow1: 'rgba(99,102,241,.38)', glow2: 'rgba(16,185,129,.22)', grid: 'rgba(129,140,248,.16)',
  cover: ['ma-tickets', 'ma-dashboard', 'ma-detail'],
  ring: ['ma-dashboard', 'ma-tickets', 'ma-detail', 'ma-new', 'ma-login'],
  badges: ['.NET 8 Minimal APIs', 'Vertical slices', 'React + TypeScript', 'BackgroundService', 'Docker', '25 pruebas'],
  scenes: [
    {
      img: 'ma-new', url: 'localhost:5173/tickets/nuevo',
      title: 'El usuario reporta el problema',
      text: 'Al elegir la prioridad ve su plazo: crítica 4 h, alta 8 h, media 24 h, baja 72 h.',
      cursor: { from: [700, 700], to: [180, 556], t0: .9, t1: 1.7 },
      focus: { x: 129, y: 328, w: 678, h: 35, zoom: 1.6, t0: 2.0, label: 'La prioridad define el plazo SLA' },
    },
    {
      img: 'ma-tickets', url: 'localhost:5173/tickets',
      title: 'La cola se ordena por urgencia',
      text: 'Arriba lo que vence primero. El semáforo pasa a ámbar al 75 % del plazo y a rojo cuando vence.',
      focus: { x: 1015, y: 330, w: 150, h: 330, zoom: 1.5, t0: 1.6, label: 'Semáforo SLA de cada ticket' },
    },
    {
      img: 'ma-detail', url: 'localhost:5173/tickets/186',
      title: 'Respuestas al usuario y notas internas',
      text: 'El agente conversa con el usuario. Las notas internas, en amarillo, nunca le llegan: la API las filtra.',
      focus: { x: 108, y: 418, w: 884, h: 73, zoom: 1.35, t0: 1.6, label: 'Nota interna: el solicitante no la ve' },
    },
    {
      img: 'ma-tickets', url: 'localhost:5173/tickets?vista=vencidos',
      title: 'Si el plazo vence, se escala solo',
      text: 'Un servicio en segundo plano revisa los tickets cada minuto y marca los vencidos para el supervisor.',
      extra: 'sla', capY: 95,
    },
    {
      img: 'ma-dashboard', url: 'localhost:5173/dashboard',
      title: 'El supervisor lo mide todo',
      text: 'Cumplimiento de SLA, tiempo de resolución y carga por agente, actualizados cada minuto.',
      focus: { x: 108, y: 160, w: 1224, h: 108, zoom: 1.45, t0: 1.6, label: 'Indicadores de los últimos 30 días' },
    },
  ],
};
