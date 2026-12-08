import { useState } from 'react'
import { ApiError } from '../api/client'
import { plansApi } from '../api/endpoints'
import type { Plan, PlanRequest } from '../api/types'
import { toApiError } from '../components/useAsync'
import { ErrorBanner, Field, Modal } from '../components/ui'

/** Alta (POST) o edición (PUT) de un plan. */
export function PlanForm({ plan, onClose, onSaved }: { plan?: Plan; onClose: () => void; onSaved: () => void }) {
  const [form, setForm] = useState<PlanRequest>({
    name: plan?.name ?? '',
    dailyTokenLimit: plan?.dailyTokenLimit ?? 50000,
    monthlyPrice: plan?.monthlyPrice ?? 0,
    isActive: plan?.isActive ?? true,
  })
  const [error, setError] = useState<ApiError>()
  const [saving, setSaving] = useState(false)

  const save = async () => {
    setSaving(true)
    try {
      if (plan) await plansApi.update(plan.id, form)
      else await plansApi.create(form)
      onSaved()
    } catch (err) {
      setError(toApiError(err))
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal title={plan ? `Editar plan #${plan.id}` : 'Nuevo plan'} onClose={onClose}
           footer={<>
             <button className="btn" onClick={onClose}>Cancelar</button>
             <button className="btn btn-primary" onClick={save} disabled={saving}>{saving ? 'Guardando…' : 'Guardar'}</button>
           </>}>
      <ErrorBanner error={error} />
      <form className="form" onSubmit={e => { e.preventDefault(); save() }}>
        <Field label="Nombre">
          <input value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} autoFocus />
        </Field>
        <div className="grid-2">
          <Field label="Límite diario (tokens)">
            <input type="number" min={0} value={form.dailyTokenLimit}
                   onChange={e => setForm({ ...form, dailyTokenLimit: Number(e.target.value) })} />
          </Field>
          <Field label="Precio mensual (€)">
            <input type="number" min={0} step="0.01" value={form.monthlyPrice}
                   onChange={e => setForm({ ...form, monthlyPrice: Number(e.target.value) })} />
          </Field>
        </div>
        <label className="check">
          <input type="checkbox" checked={form.isActive} onChange={e => setForm({ ...form, isActive: e.target.checked })} />
          Activo (admite usuarios nuevos)
        </label>
        <button type="submit" hidden />
      </form>
    </Modal>
  )
}
