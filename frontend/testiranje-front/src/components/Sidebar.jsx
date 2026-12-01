import { navigationItems } from '../config/resources'

const icons = ['◉', '▤', '⌁', '▧', '⚡', '◷']

export default function Sidebar({ page, apiOnline }) {
  return <aside className="sidebar">
    <a className="brand" href="#/potrosaci"><span className="brand-mark">E</span><span><strong>EPS Tracker</strong><small>Administracija podataka</small></span></a>
    <div className="nav-label">RADNI PROSTOR</div>
    <nav>{navigationItems.map(([key, resource], index) => <a key={key} href={`#/${key}`} className={page === key ? 'active' : ''}><span className="nav-icon">{icons[index]}</span>{resource.title}</a>)}</nav>
    <div className="sidebar-footer"><span className={`status-dot ${apiOnline ? 'online' : ''}`} />{apiOnline ? 'API povezan' : 'API nije dostupan'}</div>
  </aside>
}
