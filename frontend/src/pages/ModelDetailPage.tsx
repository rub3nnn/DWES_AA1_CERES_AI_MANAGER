import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { modelsApi } from '../api/endpoints'
import { fmtCost, fmtNumber, fmtUsd, localInputToIso } from '../api/format'
import { useToast } from '../components/Toast'
import { UsageTable } from '../components/UsageTable'
import { toApiError, useAsync } from '../components/useAsync'
import { Badge, ErrorBanner, Field, Loading, PageHeader, Stat, type SortState } from '../components/ui'
import { ModelForm } from './ModelForm'

export function ModelDetailPage() {
  const id = Number(useParams().id)
  const navigate = useNavigate()
  const toast = useToast()
  const [editing, setEditing] = useState(false)
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [sort, setSort] = useState<SortState>({ sortBy: 'createdAt', order: 'desc' })

  const model = useAsync(() => modelsApi.get(id), [id])
  const usage = useAsync(
    () => modelsApi.usage(id, { from: localInputToIso(from), to: localInputToIso(to), ...sort }),
    [id, from, to, sort.sortBy, sort.order],
  )

  const remove = async () => {
    if (!confirm('¿Borrar este modelo?')) return
    try {
      await modelsApi.remove(id)
      toast('success', 'Modelo borrado.')
      navigate('/models')
    } catch (err) {
      toast('error', toApiError(err).message)
    }
  }

  if (model.error) return <><Link to="/models" className="back">← Modelos</Link><ErrorBanner error={model.error} /></>
  if (!model.data) return <Loading />
  const m = model.data
  const records = usage.data ?? []
  const totalCost = records.reduce((s, r) => s + r.cost, 0)
  const totalTokens = records.reduce((s, r) => s + r.totalTokens, 0)

  return (
    <>
      <Link to="/models" className="back">← Modelos</Link>
      <PageHeader title={<>{m.displayName} <Badge on={m.isActive} /></>} subtitle={<code>{m.identifier}</code>}
                  actions={<>
                    <button className="btn" onClick={() => setEditing(true)}>Editar</button>
                    <button className="btn btn-danger" onClick={remove}>Borrar</button>
                  </>} />

      <div className="stats-grid">
        <Stat label="Proveedor" value={m.provider} />
        <Stat label="Entrada / salida" value={`${fmtUsd(m.inputPricePerMillion)} / ${fmtUsd(m.outputPricePerMillion)}`} sub="por millón de tokens" />
        <Stat label="Contexto" value={fmtNumber(m.contextWindow)} sub="tokens" />
        <Stat label="Consumo filtrado" value={fmtCost(totalCost)} sub={`${fmtNumber(totalTokens)} tokens · ${records.length} peticiones`} />
      </div>

      <section className="card">
        <h2>Consumos con este modelo</h2>
        <div className="filters">
          <Field label="Desde"><input type="datetime-local" value={from} onChange={e => setFrom(e.target.value)} /></Field>
          <Field label="Hasta"><input type="datetime-local" value={to} onChange={e => setTo(e.target.value)} /></Field>
        </div>
        <ErrorBanner error={usage.error} />
        {usage.data && <UsageTable records={usage.data} sort={sort} onSort={setSort} showModel={false} showUser />}
      </section>

      {editing && <ModelForm model={m} onClose={() => setEditing(false)}
                             onSaved={() => { toast('success', 'Modelo guardado.'); setEditing(false); model.reload() }} />}
    </>
  )
}
