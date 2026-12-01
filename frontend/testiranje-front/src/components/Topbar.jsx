import { resources } from '../config/resources'

export default function Topbar({ page }) {
  return <header className="topbar"><div><span>EPS /</span> {resources[page].title}</div><div className="topbar-note">Frontend za rad i proveru API-ja</div></header>
}
