import { useState } from 'react'
import { Link } from 'react-router'
import { plansApi } from '../api/endpoints'
import { fmtEuro, fmtNumber } from '../api/format'
import type { Plan } from '../api/types'
import { useToast } from '../components/Toast'
import { toApiError, useAsync, useDebounced } from '../components/useAsync'
import { Badge, BoolSelect, Empty, ErrorBanner, Loading, PageHeader, SortTh, type SortState } from '../components/ui'
import { PlanForm } from './PlanForm'

export function PlansPage() {
  const toast = useToast()
  const [name, setName] = useState('')
  const [isActive, setIsActive] = useState<boolean>()
  const [minDailyLimit, setMinDailyLimit] = useState('')
  const [sort, setSort] = useState<SortState>({ sortBy: 'dailyLimit', order: 'asc' })
  const [editing, setEditing] = useState<Plan | 'new'>()
  const debouncedName = useDebounced(name)

  const { data, error, loading, reload } = useAsync(
    () => plansApi.list({ name: debouncedName, isActive, minDailyLimit: minDailyLimit ? Number(minDailyLimit) : undefined, ...sort }),
    [debouncedName, isActive, minDailyLimit, sort.sortBy, sort.order],
  )

  const remove = async (plan: Plan) => {
    if (!confirm(`¿Borrar el plan "${plan.name}"?`)) return
    try {
      await plansApi.remove(plan.id)
      toast('success', `Plan "${plan.name}" borrado.`)
      reload()
    } catch (err) {
      toast('error', toApiError(err).message)
    }
  }

  return (
    <>
      <PageHeader title="Planes" subtitle="Cada plan fija cuántos tokens al día puede gastar un usuario."
                  actions={<button className="btn btn-primary" onClick={() => setEditing('new')}>+ Nuevo plan</button>} />

      <div className="filters">
        <input placeholder="Buscar por nombre…" value={name} onChange={e => setName(e.target.value)} />
        <BoolSelect value={isActive} onChange={setIsActive} />
        <input type="number" placeholder="Límite mínimo" value={minDailyLimit} onChange={e => setMinDailyLimit(e.target.value)} />
      </div>

      <ErrorBanner error={error} />
      {loading && !data ? <Loading /> : data && data.length === 0 ? <Empty>No hay planes con estos filtros.</Empty> : data && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <SortTh field="name" label="Nombre" sort={sort} onSort={setSort} />
                <SortTh field="dailyLimit" label="Límite diario" sort={sort} onSort={setSort} className="num" />
                <SortTh field="price" label="Precio/mes" sort={sort} onSort={setSort} className="num" />
                <th>Estado</th>
                <SortTh field="createdAt" label="Creado" sort={sort} onSort={setSort} />
                <th />
              </tr>
            </thead>
            <tbody>
              {data.map(p => (
                <tr key={p.id}>
                  <td><Link to={`/plans/${p.id}`}><strong>{p.name}</strong></Link></td>
                  <td className="num">{fmtNumber(p.dailyTokenLimit)}</td>
                  <td className="num">{fmtEuro(p.monthlyPrice)}</td>
                  <td><Badge on={p.isActive} /></td>
                  <td>{new Date(p.createdAt).toLocaleDateString('es-ES')}</td>
                  <td className="actions">
                    <button className="btn btn-sm" onClick={() => setEditing(p)}>Editar</button>
                    <button className="btn btn-sm btn-danger" onClick={() => remove(p)}>Borrar</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {editing && (
        <PlanForm plan={editing === 'new' ? undefined : editing} onClose={() => setEditing(undefined)}
                  onSaved={() => { toast('success', 'Plan guardado.'); setEditing(undefined); reload() }} />
      )}
    </>
  )
}
