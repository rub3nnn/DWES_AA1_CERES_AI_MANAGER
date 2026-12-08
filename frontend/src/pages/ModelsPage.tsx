import { useState } from 'react'
import { Link } from 'react-router'
import { modelsApi } from '../api/endpoints'
import { fmtNumber, fmtUsd } from '../api/format'
import type { AiModel } from '../api/types'
import { useToast } from '../components/Toast'
import { toApiError, useAsync, useDebounced } from '../components/useAsync'
import { Badge, BoolSelect, Empty, ErrorBanner, Loading, PageHeader, SortTh, type SortState } from '../components/ui'
import { ModelForm } from './ModelForm'

export function ModelsPage() {
  const toast = useToast()
  const [provider, setProvider] = useState('')
  const [isActive, setIsActive] = useState<boolean>()
  const [maxOutputPrice, setMaxOutputPrice] = useState('')
  const [sort, setSort] = useState<SortState>({ sortBy: 'identifier', order: 'asc' })
  const [editing, setEditing] = useState<AiModel | 'new'>()
  const debouncedProvider = useDebounced(provider)

  const { data, error, loading, reload } = useAsync(
    () => modelsApi.list({
      provider: debouncedProvider, isActive,
      maxOutputPrice: maxOutputPrice ? Number(maxOutputPrice) : undefined, ...sort,
    }),
    [debouncedProvider, isActive, maxOutputPrice, sort.sortBy, sort.order],
  )

  const remove = async (m: AiModel) => {
    if (!confirm(`¿Borrar el modelo ${m.identifier}?`)) return
    try {
      await modelsApi.remove(m.id)
      toast('success', `Modelo ${m.identifier} borrado.`)
      reload()
    } catch (err) {
      toast('error', toApiError(err).message)
    }
  }

  return (
    <>
      <PageHeader title="Modelos de IA" subtitle="Modelos que acepta la pasarela y su precio por millón de tokens."
                  actions={<button className="btn btn-primary" onClick={() => setEditing('new')}>+ Nuevo modelo</button>} />

      <div className="filters">
        <input placeholder="Proveedor (exacto)…" value={provider} onChange={e => setProvider(e.target.value)} />
        <BoolSelect value={isActive} onChange={setIsActive} />
        <input type="number" placeholder="Precio salida máx. ($/M)" value={maxOutputPrice} onChange={e => setMaxOutputPrice(e.target.value)} />
      </div>

      <ErrorBanner error={error} />
      {loading && !data ? <Loading /> : data && data.length === 0 ? <Empty>No hay modelos con estos filtros.</Empty> : data && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <SortTh field="identifier" label="Identificador" sort={sort} onSort={setSort} />
                <th>Nombre</th>
                <SortTh field="provider" label="Proveedor" sort={sort} onSort={setSort} />
                <SortTh field="inputPrice" label="Entrada $/M" sort={sort} onSort={setSort} className="num" />
                <SortTh field="outputPrice" label="Salida $/M" sort={sort} onSort={setSort} className="num" />
                <th className="num">Contexto</th>
                <th>Estado</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {data.map(m => (
                <tr key={m.id}>
                  <td><Link to={`/models/${m.id}`}><code>{m.identifier}</code></Link></td>
                  <td>{m.displayName}</td>
                  <td>{m.provider}</td>
                  <td className="num">{fmtUsd(m.inputPricePerMillion)}</td>
                  <td className="num">{fmtUsd(m.outputPricePerMillion)}</td>
                  <td className="num">{fmtNumber(m.contextWindow)}</td>
                  <td><Badge on={m.isActive} /></td>
                  <td className="actions">
                    <button className="btn btn-sm" onClick={() => setEditing(m)}>Editar</button>
                    <button className="btn btn-sm btn-danger" onClick={() => remove(m)}>Borrar</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {editing && (
        <ModelForm model={editing === 'new' ? undefined : editing} onClose={() => setEditing(undefined)}
                   onSaved={() => { toast('success', 'Modelo guardado.'); setEditing(undefined); reload() }} />
      )}
    </>
  )
}
