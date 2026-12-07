import { NavLink, Outlet } from 'react-router'

const links = [
  { to: '/', label: 'Panel', icon: '◧', end: true },
  { to: '/playground', label: 'Playground', icon: '✦' },
  { to: '/users', label: 'Usuarios', icon: '◉' },
  { to: '/plans', label: 'Planes', icon: '▤' },
  { to: '/models', label: 'Modelos', icon: '◈' },
]

export function Layout() {
  return (
    <div className="shell">
      <aside className="sidebar">
        <div className="brand">
          <span className="brand-mark">C</span>
          <div>
            <div className="brand-name">Ceres</div>
            <div className="brand-sub">AI Manager</div>
          </div>
        </div>
        <nav>
          {links.map(l => (
            <NavLink key={l.to} to={l.to} end={l.end} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
              <span className="nav-icon">{l.icon}</span>{l.label}
            </NavLink>
          ))}
        </nav>
        <div className="sidebar-footer">
          <a href="/scalar" target="_blank" rel="noreferrer">Documentación API ↗</a>
        </div>
      </aside>
      <main className="content">
        <Outlet />
      </main>
    </div>
  )
}
