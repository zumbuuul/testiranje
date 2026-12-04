import { useCallback, useState } from 'react'
import { HashRouter, Navigate, Route, Routes, useLocation } from 'react-router-dom'
import './App.css'
import ResourcePage from './components/ResourcePage'
import Sidebar from './components/Sidebar'
import Topbar from './components/Topbar'
import { navigationItems, resources } from './config/resources'

export default function App() {
  return <HashRouter><AppLayout /></HashRouter>
}

function AppLayout() {
  const location = useLocation()
  const route = location.pathname.replace(/^\//, '')
  const page = resources[route] ? route : 'potrosaci'
  const [apiOnline, setApiOnline] = useState(false)
  const onConnection = useCallback((value) => setApiOnline(value), [])

  return <div className="app-shell">
    <Sidebar apiOnline={apiOnline} />
    <main className="main-area">
      <Topbar page={page} />
      <Routes>
        {navigationItems.map(([resourceKey]) => <Route key={resourceKey} path={`/${resourceKey}`} element={<ResourcePage key={resourceKey} resourceKey={resourceKey} onConnection={onConnection} />} />)}
        <Route path="*" element={<Navigate to="/potrosaci" replace />} />
      </Routes>
    </main>
  </div>
}
