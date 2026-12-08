import { useState } from 'react'
import { ApiError } from '../api/client'
import { modelsApi } from '../api/endpoints'
import type { AiModel, AiModelRequest } from '../api/types'
import { toApiError } from '../components/useAsync'
import { ErrorBanner, Field, Modal } from '../components/ui'

export function ModelForm({ model, onClose, onSaved }: { model?: AiModel; onClose: () => void; onSaved: () => void }) {
  const [form, setForm] = useState<AiModelRequest>({
    identifier: model?.identifier ?? '',
    displayName: model?.displayName ?? '',
    provider: model?.provider ?? 'Anthropic',
    inputPricePerMillion: model?.inputPricePerMillion ?? 1,
    outputPricePerMillion: model?.outputPricePerMillion ?? 5,
    contextWindow: model?.contextWindow ?? 200000,
    isActive: model?.isActive ?? true,
  })
  const [error, setError] = useState<ApiError>()
  const [saving, setSaving] = useState(false)

  const save = async () => {
    setSaving(true)
    try {
      if (model) await modelsApi.update(model.id, form)
      else await modelsApi.create(form)
      onSaved()
    } catch (err) {
      setError(toApiError(err))
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal title={model ? `Editar modelo #${model.id}` : 'Nuevo modelo'} onClose={onClose}
           footer={<>
             <button className="btn" onClick={onClose}>Cancelar</button>
             <button className="btn btn-primary" onClick={save} disabled={saving}>{saving ? 'Guardando…' : 'Guardar'}</button>
           </>}>
      <ErrorBanner error={error} />
      <form className="form" onSubmit={e => { e.preventDefault(); save() }}>
        <Field label="Identificador" hint="El que envían los clientes en 'model', p. ej. claude-sonnet-5-5">
          <input value={form.identifier} onChange={e => setForm({ ...form, identifier: e.target.value })} autoFocus />
        </Field>
        <div className="grid-2">
          <Field label="Nombre visible">
            <input value={form.displayName} onChange={e => setForm({ ...form, displayName: e.target.value })} />
          </Field>
          <Field label="Proveedor">
            <input value={form.provider} onChange={e => setForm({ ...form, provider: e.target.value })} />
          </Field>
        </div>
        <div className="grid-3">
          <Field label="Entrada ($/M tokens)">
            <input type="number" min={0} step="0.01" value={form.inputPricePerMillion}
                   onChange={e => setForm({ ...form, inputPricePerMillion: Number(e.target.value) })} />
          </Field>
          <Field label="Salida ($/M tokens)">
            <input type="number" min={0} step="0.01" value={form.outputPricePerMillion}
                   onChange={e => setForm({ ...form, outputPricePerMillion: Number(e.target.value) })} />
          </Field>
          <Field label="Contexto (tokens)">
            <input type="number" min={0} value={form.contextWindow}
                   onChange={e => setForm({ ...form, contextWindow: Number(e.target.value) })} />
          </Field>
        </div>
        <label className="check">
          <input type="checkbox" checked={form.isActive} onChange={e => setForm({ ...form, isActive: e.target.checked })} />
          Activo (disponible en la pasarela)
        </label>
        <button type="submit" hidden />
      </form>
    </Modal>
  )
}
