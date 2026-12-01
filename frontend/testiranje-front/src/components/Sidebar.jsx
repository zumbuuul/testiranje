import { navigationItems } from '../config/resources'
import { NavLink } from 'react-router-dom'

const icons = ['◉', '▤', '⌁', '▧', '⚡', '◷']

export default function Sidebar({ apiOnline }) {
  return <aside className="sidebar">
    <NavLink className="brand" to="/potrosaci"><span className="brand-mark">E</span><span><strong>EPS Tracker</strong><small>Administracija podataka</small></span></NavLink>
    <div className="nav-label">RADNI PROSTOR</div>
    <nav>{navigationItems.map(([key, resource], index) => <NavLink key={key} to={`/${key}`} className={({ isActive }) => isActive ? 'active' : ''}><span className="nav-icon">{icons[index]}</span>{resource.title}</NavLink>)}</nav>
    <div className="sidebar-footer"><span className={`status-dot ${apiOnline ? 'online' : ''}`} />{apiOnline ? 'API povezan' : 'API nije dostupan'}</div>
  </aside>
}
