import { useRef, useState, useEffect } from 'react'
import { ApiError } from '../api/client'
import { gatewayApi, modelsApi } from '../api/endpoints'
import { fmtCost, fmtNumber } from '../api/format'
import type { ChatMessage, MessagesResponse } from '../api/types'
import { toApiError, useAsync } from '../components/useAsync'
import { ErrorBanner, Field, PageHeader } from '../components/ui'

// Claves sembradas en backend/db/init.sql (solo datos de prueba).
const DEMO_KEYS = [
  { label: 'Ana · Pro', key: 'sk-ceres-demo-ana-0000000000000001' },
  { label: 'Luis · Básico', key: 'sk-ceres-demo-luis-000000000000002' },
  { label: 'Marta · usuario inactivo (403)', key: 'sk-ceres-demo-marta-00000000000003' },
  { label: 'Pablo · límite agotado (429)', key: 'sk-ceres-demo-pablo-00000000000004' },
  { label: 'Ana · clave revocada (403)', key: 'sk-ceres-demo-ana-revocada-0000005' },
]

interface Turn extends ChatMessage { meta?: MessagesResponse; remainingHeader?: string | null }

/** Cliente de POST /v1/messages: hace lo mismo que haría un SDK de Anthropic. */
export function PlaygroundPage() {
  const models = useAsync(() => modelsApi.list({ isActive: true }), [])
  const [apiKey, setApiKey] = useState(() => sessionStorage.getItem('playground-key') ?? '')
  const [model, setModel] = useState('')
  const [maxTokens, setMaxTokens] = useState(1024)
  const [system, setSystem] = useState('')
  const [turns, setTurns] = useState<Turn[]>([])
  const [input, setInput] = useState('')
  const [sending, setSending] = useState(false)
  const [error, setError] = useState<ApiError>()
  const endRef = useRef<HTMLDivElement>(null)

  useEffect(() => { sessionStorage.setItem('playground-key', apiKey) }, [apiKey])
  useEffect(() => { if (!model && models.data?.length) setModel(models.data[0].identifier) }, [models.data, model])
  useEffect(() => { endRef.current?.scrollIntoView({ behavior: 'smooth' }) }, [turns, sending])

  const send = async () => {
    const text = input.trim()
    if (!text || sending) return
    const history: ChatMessage[] = [...turns.map(({ role, content }) => ({ role, content })), { role: 'user', content: text }]
    setTurns(t => [...t, { role: 'user', content: text }])
    setInput('')
    setError(undefined)
    setSending(true)
    try {
      const { data, remainingHeader } = await gatewayApi.send(apiKey.trim(), {
        model, max_tokens: maxTokens, system: system.trim() || undefined, messages: history,
      })
      const reply = data.content.map(b => b.text).join('')
      setTurns(t => [...t, { role: 'assistant', content: reply, meta: data, remainingHeader }])
    } catch (err) {
      setError(toApiError(err))
      // Se quita el mensaje que no obtuvo respuesta para que el historial siga alternando roles.
      setTurns(t => t.slice(0, -1))
      setInput(text)
    } finally {
      setSending(false)
    }
  }

  return (
    <>
      <PageHeader title="Playground" subtitle={<>Prueba <code>POST /v1/messages</code> con la clave de un usuario. Los tokens se descuentan de su límite diario.</>}
                  actions={turns.length > 0 && <button className="btn" onClick={() => { setTurns([]); setError(undefined) }}>Nueva conversación</button>} />

      <div className="playground">
        <aside className="card playground-settings">
          <ErrorBanner error={models.error} />
          <Field label="Clave de API (x-api-key)">
            <input type="password" value={apiKey} onChange={e => setApiKey(e.target.value)} placeholder="sk-ceres-…" autoComplete="off" />
          </Field>
          <Field label="Claves de prueba">
            <select value="" onChange={e => e.target.value && setApiKey(e.target.value)}>
              <option value="">Usar una clave de init.sql…</option>
              {DEMO_KEYS.map(k => <option key={k.key} value={k.key}>{k.label}</option>)}
            </select>
          </Field>
          <Field label="Modelo">
            <select value={model} onChange={e => setModel(e.target.value)}>
              {models.data?.map(m => <option key={m.id} value={m.identifier}>{m.displayName}</option>)}
              <option value="claude-fable-5-2">claude-fable-5-2 (inactivo → 400)</option>
            </select>
          </Field>
          <Field label="max_tokens" hint="Se recorta si al usuario le quedan menos tokens hoy.">
            <input type="number" min={1} max={64000} value={maxTokens} onChange={e => setMaxTokens(Number(e.target.value))} />
          </Field>
          <Field label="System prompt (opcional)">
            <textarea rows={4} value={system} onChange={e => setSystem(e.target.value)} placeholder="Eres un asistente conciso…" />
          </Field>
        </aside>

        <section className="card chat">
          <div className="chat-log">
            {turns.length === 0 && !sending && (
              <div className="empty">Escribe un mensaje para empezar. Elige una clave de prueba para ver los errores 401, 403 y 429.</div>
            )}
            {turns.map((t, i) => (
              <div key={i} className={`bubble bubble-${t.role}`}>
                <div className="bubble-text">{t.content}</div>
                {t.meta && (
                  <div className="bubble-meta">
                    <span>{t.meta.model}</span>
                    <span>{fmtNumber(t.meta.usage.input_tokens)} entrada · {fmtNumber(t.meta.usage.output_tokens)} salida</span>
                    <span>{fmtCost(t.meta.gateway.cost)}</span>
                    <span>quedan {fmtNumber(t.meta.gateway.remaining_tokens_today)} hoy</span>
                    {t.meta.gateway.applied_max_tokens !== maxTokens && <span>max_tokens recortado a {t.meta.gateway.applied_max_tokens}</span>}
                    <span>stop: {t.meta.stop_reason}</span>
                  </div>
                )}
              </div>
            ))}
            {sending && <div className="bubble bubble-assistant"><div className="typing"><span /><span /><span /></div></div>}
            <div ref={endRef} />
          </div>
          <ErrorBanner error={error} onClose={() => setError(undefined)} />
          <form className="chat-input" onSubmit={e => { e.preventDefault(); send() }}>
            <textarea rows={2} value={input} onChange={e => setInput(e.target.value)} placeholder="Escribe un mensaje… (Enter envía, Shift+Enter salto de línea)"
                      onKeyDown={e => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); send() } }} />
            <button className="btn btn-primary" disabled={sending || !input.trim() || !apiKey.trim()}>Enviar</button>
          </form>
        </section>
      </div>
    </>
  )
}
