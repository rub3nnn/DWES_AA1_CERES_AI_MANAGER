import { useState } from 'react'
import { ApiError } from '../api/client'
import { plansApi, usersApi } from '../api/endpoints'
import type { User, UserRequest } from '../api/types'
import { toApiError, useAsync } from '../components/useAsync'
import { ErrorBanner, Field, Modal } from '../components/ui'

export function UserForm({ user, onClose, onSaved }: { user?: User; onClose: () => void; onSaved: () => void }) {
  const plans = useAsync(() => plansApi.list({ sortBy: 'dailyLimit' }), [])
  const [form, setForm] = useState<UserRequest>({
    name: user?.name ?? '',
    email: user?.email ?? '',
    isActive: user?.isActive ?? true,
    planId: user?.planId ?? 0,
  })
  const [error, setError] = useState<ApiError>()
  const [saving, setSaving] = useState(false)

  const save = async () => {
    setSaving(true)
    try {
      if (user) await usersApi.update(user.id, form)
      else await usersApi.create(form)
      onSaved()
    } catch (err) {
      setError(toApiError(err))
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal title={user ? `Editar usuario #${user.id}` : 'Nuevo usuario'} onClose={onClose}
           footer={<>
             <button className="btn" onClick={onClose}>Cancelar</button>
             <button className="btn btn-primary" onClick={save} disabled={saving}>{saving ? 'Guardando…' : 'Guardar'}</button>
           </>}>
      <ErrorBanner error={error} />
      <form className="form" onSubmit={e => { e.preventDefault(); save() }}>
        <Field label="Nombre">
          <input value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} autoFocus />
        </Field>
        <Field label="Email">
          <input type="email" value={form.email} onChange={e => setForm({ ...form, email: e.target.value })} />
        </Field>
        <Field label="Plan" hint="Solo se pueden asignar planes activos.">
          <select value={form.planId} onChange={e => setForm({ ...form, planId: Number(e.target.value) })}>
            <option value={0} disabled>Elige un plan…</option>
            {plans.data?.map(p => (
              <option key={p.id} value={p.id}>
                {p.name} — {p.dailyTokenLimit.toLocaleString('es-ES')} tokens/día{p.isActive ? '' : ' (inactivo)'}
              </option>
            ))}
          </select>
        </Field>
        <label className="check">
          <input type="checkbox" checked={form.isActive} onChange={e => setForm({ ...form, isActive: e.target.checked })} />
          Activo (sus claves pueden usar la pasarela)
        </label>
        <button type="submit" hidden />
      </form>
    </Modal>
  )
}
