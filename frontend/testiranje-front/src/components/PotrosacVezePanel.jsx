import { useCallback, useEffect, useState } from 'react'
import { api } from '../lib/api'

export default function PotrosacVezePanel({ potrosaci, onChanged }) {
  const [brojila, setBrojila] = useState([])
  const [potrosacId, setPotrosacId] = useState('')
  const [serijskiBroj, setSerijskiBroj] = useState('')
  const [povezanaBrojila, setPovezanaBrojila] = useState([])
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const selectedPotrosacId = potrosacId || String(potrosaci[0]?.id ?? '')

  useEffect(() => {
    api('/api/brojila').then((result) => setBrojila(result ?? [])).catch((exception) => setError(exception.message))
  }, [])

  const loadVeze = useCallback(async () => {
    if (!selectedPotrosacId) return
    try { setPovezanaBrojila(await api(`/api/potrosaci/${encodeURIComponent(selectedPotrosacId)}/brojila`) ?? []) }
    catch (exception) { setError(exception.message) }
  }, [selectedPotrosacId])
  useEffect(() => {
    if (!selectedPotrosacId) return
    let cancelled = false
    api(`/api/potrosaci/${encodeURIComponent(selectedPotrosacId)}/brojila`)
      .then((result) => { if (!cancelled) setPovezanaBrojila(result ?? []) })
      .catch((exception) => { if (!cancelled) setError(exception.message) })
    return () => { cancelled = true }
  }, [selectedPotrosacId])

  const povezi = async (event) => {
    event.preventDefault()
    if (!selectedPotrosacId || !serijskiBroj) return
    setBusy(true); setError(''); setMessage('')
    try {
      await api(`/api/potrosaci/${encodeURIComponent(selectedPotrosacId)}/brojila`, { method: 'POST', body: JSON.stringify({ serijskiBroj }) })
      setMessage('Brojilo je povezano sa izabranim potrošačem od današnjeg dana.')
      setSerijskiBroj('')
      await loadVeze()
      await onChanged()
    } catch (exception) { setError(exception.message) }
    finally { setBusy(false) }
  }

  const raskini = async (brojilo) => {
    const serial = brojilo.serijskiBroj
    if (!window.confirm(`Raskinuti aktivnu vezu sa brojilom serijskog broja ${serial}? Veza će biti završena današnjim datumom.`)) return
    setBusy(true); setError(''); setMessage('')
    try {
      await api(`/api/potrosaci/${encodeURIComponent(selectedPotrosacId)}/brojila/${encodeURIComponent(serial)}`, { method: 'DELETE' })
      setMessage(`Veza sa brojilom ${serial} je raskinuta.`)
      await loadVeze()
      await onChanged()
    } catch (exception) { setError(exception.message) }
    finally { setBusy(false) }
  }

  const potrosac = potrosaci.find((row) => String(row.id) === selectedPotrosacId)
  const povezaniSerijskiBrojevi = new Set(povezanaBrojila.map((row) => row.serijskiBroj))
  const dostupnaBrojila = brojila.filter((row) => !povezaniSerijskiBrojevi.has(row.serijskiBroj))

  return <section className="panel related-panel connection-panel">
    <div className="panel-heading"><div><span className="panel-kicker">UPRAVLJANJE VEZAMA</span><h2>Poveži ili odveži brojilo</h2></div></div>
    <p className="connection-explainer"><strong>ID potrošača</strong> je numerički ID zapisa potrošača i bira se ovde. <strong>Serijski broj brojila</strong> je oznaka konkretnog brojila i bira se zasebno. ID zapisa veze između njih generiše baza i ne unosi se u ovaj interfejs.</p>
    {error && <div className="notice error" role="alert">{error}</div>}
    {message && <div className="notice success" role="status">{message}</div>}
    <div className="connection-grid">
      <form className="related-card" onSubmit={povezi}>
        <h3>Poveži postojeće brojilo</h3>
        <label className="field"><span>Potrošač — ID zapisa</span><select required value={selectedPotrosacId} onChange={(event) => setPotrosacId(event.target.value)} disabled={busy || !potrosaci.length}><option value="">Izaberi potrošača…</option>{potrosaci.map((row) => <option key={row.id} value={row.id}>ID {row.id} — {row.imeIliNaziv} ({row.tip}, {row.grad})</option>)}</select><small>Ovaj ID se prosleđuje u ruti /api/potrosaci/{'{ID potrošača}'}/brojila.</small></label>
        <label className="field"><span>Brojilo — serijski broj</span><select required value={serijskiBroj} onChange={(event) => setSerijskiBroj(event.target.value)} disabled={busy || !dostupnaBrojila.length}><option value="">Izaberi brojilo…</option>{dostupnaBrojila.map((row) => <option key={row.serijskiBroj} value={row.serijskiBroj}>Serijski broj {row.serijskiBroj} — {row.lokacija || row.status}</option>)}</select><small>To je poslovna oznaka brojila, nije ID zapisa veze.</small></label>
        <button className="button primary" disabled={busy || !potrosaci.length || !dostupnaBrojila.length}>{busy ? 'Radim…' : 'Poveži od danas'}</button>
      </form>
      <div className="related-card">
        <h3>Aktivna brojila izabranog potrošača</h3>
        <p className="connection-current">{potrosac ? `ID potrošača ${potrosac.id}: ${potrosac.imeIliNaziv}` : 'Izaberi potrošača da vidiš njegove aktivne veze.'}</p>
        {!selectedPotrosacId ? <div className="empty-state">Nema izabranog potrošača.</div> : povezanaBrojila.length === 0 ? <div className="empty-state">Ovaj potrošač nema aktivnih brojila.</div> : <ul className="connection-list">{povezanaBrojila.map((row) => <li key={row.serijskiBroj}><div><strong>Serijski broj {row.serijskiBroj}</strong><small>{row.lokacija || row.status || 'Brojilo'}</small></div><button className="button danger-button" onClick={() => raskini(row)} disabled={busy}>Odveži</button></li>)}</ul>}
        <small>Odvezivanje postavlja datum završetka na današnji dan. Zapis veze ostaje u bazi kao istorija.</small>
      </div>
    </div>
  </section>
}
