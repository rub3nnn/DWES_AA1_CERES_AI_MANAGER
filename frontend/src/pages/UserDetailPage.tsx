import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { keysApi, modelsApi, usersApi } from '../api/endpoints'
import { fmtCost, fmtDateTime, fmtNumber, localInputToIso } from '../api/format'
import type { ApiKey } from '../api/types'
import { useToast } from '../components/Toast'
import { UsageTable } from '../components/UsageTable'
import { toApiError, useAsync } from '../components/useAsync'
import { Badge, BoolSelect, Empty, ErrorBanner, Field, Loading, Meter, PageHeader, Stat, type SortState } from '../components/ui'
import { CreateKeyModal, EditKeyModal } from './KeyModals'
import { UserForm } from './UserForm'

export function UserDetailPage() {
  const id = Number(useParams().id)
  const navigate = useNavigate()
  const toast = useToast()
  const [editingUser, setEditingUser] = useState(false)
  const [creatingKey, setCreatingKey] = useState(false)
  const [editingKey, setEditingKey] = useState<number>()
  const [keyFilter, setKeyFilter] = useState<boolean>()

  // Filtros de consumos
  const [modelId, setModelId] = useState('')
  const [apiKeyId, setApiKeyId] = useState('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [sort, setSort] = useState<SortState>({ sortBy: 'createdAt', order: 'desc' })

  const user = useAsync(() => usersApi.get(id), [id])
  const today = useAsync(() => usersApi.today(id), [id])
  const keys = useAsync(() => usersApi.keys(id, keyFilter), [id, keyFilter])
  const allKeys = useAsync(() => usersApi.keys(id), [id])
  const models = useAsync(() => modelsApi.list(), [])
  const usage = useAsync(
    () => usersApi.usage(id, {
      aiModelId: modelId ? Number(modelId) : undefined,
      apiKeyId: apiKeyId ? Number(apiKeyId) : undefined,
      from: localInputToIso(from), to: localInputToIso(to), ...sort,
    }),
    [id, modelId, apiKeyId, from, to, sort.sortBy, sort.order],
  )

  const reloadKeys = () => { keys.reload(); allKeys.reload() }

  const removeUser = async () => {
    if (!confirm('¿Borrar este usuario con todas sus claves y consumos?')) return
    try {
      await usersApi.remove(id)
      toast('success', 'Usuario borrado.')
      navigate('/users')
    } catch (err) {
      toast('error', toApiError(err).message)
    }
  }

  const toggleKey = async (k: ApiKey) => {
    try {
      await keysApi.update(k.id, { name: k.name, expiresAt: k.expiresAt, isActive: !k.isActive })
      toast('success', k.isActive ? `Clave «${k.name}» revocada.` : `Clave «${k.name}» reactivada.`)
      reloadKeys()
    } catch (err) {
      toast('error', toApiError(err).message)
    }
  }

  const removeKey = async (k: ApiKey) => {
    if (!confirm(`¿Borrar la clave «${k.name}»? Se borrará también su historial de consumos.`)) return
    try {
      await keysApi.remove(k.id)
      toast('success', 'Clave borrada.')
      reloadKeys()
      usage.reload()
      today.reload()
    } catch (err) {
      toast('error', toApiError(err).message)
    }
  }

  if (user.error) return <><Link to="/users" className="back">← Usuarios</Link><ErrorBanner error={user.error} /></>
  if (!user.data) return <Loading />
  const u = user.data
  const t = today.data

  return (
    <>
      <Link to="/users" className="back">← Usuarios</Link>
      <PageHeader title={<>{u.name} <Badge on={u.isActive} /></>}
                  subtitle={<>{u.email} · plan <Link to={`/plans/${u.planId}`}>{u.planName}</Link> · alta {fmtDateTime(u.createdAt)}</>}
                  actions={<>
                    <Link className="btn" to="/playground">Probar en Playground</Link>
                    <button className="btn" onClick={() => setEditingUser(true)}>Editar</button>
                    <button className="btn btn-danger" onClick={removeUser}>Borrar</button>
                  </>} />

      <section className="card">
        <div className="row space-between">
          <h2>Uso de hoy</h2>
          {t && <span className="muted">Se reinicia el {fmtDateTime(t.resetsAtUtc)}</span>}
        </div>
        <ErrorBanner error={today.error} />
        {t && (
          <>
            <Meter value={t.tokensUsedToday} max={t.dailyTokenLimit} />
            <div className="stats-grid">
              <Stat label="Tokens usados" value={fmtNumber(t.tokensUsedToday)} sub={`de ${fmtNumber(t.dailyTokenLimit)} (plan ${t.plan})`} />
              <Stat label="Restantes" value={fmtNumber(t.tokensRemaining)} />
              <Stat label="Peticiones hoy" value={fmtNumber(t.requestsToday)} />
              <Stat label="Coste hoy" value={fmtCost(t.costToday)} />
            </div>
          </>
        )}
      </section>

      <section className="card">
        <div className="row space-between">
          <h2>Claves de API</h2>
          <div className="row gap">
            <BoolSelect value={keyFilter} onChange={setKeyFilter} allText="Todas" yes="Activas" no="Revocadas" />
            <button className="btn btn-primary" onClick={() => setCreatingKey(true)}>+ Nueva clave</button>
          </div>
        </div>
        <ErrorBanner error={keys.error} />
        {keys.data && keys.data.length === 0 ? <Empty>No hay claves.</Empty> : keys.data && (
          <div className="table-wrap">
            <table>
              <thead>
                <tr><th>Nombre</th><th>Clave</th><th>Estado</th><th>Creada</th><th>Expira</th><th>Último uso</th><th /></tr>
              </thead>
              <tbody>
                {keys.data.map(k => {
                  const expired = k.expiresAt !== null && new Date(k.expiresAt) <= new Date()
                  return (
                    <tr key={k.id}>
                      <td><strong>{k.name}</strong> <span className="muted">#{k.id}</span></td>
                      <td><code>{k.hint}</code></td>
                      <td>{expired ? <span className="badge badge-warn">Expirada</span> : <Badge on={k.isActive} onText="Activa" offText="Revocada" />}</td>
                      <td>{fmtDateTime(k.createdAt)}</td>
                      <td>{k.expiresAt ? fmtDateTime(k.expiresAt) : 'Nunca'}</td>
                      <td>{fmtDateTime(k.lastUsedAt)}</td>
                      <td className="actions">
                        <button className="btn btn-sm" onClick={() => setEditingKey(k.id)}>Editar</button>
                        <button className="btn btn-sm" onClick={() => toggleKey(k)}>{k.isActive ? 'Revocar' : 'Reactivar'}</button>
                        <button className="btn btn-sm btn-danger" onClick={() => removeKey(k)}>Borrar</button>
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <section className="card">
        <h2>Historial de consumos</h2>
        <div className="filters">
          <Field label="Modelo">
            <select value={modelId} onChange={e => setModelId(e.target.value)}>
              <option value="">Todos</option>
              {models.data?.map(m => <option key={m.id} value={m.id}>{m.identifier}</option>)}
            </select>
          </Field>
          <Field label="Clave">
            <select value={apiKeyId} onChange={e => setApiKeyId(e.target.value)}>
              <option value="">Todas</option>
              {allKeys.data?.map(k => <option key={k.id} value={k.id}>{k.name} (#{k.id})</option>)}
            </select>
          </Field>
          <Field label="Desde"><input type="datetime-local" value={from} onChange={e => setFrom(e.target.value)} /></Field>
          <Field label="Hasta"><input type="datetime-local" value={to} onChange={e => setTo(e.target.value)} /></Field>
        </div>
        <ErrorBanner error={usage.error} />
        {usage.data && <UsageTable records={usage.data} sort={sort} onSort={setSort} />}
      </section>

      {editingUser && <UserForm user={u} onClose={() => setEditingUser(false)}
                                onSaved={() => { toast('success', 'Usuario guardado.'); setEditingUser(false); user.reload(); today.reload() }} />}
      {creatingKey && <CreateKeyModal userId={id} onClose={() => setCreatingKey(false)} onCreated={reloadKeys} />}
      {editingKey !== undefined && <EditKeyModal keyId={editingKey} onClose={() => setEditingKey(undefined)}
                                                 onSaved={() => { toast('success', 'Clave guardada.'); setEditingKey(undefined); reloadKeys() }} />}
    </>
  )
}
