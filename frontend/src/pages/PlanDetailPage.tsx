import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { plansApi } from '../api/endpoints'
import { fmtEuro, fmtNumber } from '../api/format'
import { useToast } from '../components/Toast'
import { toApiError, useAsync } from '../components/useAsync'
import { Badge, Empty, ErrorBanner, Loading, PageHeader, SortTh, Stat, type SortState } from '../components/ui'
import { PlanForm } from './PlanForm'

export function PlanDetailPage() {
  const id = Number(useParams().id)
  const navigate = useNavigate()
  const toast = useToast()
  const [editing, setEditing] = useState(false)
  const [sort, setSort] = useState<SortState>({ sortBy: 'name', order: 'asc' })

  const plan = useAsync(() => plansApi.get(id), [id])
  const users = useAsync(() => plansApi.users(id, sort), [id, sort.sortBy, sort.order])

  const remove = async () => {
    if (!confirm('¿Borrar este plan?')) return
    try {
      await plansApi.remove(id)
      toast('success', 'Plan borrado.')
      navigate('/plans')
    } catch (err) {
      toast('error', toApiError(err).message)
    }
  }

  if (plan.error) return <><Link to="/plans" className="back">← Planes</Link><ErrorBanner error={plan.error} /></>
  if (!plan.data) return <Loading />
  const p = plan.data

  return (
    <>
      <Link to="/plans" className="back">← Planes</Link>
      <PageHeader title={<>{p.name} <Badge on={p.isActive} /></>} subtitle={`Plan #${p.id}`}
                  actions={<>
                    <button className="btn" onClick={() => setEditing(true)}>Editar</button>
                    <button className="btn btn-danger" onClick={remove}>Borrar</button>
                  </>} />

      <div className="stats-grid">
        <Stat label="Límite diario" value={fmtNumber(p.dailyTokenLimit)} sub="tokens" />
        <Stat label="Precio mensual" value={fmtEuro(p.monthlyPrice)} />
        <Stat label="Usuarios" value={users.data ? users.data.length : '…'} />
      </div>

      <section className="card">
        <h2>Usuarios del plan</h2>
        <ErrorBanner error={users.error} />
        {users.data && users.data.length === 0 ? <Empty>Este plan no tiene usuarios.</Empty> : users.data && (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <SortTh field="name" label="Nombre" sort={sort} onSort={setSort} />
                  <SortTh field="email" label="Email" sort={sort} onSort={setSort} />
                  <th>Estado</th>
                  <SortTh field="createdAt" label="Alta" sort={sort} onSort={setSort} />
                </tr>
              </thead>
              <tbody>
                {users.data.map(u => (
                  <tr key={u.id}>
                    <td><Link to={`/users/${u.id}`}>{u.name}</Link></td>
                    <td>{u.email}</td>
                    <td><Badge on={u.isActive} /></td>
                    <td>{new Date(u.createdAt).toLocaleDateString('es-ES')}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {editing && <PlanForm plan={p} onClose={() => setEditing(false)}
                            onSaved={() => { toast('success', 'Plan guardado.'); setEditing(false); plan.reload() }} />}
    </>
  )
}
