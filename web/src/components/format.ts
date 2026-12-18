const fecha = new Intl.DateTimeFormat('es-PE', { dateStyle: 'short', timeStyle: 'short' })
const relativa = new Intl.RelativeTimeFormat('es', { numeric: 'auto' })

export const formatFecha = (iso: string) => fecha.format(new Date(iso.endsWith('Z') ? iso : `${iso}Z`))

/** "en 3 horas", "hace 2 días"… */
export function formatRelativo(iso: string) {
  const diffMin = (new Date(iso.endsWith('Z') ? iso : `${iso}Z`).getTime() - Date.now()) / 60000
  const abs = Math.abs(diffMin)
  if (abs < 60) return relativa.format(Math.round(diffMin), 'minute')
  if (abs < 60 * 48) return relativa.format(Math.round(diffMin / 60), 'hour')
  return relativa.format(Math.round(diffMin / 1440), 'day')
}
