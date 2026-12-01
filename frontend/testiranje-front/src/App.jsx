import { useCallback, useEffect, useState } from 'react'
import './App.css'
import ResourcePage from './components/ResourcePage'
import Sidebar from './components/Sidebar'
import Topbar from './components/Topbar'
import { getCurrentRoute } from './config/resources'

export default function App() {
  const [page, setPage] = useState(getCurrentRoute)
  const [apiOnline, setApiOnline] = useState(false)
  const onConnection = useCallback((value) => setApiOnline(value), [])

  useEffect(() => {
    const handleHashChange = () => setPage(getCurrentRoute())
    window.addEventListener('hashchange', handleHashChange)
    if (!window.location.hash) window.location.hash = '#/potrosaci'
    return () => window.removeEventListener('hashchange', handleHashChange)
  }, [])

  return <div className="app-shell">
    <Sidebar page={page} apiOnline={apiOnline} />
    <main className="main-area">
      <Topbar page={page} />
      <ResourcePage key={page} resourceKey={page} onConnection={onConnection} />
    </main>
  </div>
}
