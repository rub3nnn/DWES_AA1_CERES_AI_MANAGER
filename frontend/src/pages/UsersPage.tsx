import { useState } from 'react'
import { Link } from 'react-router'
import { plansApi, usersApi } from '../api/endpoints'
import type { User } from '../api/types'
import { useToast } from '../components/Toast'
import { toApiError, useAsync, useDebounced } from '../components/useAsync'
import { Badge, BoolSelect, Empty, ErrorBanner, Loading, PageHeader, SortTh, type SortState } from '../components/ui'
import { UserForm } from './UserForm'

export function UsersPage() {
  const toast = useToast()
  const [search, setSearch] = useState('')
  const [planId, setPlanId] = useState('')
  const [isActive, setIsActive] = useState<boolean>()
  const [sort, setSort] = useState<SortState>({ sortBy: 'name', order: 'asc' })
  const [editing, setEditing] = useState<User | 'new'>()
  const debouncedSearch = useDebounced(search)

  const plans = useAsync(() => plansApi.list(), [])
  const { data, error, loading, reload } = useAsync(
    () => usersApi.list({ search: debouncedSearch, planId: planId ? Number(planId) : undefined, isActive, ...sort }),
    [debouncedSearch, planId, isActive, sort.sortBy, sort.order],
  )

  const remove = async (u: User) => {
    if (!confirm(`¿Borrar a ${u.name}? Se borrarán también sus claves y consumos.`)) return
    try {
      await usersApi.remove(u.id)
      toast('success', `Usuario ${u.name} borrado.`)
      reload()
    } catch (err) {
      toast('error', toApiError(err).message)
    }
  }

  return (
    <>
      <PageHeader title="Usuarios" subtitle="Cada usuario tiene un plan y una o varias claves para usar la pasarela."
                  actions={<button className="btn btn-primary" onClick={() => setEditing('new')}>+ Nuevo usuario</button>} />

      <div className="filters">
        <input placeholder="Buscar por nombre o email…" value={search} onChange={e => setSearch(e.target.value)} />
        <select value={planId} onChange={e => setPlanId(e.target.value)}>
          <option value="">Todos los planes</option>
          {plans.data?.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
        </select>
        <BoolSelect value={isActive} onChange={setIsActive} />
      </div>

      <ErrorBanner error={error} />
      {loading && !data ? <Loading /> : data && data.length === 0 ? <Empty>No hay usuarios con estos filtros.</Empty> : data && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <SortTh field="name" label="Nombre" sort={sort} onSort={setSort} />
                <SortTh field="email" label="Email" sort={sort} onSort={setSort} />
                <SortTh field="plan" label="Plan" sort={sort} onSort={setSort} />
                <th>Estado</th>
                <SortTh field="createdAt" label="Alta" sort={sort} onSort={setSort} />
                <th />
              </tr>
            </thead>
            <tbody>
              {data.map(u => (
                <tr key={u.id}>
                  <td><Link to={`/users/${u.id}`}><strong>{u.name}</strong></Link></td>
                  <td>{u.email}</td>
                  <td><Link to={`/plans/${u.planId}`}>{u.planName}</Link></td>
                  <td><Badge on={u.isActive} /></td>
                  <td>{new Date(u.createdAt).toLocaleDateString('es-ES')}</td>
                  <td className="actions">
                    <button className="btn btn-sm" onClick={() => setEditing(u)}>Editar</button>
                    <button className="btn btn-sm btn-danger" onClick={() => remove(u)}>Borrar</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {editing && (
        <UserForm user={editing === 'new' ? undefined : editing} onClose={() => setEditing(undefined)}
                  onSaved={() => { toast('success', 'Usuario guardado.'); setEditing(undefined); reload() }} />
      )}
    </>
  )
}
