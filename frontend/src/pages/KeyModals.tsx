import { useState } from 'react'
import { ApiError } from '../api/client'
import { keysApi, usersApi } from '../api/endpoints'
import { isoToLocalInput, localInputToIso } from '../api/format'
import type { CreatedApiKey } from '../api/types'
import { toApiError, useAsync } from '../components/useAsync'
import { ErrorBanner, Field, Loading, Modal } from '../components/ui'

/** POST /api/users/{id}/keys. Tras crearla muestra la clave en claro una sola vez. */
export function CreateKeyModal({ userId, onClose, onCreated }: {
  userId: number; onClose: () => void; onCreated: () => void
}) {
  const [name, setName] = useState('')
  const [expiresAt, setExpiresAt] = useState('')
  const [error, setError] = useState<ApiError>()
  const [created, setCreated] = useState<CreatedApiKey>()
  const [copied, setCopied] = useState(false)

  const save = async () => {
    try {
      const key = await usersApi.createKey(userId, { name, expiresAt: localInputToIso(expiresAt) ?? null })
      setCreated(key)
      onCreated()
    } catch (err) {
      setError(toApiError(err))
    }
  }

  const copy = async () => {
    if (!created) return
    await navigator.clipboard.writeText(created.key)
    setCopied(true)
  }

  if (created) {
    return (
      <Modal title="Clave creada" onClose={onClose}
             footer={<button className="btn btn-primary" onClick={onClose}>Hecho</button>}>
        <div className="alert alert-warn">{created.warning}</div>
        <div className="secret">
          <code>{created.key}</code>
          <button className="btn btn-sm" onClick={copy}>{copied ? 'Copiada ✓' : 'Copiar'}</button>
        </div>
        <p className="muted">Úsala en la cabecera <code>x-api-key</code> o <code>Authorization: Bearer</code> contra <code>/v1/messages</code>, o pruébala en el Playground.</p>
      </Modal>
    )
  }

  return (
    <Modal title="Nueva clave de API" onClose={onClose}
           footer={<>
             <button className="btn" onClick={onClose}>Cancelar</button>
             <button className="btn btn-primary" onClick={save}>Generar clave</button>
           </>}>
      <ErrorBanner error={error} />
      <form className="form" onSubmit={e => { e.preventDefault(); save() }}>
        <Field label="Nombre" hint="Para reconocerla, p. ej. «Portátil» o «Bot de Discord».">
          <input value={name} onChange={e => setName(e.target.value)} autoFocus />
        </Field>
        <Field label="Expira (opcional)">
          <input type="datetime-local" value={expiresAt} onChange={e => setExpiresAt(e.target.value)} />
        </Field>
        <button type="submit" hidden />
      </form>
    </Modal>
  )
}

/** GET + PUT /api/keys/{id}: renombrar, cambiar la expiración o revocar. */
export function EditKeyModal({ keyId, onClose, onSaved }: { keyId: number; onClose: () => void; onSaved: () => void }) {
  const key = useAsync(() => keysApi.get(keyId), [keyId])
  const [form, setForm] = useState<{ name: string; expiresAt: string; isActive: boolean }>()
  const [error, setError] = useState<ApiError>()

  if (key.data && !form) {
    setForm({ name: key.data.name, expiresAt: isoToLocalInput(key.data.expiresAt), isActive: key.data.isActive })
  }

  const save = async () => {
    if (!form || !key.data) return
    try {
      // Si no se toca la fecha se reenvía la original, para no fallar la validación de "fecha futura".
      const original = isoToLocalInput(key.data.expiresAt)
      const expiresAt = form.expiresAt === original ? key.data.expiresAt : (localInputToIso(form.expiresAt) ?? null)
      await keysApi.update(keyId, { name: form.name, isActive: form.isActive, expiresAt })
      onSaved()
    } catch (err) {
      setError(toApiError(err))
    }
  }

  return (
    <Modal title={`Editar clave #${keyId}`} onClose={onClose}
           footer={<>
             <button className="btn" onClick={onClose}>Cancelar</button>
             <button className="btn btn-primary" onClick={save} disabled={!form}>Guardar</button>
           </>}>
      <ErrorBanner error={key.error ?? error} />
      {!form ? <Loading /> : (
        <form className="form" onSubmit={e => { e.preventDefault(); save() }}>
          <Field label="Clave"><input value={key.data?.hint ?? ''} disabled /></Field>
          <Field label="Nombre">
            <input value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} autoFocus />
          </Field>
          <Field label="Expira (vacío = nunca)">
            <input type="datetime-local" value={form.expiresAt} onChange={e => setForm({ ...form, expiresAt: e.target.value })} />
          </Field>
          <label className="check">
            <input type="checkbox" checked={form.isActive} onChange={e => setForm({ ...form, isActive: e.target.checked })} />
            Activa (desmárcala para revocarla)
          </label>
          <button type="submit" hidden />
        </form>
      )}
    </Modal>
  )
}
