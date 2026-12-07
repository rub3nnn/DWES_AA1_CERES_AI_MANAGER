const numberFormat = new Intl.NumberFormat('es-ES')
const dateTimeFormat = new Intl.DateTimeFormat('es-ES', { dateStyle: 'short', timeStyle: 'short' })
const dateFormat = new Intl.DateTimeFormat('es-ES', { day: '2-digit', month: 'short' })

export const fmtNumber = (n: number) => numberFormat.format(n)

export const fmtEuro = (n: number) =>
  new Intl.NumberFormat('es-ES', { style: 'currency', currency: 'EUR' }).format(n)

/** Costes de IA: son céntimos, así que se muestran con 6 decimales. */
export const fmtCost = (n: number) => `$${n.toFixed(6)}`

export const fmtUsd = (n: number) => `$${n.toFixed(2)}`

export const fmtDateTime = (iso: string | null | undefined) => (iso ? dateTimeFormat.format(new Date(iso)) : '—')

export const fmtDay = (isoDay: string) => dateFormat.format(new Date(`${isoDay}T00:00:00Z`))

/** <input type="datetime-local"> trabaja en hora local sin zona: se pasa a ISO UTC. */
export const localInputToIso = (value: string) => (value ? new Date(value).toISOString() : undefined)

export const isoToLocalInput = (iso: string | null | undefined) => {
  if (!iso) return ''
  const d = new Date(iso)
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
}
