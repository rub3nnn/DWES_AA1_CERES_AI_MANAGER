import { useEffect, type ReactNode } from 'react'
import type { ApiError } from '../api/client'
import type { SortOrder } from '../api/types'

export function PageHeader({ title, subtitle, actions }: { title: ReactNode; subtitle?: ReactNode; actions?: ReactNode }) {
  return (
    <header className="page-header">
      <div>
        <h1>{title}</h1>
        {subtitle && <p className="muted">{subtitle}</p>}
      </div>
      {actions && <div className="row gap">{actions}</div>}
    </header>
  )
}

/** Muestra un error de la API con su código, mensaje y errores de validación. */
export function ErrorBanner({ error, onClose }: { error: ApiError | undefined; onClose?: () => void }) {
  if (!error) return null
  const fields = Object.entries(error.fieldErrors)
  return (
    <div className="alert alert-error" role="alert">
      <div className="row space-between">
        <strong>{error.status ? `${error.status} · ` : ''}{error.title}</strong>
        {onClose && <button className="link" onClick={onClose} aria-label="Cerrar">✕</button>}
      </div>
      {error.message !== error.title && <div>{error.message}</div>}
      {fields.length > 0 && (
        <ul>{fields.map(([field, msgs]) => msgs.map(m => <li key={field + m}><code>{field}</code>: {m}</li>))}</ul>
      )}
      {error.retryAfter && <div className="muted">Retry-After: {error.retryAfter} s</div>}
    </div>
  )
}

export function Badge({ on, onText = 'Activo', offText = 'Inactivo' }: { on: boolean; onText?: string; offText?: string }) {
  return <span className={`badge ${on ? 'badge-on' : 'badge-off'}`}>{on ? onText : offText}</span>
}

export function Loading() {
  return <div className="loading">Cargando…</div>
}

export function Empty({ children }: { children: ReactNode }) {
  return <div className="empty">{children}</div>
}

export interface SortState { sortBy?: string; order?: SortOrder }

/** Cabecera de tabla que alterna asc/desc en el campo indicado. */
export function SortTh({ field, label, sort, onSort, className }: {
  field: string; label: string; sort: SortState; onSort: (s: SortState) => void; className?: string
}) {
  const active = sort.sortBy === field
  const next: SortOrder = active && sort.order !== 'desc' ? 'desc' : 'asc'
  return (
    <th className={className}>
      <button className={`sort ${active ? 'sort-active' : ''}`} onClick={() => onSort({ sortBy: field, order: next })}>
        {label}<span className="sort-arrow">{active ? (sort.order === 'desc' ? '▼' : '▲') : '↕'}</span>
      </button>
    </th>
  )
}

export function Modal({ title, onClose, children, footer, wide }: {
  title: string; onClose: () => void; children: ReactNode; footer?: ReactNode; wide?: boolean
}) {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onClose()
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  return (
    <div className="modal-backdrop" onMouseDown={e => e.target === e.currentTarget && onClose()}>
      <div className={`modal ${wide ? 'modal-wide' : ''}`} role="dialog" aria-modal="true" aria-label={title}>
        <div className="modal-header">
          <h2>{title}</h2>
          <button className="link" onClick={onClose} aria-label="Cerrar">✕</button>
        </div>
        <div className="modal-body">{children}</div>
        {footer && <div className="modal-footer">{footer}</div>}
      </div>
    </div>
  )
}

export function Field({ label, hint, children }: { label: string; hint?: string; children: ReactNode }) {
  return (
    <label className="field">
      <span className="field-label">{label}</span>
      {children}
      {hint && <span className="field-hint">{hint}</span>}
    </label>
  )
}

/** Selector Sí/No/Todos para filtros booleanos opcionales. */
export function BoolSelect({ value, onChange, allText = 'Todos', yes = 'Activos', no = 'Inactivos' }: {
  value: boolean | undefined; onChange: (v: boolean | undefined) => void; allText?: string; yes?: string; no?: string
}) {
  return (
    <select value={value === undefined ? '' : String(value)}
            onChange={e => onChange(e.target.value === '' ? undefined : e.target.value === 'true')}>
      <option value="">{allText}</option>
      <option value="true">{yes}</option>
      <option value="false">{no}</option>
    </select>
  )
}

export function Stat({ label, value, sub }: { label: string; value: ReactNode; sub?: ReactNode }) {
  return (
    <div className="stat">
      <div className="stat-label">{label}</div>
      <div className="stat-value">{value}</div>
      {sub && <div className="stat-sub">{sub}</div>}
    </div>
  )
}

export function Meter({ value, max }: { value: number; max: number }) {
  const pct = max > 0 ? Math.min(100, (value / max) * 100) : 0
  const level = pct >= 100 ? 'meter-full' : pct >= 80 ? 'meter-warn' : ''
  return (
    <div className={`meter ${level}`} role="meter" aria-valuenow={value} aria-valuemin={0} aria-valuemax={max}>
      <div className="meter-fill" style={{ width: `${pct}%` }} />
    </div>
  )
}
