import { useState } from 'react'
import { Link } from 'react-router'
import { statsApi } from '../api/endpoints'
import { fmtCost, fmtDay, fmtNumber, localInputToIso } from '../api/format'
import { useAsync } from '../components/useAsync'
import { Empty, ErrorBanner, Field, Loading, PageHeader, Stat } from '../components/ui'

export function DashboardPage() {
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [limit, setLimit] = useState(5)
  const [days, setDays] = useState(7)
  const range = { from: localInputToIso(from), to: localInputToIso(to) }

  const byModel = useAsync(() => statsApi.usageByModel(range), [from, to])
  const topUsers = useAsync(() => statsApi.topUsers(limit, range), [limit, from, to])
  const daily = useAsync(() => statsApi.dailyUsage(days), [days])

  const totals = (byModel.data ?? []).reduce(
    (acc, m) => ({ requests: acc.requests + m.requests, tokens: acc.tokens + m.inputTokens + m.outputTokens, cost: acc.cost + m.totalCost }),
    { requests: 0, tokens: 0, cost: 0 },
  )
  const maxDailyTokens = Math.max(1, ...(daily.data ?? []).map(d => d.totalTokens))

  return (
    <>
      <PageHeader title="Panel" subtitle="Estadísticas de uso de la pasarela." />

      <div className="filters">
        <Field label="Desde"><input type="datetime-local" value={from} onChange={e => setFrom(e.target.value)} /></Field>
        <Field label="Hasta"><input type="datetime-local" value={to} onChange={e => setTo(e.target.value)} /></Field>
        {(from || to) && <button className="btn btn-sm align-end" onClick={() => { setFrom(''); setTo('') }}>Quitar rango</button>}
      </div>

      <div className="stats-grid">
        <Stat label="Peticiones" value={fmtNumber(totals.requests)} />
        <Stat label="Tokens" value={fmtNumber(totals.tokens)} />
        <Stat label="Coste total" value={fmtCost(totals.cost)} />
        <Stat label="Modelos usados" value={byModel.data?.length ?? '…'} />
      </div>

      <section className="card">
        <div className="row space-between">
          <h2>Uso por día</h2>
          <select value={days} onChange={e => setDays(Number(e.target.value))}>
            {[7, 14, 30, 90].map(d => <option key={d} value={d}>Últimos {d} días</option>)}
          </select>
        </div>
        <ErrorBanner error={daily.error} />
        {daily.loading && !daily.data ? <Loading /> : daily.data && daily.data.length === 0 ? <Empty>Sin consumos en este periodo.</Empty> : daily.data && (
          <div className="bars" role="img" aria-label="Tokens por día">
            {daily.data.map(d => (
              <div key={d.day} className="bar-col" title={`${fmtNumber(d.totalTokens)} tokens · ${d.requests} peticiones · ${fmtCost(d.totalCost)}`}>
                <div className="bar-value">{fmtNumber(d.totalTokens)}</div>
                <div className="bar" style={{ height: `${(d.totalTokens / maxDailyTokens) * 100}%` }} />
                <div className="bar-label">{fmtDay(d.day)}</div>
              </div>
            ))}
          </div>
        )}
      </section>

      <div className="grid-2">
        <section className="card">
          <h2>Consumo por modelo</h2>
          <ErrorBanner error={byModel.error} />
          {byModel.data && byModel.data.length === 0 ? <Empty>Sin datos.</Empty> : byModel.data && (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr><th>Modelo</th><th className="num">Peticiones</th><th className="num">Tokens</th><th className="num">Coste</th><th className="num">Coste medio</th><th className="num">Duración media</th></tr>
                </thead>
                <tbody>
                  {byModel.data.map(m => (
                    <tr key={m.model}>
                      <td><code>{m.model}</code></td>
                      <td className="num">{fmtNumber(m.requests)}</td>
                      <td className="num">{fmtNumber(m.inputTokens + m.outputTokens)}</td>
                      <td className="num">{fmtCost(m.totalCost)}</td>
                      <td className="num">{fmtCost(m.averageCost)}</td>
                      <td className="num">{fmtNumber(m.averageDurationMs)} ms</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>

        <section className="card">
          <div className="row space-between">
            <h2>Usuarios que más consumen</h2>
            <select value={limit} onChange={e => setLimit(Number(e.target.value))}>
              {[3, 5, 10, 20].map(n => <option key={n} value={n}>Top {n}</option>)}
            </select>
          </div>
          <ErrorBanner error={topUsers.error} />
          {topUsers.data && topUsers.data.length === 0 ? <Empty>Sin datos.</Empty> : topUsers.data && (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr><th>#</th><th>Usuario</th><th>Plan</th><th className="num">Peticiones</th><th className="num">Tokens</th><th className="num">Coste</th></tr>
                </thead>
                <tbody>
                  {topUsers.data.map((u, i) => (
                    <tr key={u.userId}>
                      <td>{i + 1}</td>
                      <td><Link to={`/users/${u.userId}`}>{u.name}</Link></td>
                      <td>{u.plan}</td>
                      <td className="num">{fmtNumber(u.requests)}</td>
                      <td className="num">{fmtNumber(u.totalTokens)}</td>
                      <td className="num">{fmtCost(u.totalCost)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      </div>
    </>
  )
}
