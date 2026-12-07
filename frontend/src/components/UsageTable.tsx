import { Link } from 'react-router'
import { fmtCost, fmtDateTime, fmtNumber } from '../api/format'
import type { UsageRecord } from '../api/types'
import { Empty, SortTh, type SortState } from './ui'

/** Tabla de consumos compartida por la ficha de usuario y la de modelo. */
export function UsageTable({ records, sort, onSort, showModel = true, showUser = false }: {
  records: UsageRecord[]; sort: SortState; onSort: (s: SortState) => void; showModel?: boolean; showUser?: boolean
}) {
  if (records.length === 0) return <Empty>No hay consumos con estos filtros.</Empty>
  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            <SortTh field="createdAt" label="Fecha" sort={sort} onSort={onSort} />
            {showUser && <th>Usuario</th>}
            {showModel && <th>Modelo</th>}
            <th>Clave</th>
            <th className="num">Entrada</th>
            <th className="num">Salida</th>
            <SortTh field="tokens" label="Tokens" sort={sort} onSort={onSort} className="num" />
            <SortTh field="cost" label="Coste" sort={sort} onSort={onSort} className="num" />
            <SortTh field="duration" label="Duración" sort={sort} onSort={onSort} className="num" />
          </tr>
        </thead>
        <tbody>
          {records.map(r => (
            <tr key={r.id}>
              <td>{fmtDateTime(r.createdAt)}</td>
              {showUser && <td><Link to={`/users/${r.userId}`}>#{r.userId}</Link></td>}
              {showModel && <td><Link to={`/models/${r.aiModelId}`}><code>{r.modelIdentifier}</code></Link></td>}
              <td>#{r.apiKeyId}</td>
              <td className="num">{fmtNumber(r.inputTokens)}</td>
              <td className="num">{fmtNumber(r.outputTokens)}</td>
              <td className="num"><strong>{fmtNumber(r.totalTokens)}</strong></td>
              <td className="num">{fmtCost(r.cost)}</td>
              <td className="num">{fmtNumber(r.durationMs)} ms</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
