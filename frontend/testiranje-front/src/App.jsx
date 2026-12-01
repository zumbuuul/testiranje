import { useCallback, useEffect, useState } from 'react'
import './App.css'

const enumValues = {
  potrosacTip: ['DOMACINSTVO', 'FIRMA', 'INSTITUCIJA', 'JAVNA_RASVETA'],
  tipBrojila: ['JEDNOFAZNO', 'TROFAZNO', 'PAMETNO', 'MEHANICKO', 'RASVETNO'],
  daNe: ['D', 'N'],
  kvarStatus: ['PRIJAVLJEN', 'U_OBRADI', 'OTKLONJEN', 'ZATVOREN'],
  prioritet: ['NIZAK', 'SREDNJI', 'VISOK', 'KRITICAN'],
  tipIzvora: ['RUCNO_OCITAVANJE', 'PAMETNO_BROJILO'],
  protokol: ['GSM', 'GPRS'],
}

const resources = {
  potrosaci: {
    title: 'Potrošači', singular: 'potrošač', api: '/api/potrosaci', id: 'id',
    description: 'Domaćinstva, firme i njihovi podaci o potrošnji.',
    columns: [['id', 'ID'], ['tip', 'Tip'], ['imeIliNaziv', 'Ime ili naziv'], ['grad', 'Grad'], ['status', 'Status'], ['brojBrojila', 'Broj brojila']],
    fields: [
      ['tip', 'Tip potrošača', 'select', enumValues.potrosacTip, true], ['email', 'E-pošta', 'email'], ['telefon', 'Telefon', 'text'],
      ['adresa', 'Adresa', 'text', null, true], ['grad', 'Grad', 'text', null, true], ['status', 'Status', 'text', null, true],
      ['kategorijaTarife', 'Kategorija tarife', 'text', null, true], ['komentar', 'Komentar', 'textarea'],
      ['domacinstvo.ime', 'Ime', 'text', null, false, 'DOMACINSTVO'], ['domacinstvo.prezime', 'Prezime', 'text', null, false, 'DOMACINSTVO'],
      ['domacinstvo.jmbg', 'JMBG', 'text', null, false, 'DOMACINSTVO'], ['firma.naziv', 'Naziv firme', 'text', null, false, 'FIRMA'], ['firma.pib', 'PIB', 'text', null, false, 'FIRMA'],
    ],
    related: [
      { title: 'Poveži brojilo', method: 'POST', path: (id) => `${id}/brojila`, fields: [['serijskiBroj', 'Serijski broj', 'text', null, true], ['datumOd', 'Datum od', 'date'], ['datumDo', 'Datum do', 'date']] },
      { title: 'Raskini vezu sa brojilom', method: 'DELETE', path: (id, values) => `${id}/brojila/${encodeURIComponent(values.serijskiBroj)}`, fields: [['serijskiBroj', 'Serijski broj', 'text', null, true]] },
    ],
  },
  brojila: {
    title: 'Brojila', singular: 'brojilo', api: '/api/brojila', id: 'serijskiBroj', description: 'Instalacija, tipovi i specifična svojstva brojila.',
    columns: [['serijskiBroj', 'Serijski broj'], ['tipoviBrojila', 'Tipovi'], ['datumInstalacije', 'Instalirano'], ['status', 'Status'], ['lokacija', 'Lokacija'], ['brojPotrosaca', 'Potrošači']],
    fields: [
      ['serijskiBroj', 'Serijski broj', 'text', null, true], ['datumInstalacije', 'Datum instalacije', 'datetime-local', null, true], ['status', 'Status', 'text', null, true],
      ['lokacija', 'Lokacija', 'text'], ['koeficijentMnozenja', 'Koeficijent množenja', 'number'], ['komentar', 'Komentar', 'textarea'],
      ['tipoviBrojila', 'Tipovi brojila', 'multi', enumValues.tipBrojila, true], ['datumiZameneText', 'Datumi zamene (razdvojeni zarezom)', 'text'],
      ['mehanicko.poslednjaKalibracija', 'Poslednja kalibracija', 'datetime-local', null, false, 'MEHANICKO'], ['mehanicko.maxGreska', 'Maksimalna greška', 'number', null, false, 'MEHANICKO'], ['mehanicko.preciznost', 'Preciznost', 'text', null, false, 'MEHANICKO'],
      ['pametno.protokol', 'Protokol', 'select', enumValues.protokol, false, 'PAMETNO'], ['pametno.frekvencija', 'Frekvencija', 'number', null, false, 'PAMETNO'], ['pametno.isDaljinskoIskljucenje', 'Daljinsko isključenje', 'select', enumValues.daNe, false, 'PAMETNO'], ['pametno.nivoBaterije', 'Nivo baterije', 'number', null, false, 'PAMETNO'],
      ['trofazno.maxSnaga', 'Maksimalna snaga', 'number', null, false, 'TROFAZNO'], ['trofazno.mogucnostMerenjaPoZonama', 'Merenje po zonama', 'select', enumValues.daNe, false, 'TROFAZNO'], ['trofazno.ugovorenaSnaga', 'Ugovorena snaga', 'number', null, false, 'TROFAZNO'],
      ['rasvetno.vremeUkljucenja', 'Vreme uključenja', 'time', null, false, 'RASVETNO'], ['rasvetno.vremeIskljucenja', 'Vreme isključenja', 'time', null, false, 'RASVETNO'], ['rasvetno.statusSenzora', 'Status senzora', 'text', null, false, 'RASVETNO'], ['rasvetno.radnoVreme', 'Radno vreme', 'number', null, false, 'RASVETNO'],
    ],
    related: [
      { title: 'Merenja ovog brojila', method: 'GET', path: (id) => `${id}/merenja`, fields: [] },
      { title: 'Kvarovi ovog brojila', method: 'GET', path: (id) => `${id}/kvarovi`, fields: [] },
    ],
  },
  merenja: {
    title: 'Merenja', singular: 'merenje', api: '/api/merenja', id: 'id', description: 'Očitavanja potrošnje i podaci o validaciji.',
    columns: [['id', 'ID'], ['serijskiBroj', 'Brojilo'], ['datumVremeMerenja', 'Datum i vreme'], ['potrosnjaAktivna', 'Aktivna potrošnja'], ['tipIzvora', 'Izvor'], ['isValidirano', 'Validirano']],
    fields: [
      ['serijskiBroj', 'Serijski broj brojila', 'text', null, true], ['datumVremeMerenja', 'Datum i vreme', 'datetime-local', null, true],
      ['potrosnjaAktivna', 'Aktivna potrošnja', 'number'], ['potrosnjaReaktivna', 'Reaktivna potrošnja', 'number'], ['snaga', 'Snaga', 'number'], ['napon', 'Napon', 'number'], ['struja', 'Struja', 'number'],
      ['tipMerenja', 'Tip merenja', 'text'], ['tipIzvora', 'Tip izvora', 'select', enumValues.tipIzvora], ['isValidirano', 'Validirano', 'select', enumValues.daNe, true], ['komentar', 'Komentar', 'textarea'],
    ],
    related: [{ title: 'Račun za merenje', method: 'GET', path: (id) => `${id}/racun`, fields: [] }],
  },
  racuni: {
    title: 'Računi', singular: 'račun', api: '/api/racuni', id: 'brojRacuna', description: 'Izdati računi, periodi potrošnje i naplata.',
    columns: [['brojRacuna', 'Broj računa'], ['imeIliNazivPotrosaca', 'Potrošač'], ['periodPotrosnjeOd', 'Period od'], ['periodPotrosnjeDo', 'Period do'], ['ukupanIznos', 'Ukupno'], ['status', 'Status']],
    fields: [
      ['brojRacuna', 'Broj računa', 'text', null, true], ['potrosacId', 'ID potrošača', 'number', null, true], ['merenjeId', 'ID merenja', 'number', null, true],
      ['datumIzdavanja', 'Datum izdavanja', 'date', null, true], ['rokPlacanja', 'Rok plaćanja', 'date', null, true], ['periodPotrosnjeOd', 'Period potrošnje od', 'date', null, true], ['periodPotrosnjeDo', 'Period potrošnje do', 'date', null, true],
      ['iznosBezPdv', 'Iznos bez PDV-a', 'number', null, true], ['pdv', 'PDV', 'number', null, true], ['status', 'Status', 'text', null, true], ['nacinPlacanja', 'Način plaćanja', 'text'], ['komentar', 'Komentar', 'textarea'],
    ],
  },
  kvarovi: {
    title: 'Kvarovi', singular: 'kvar', api: '/api/kvarovi', id: 'id', description: 'Prijave kvarova, prioriteti i otklanjanje.',
    columns: [['id', 'ID'], ['serijskiBroj', 'Brojilo'], ['imeIliNazivPotrosaca', 'Potrošač'], ['datumPrijave', 'Prijavljeno'], ['tipKvara', 'Tip'], ['status', 'Status'], ['prioritet', 'Prioritet']],
    fields: [
      ['serijskiBroj', 'Serijski broj brojila', 'text', null, true], ['potrosacId', 'ID potrošača', 'number', null, true], ['datumPrijave', 'Datum prijave', 'datetime-local', null, true],
      ['tipKvara', 'Tip kvara', 'text', null, true], ['opisProblema', 'Opis problema', 'textarea'], ['status', 'Status', 'select', enumValues.kvarStatus, true], ['datumOtklanjanja', 'Datum otklanjanja', 'datetime-local'],
      ['trajanjeUSatima', 'Trajanje u satima', 'number'], ['prioritet', 'Prioritet', 'select', enumValues.prioritet], ['nadlezniTim', 'Nadležni tim', 'text'], ['komentar', 'Komentar', 'textarea'],
    ],
    related: [{ title: 'Otkloni kvar', method: 'POST', path: (id) => `${id}/otkloni`, fields: [['datumOtklanjanja', 'Datum otklanjanja', 'datetime-local', null, true], ['trajanjeUSatima', 'Trajanje u satima', 'number'], ['komentar', 'Komentar', 'text']] }],
  },
  stanja: {
    title: 'Stanja mreže', singular: 'stanje mreže', api: '/api/stanja', id: 'id', description: 'Stanje mreže i energetske vrednosti po lokacijama.',
    columns: [['id', 'ID'], ['datumIVreme', 'Datum i vreme'], ['lokacija', 'Lokacija'], ['transformator', 'Transformator'], ['naponskiNivo', 'Naponski nivo'], ['status', 'Status']],
    fields: [
      ['datumIVreme', 'Datum i vreme', 'datetime-local', null, true], ['lokacija', 'Lokacija', 'text', null, true], ['naponskiNivo', 'Naponski nivo', 'number', null, true], ['status', 'Status', 'text', null, true], ['transformator', 'Transformator', 'text', null, true], ['komentar', 'Komentar', 'textarea'],
      ['ukupnaPotrosnja', 'Ukupna potrošnja', 'number', null, true], ['gubitak', 'Gubitak', 'number', null, true], ['distribuiranaEnergija', 'Distribuirana energija', 'number', null, true], ['proizvedenaEnergija', 'Proizvedena energija', 'number', null, true],
    ],
  },
}

const nav = Object.entries(resources)

function currentRoute() {
  const route = window.location.hash.replace(/^#\/?/, '')
  return resources[route] ? route : 'potrosaci'
}

function readPath(object, path) { return path.split('.').reduce((value, key) => value?.[key], object) }
function inputValue(value, type) { return value == null ? '' : (type === 'date' ? String(value).slice(0, 10) : type === 'datetime-local' ? String(value).slice(0, 16) : value) }
function makeBlank(resource) { return Object.fromEntries(resource.fields.map(([path, , type]) => [path, type === 'multi' ? [] : ''])) }

function makePayload(resource, values) {
  const payload = {}
  for (const [path, , type] of resource.fields) {
    if (path === 'datumiZameneText') continue
    if (path.startsWith('domacinstvo.') && values.tip !== 'DOMACINSTVO') continue
    if (path.startsWith('firma.') && values.tip !== 'FIRMA') continue
    const raw = values[path]
    if (raw === '' || raw == null) continue
    const value = type === 'number' ? Number(raw) : ['date', 'datetime-local'].includes(type) ? new Date(raw).toISOString() : raw
    const parts = path.split('.')
    let target = payload
    parts.forEach((part, index) => {
      if (index === parts.length - 1) target[part] = value
      else target = target[part] ??= {}
    })
  }
  if (resource.api === '/api/potrosaci') {
    if (values.tip !== 'DOMACINSTVO') payload.domacinstvo = null
    if (values.tip !== 'FIRMA') payload.firma = null
  }
  if (resource.api === '/api/brojila') {
    payload.datumiZamene = (values.datumiZameneText ?? '').split(',').map((item) => item.trim()).filter(Boolean).map((item) => new Date(item).toISOString())
    for (const type of ['mehanicko', 'pametno', 'trofazno', 'rasvetno']) {
      if (!(values.tipoviBrojila ?? []).includes(type.toUpperCase())) payload[type] = null
      else payload[type] ??= {}
    }
  }
  return payload
}

async function api(path, options = {}) {
  const response = await fetch(path, { ...options, headers: { ...(options.body ? { 'Content-Type': 'application/json' } : {}), ...options.headers } })
  const text = await response.text()
  let data = null
  if (text) { try { data = JSON.parse(text) } catch { data = text } }
  if (!response.ok) throw new Error(data?.message ?? data?.title ?? (typeof data === 'string' ? data : `Greška ${response.status}`))
  return data
}

function Field({ definition, value, onChange, disabled }) {
  const [name, label, type, options, required] = definition
  if (type === 'multi') return <label className="field"><span>{label}{required && ' *'}</span><select multiple value={Array.isArray(value) ? value : []} onChange={(event) => onChange(name, Array.from(event.target.selectedOptions, (option) => option.value))} disabled={disabled}>{options.map((option) => <option key={option}>{option}</option>)}</select><small>Drži Ctrl/Cmd za izbor više tipova.</small></label>
  const control = type === 'textarea' ? <textarea rows="3" value={value ?? ''} onChange={(event) => onChange(name, event.target.value)} required={required} disabled={disabled} /> : type === 'select' ? <select value={value ?? ''} onChange={(event) => onChange(name, event.target.value)} required={required} disabled={disabled}><option value="">Izaberite…</option>{options.map((option) => <option key={option}>{option}</option>)}</select> : <input type={type} step={type === 'number' ? 'any' : undefined} value={inputValue(value, type)} onChange={(event) => onChange(name, event.target.value)} required={required} disabled={disabled} />
  return <label className="field"><span>{label}{required && ' *'}</span>{control}</label>
}

function ResourcePage({ resourceKey, onConnection }) {
  const resource = resources[resourceKey]
  const [rows, setRows] = useState([])
  const [values, setValues] = useState(() => makeBlank(resource))
  const [mode, setMode] = useState('create')
  const [selectedId, setSelectedId] = useState(null)
  const [busy, setBusy] = useState(false)
  const [notice, setNotice] = useState('')
  const [error, setError] = useState('')
  const [detail, setDetail] = useState(null)
  const [actionValues, setActionValues] = useState({})
  const [actionResult, setActionResult] = useState(null)

  const load = useCallback(async () => {
    setBusy(true); setError('')
    try { setRows(await api(resource.api) ?? []); onConnection(true) }
    catch (exception) { setError(exception.message); onConnection(false) }
    finally { setBusy(false) }
  }, [resource.api, onConnection])
  useEffect(() => { load() }, [load])

  const change = (name, value) => setValues((previous) => ({ ...previous, [name]: value }))
  const fields = resource.fields.filter((field) => {
    const condition = field[5]
    if (!condition) return true
    if (condition === 'DOMACINSTVO' || condition === 'FIRMA') return values.tip === condition
    return (values.tipoviBrojila ?? []).includes(condition)
  })
  const reset = () => { setValues(makeBlank(resource)); setMode('create'); setSelectedId(null) }

  async function edit(id) {
    setBusy(true); setError('')
    try {
      const item = await api(`${resource.api}/${encodeURIComponent(id)}`)
      const next = makeBlank(resource)
      for (const [path, , type] of resource.fields) {
        if (path === 'datumiZameneText') next[path] = (item.datumiZamene ?? []).map((date) => String(date).slice(0, 10)).join(', ')
        else next[path] = inputValue(readPath(item, path), type)
      }
      setValues(next); setMode('edit'); setSelectedId(id); setNotice(`Učitani su podaci za ${id}.`)
    } catch (exception) { setError(exception.message) }
    finally { setBusy(false) }
  }

  async function remove(id) {
    if (!window.confirm(`Obrisati zapis ${id}?`)) return
    setBusy(true); setError('')
    try { await api(`${resource.api}/${encodeURIComponent(id)}`, { method: 'DELETE' }); setNotice(`Zapis ${id} je obrisan.`); await load() }
    catch (exception) { setError(exception.message) }
    finally { setBusy(false) }
  }

  async function save(event) {
    event.preventDefault(); setBusy(true); setError(''); setNotice('')
    try {
      const payload = makePayload(resource, values)
      if (mode === 'edit' && resource.id !== 'id') payload[resource.id] = selectedId
      const path = mode === 'edit' ? `${resource.api}/${encodeURIComponent(selectedId)}` : resource.api
      await api(path, { method: mode === 'edit' ? 'PUT' : 'POST', body: JSON.stringify(payload) })
      setNotice(mode === 'edit' ? 'Izmene su sačuvane.' : 'Zapis je kreiran.')
      reset(); await load()
    } catch (exception) { setError(exception.message) }
    finally { setBusy(false) }
  }

  async function runRelated(action, event) {
    event.preventDefault()
    const data = actionValues[action.title] ?? {}
    const id = selectedId ?? data.id
    if (!id) { setError('Unesi ID zapisa ili izaberi red iz tabele.'); return }
    const body = {}
    for (const [key, , type] of action.fields) {
      const raw = data[key]
      if (raw !== '' && raw != null) body[key] = type === 'number' ? Number(raw) : ['date', 'datetime-local'].includes(type) ? new Date(raw).toISOString() : raw
    }
    if (resourceKey === 'potrosaci') body.potrosacId = Number(id)
    const path = `${resource.api}/${action.path(id, data)}`
    setError(''); setActionResult(null)
    try {
      const result = await api(path, { method: action.method, ...(['POST', 'PUT'].includes(action.method) ? { body: JSON.stringify(body) } : {}) })
      setActionResult(result ?? { message: 'Operacija je uspešno izvršena.' })
      if (action.method !== 'GET') await load()
    } catch (exception) { setError(exception.message) }
  }

  return <section className="page-content">
    <div className="page-heading"><div><p className="eyebrow">RESURSI / {resource.title.toLocaleUpperCase('sr-Latn')}</p><h1>{resource.title}</h1><p>{resource.description}</p></div><button className="button secondary" onClick={load} disabled={busy}>↻ Osveži</button></div>
    {notice && <div className="notice success" role="status">{notice}<button onClick={() => setNotice('')}>×</button></div>}
    {error && <div className="notice error" role="alert">{error}<button onClick={() => setError('')}>×</button></div>}
    <div className="content-grid">
      <section className="panel form-panel"><div className="panel-heading"><div><span className="panel-kicker">{mode === 'edit' ? 'IZMENA ZAPISA' : 'NOVI ZAPIS'}</span><h2>{mode === 'edit' ? `Izmeni ${resource.singular}` : `Dodaj ${resource.singular}`}</h2></div>{mode === 'edit' && <button className="icon-button" onClick={reset}>＋</button>}</div>
        <form onSubmit={save} className="entity-form"><div className="form-fields">{fields.map((field) => <Field key={field[0]} definition={field} value={values[field[0]]} onChange={change} disabled={busy || (mode === 'edit' && field[0] === resource.id)} />)}</div><div className="form-actions"><button className="button primary" disabled={busy}>{busy ? 'Radim…' : mode === 'edit' ? 'Sačuvaj izmene' : 'Kreiraj zapis'}</button>{mode === 'edit' && <button className="button secondary" type="button" onClick={reset}>Odustani</button>}</div></form>
      </section>
      <section className="panel table-panel"><div className="panel-heading"><div><span className="panel-kicker">PODACI IZ API-JA</span><h2>{resource.title} <span className="count">{rows.length}</span></h2></div></div>
        {busy && rows.length === 0 ? <div className="empty-state">Učitavanje…</div> : rows.length === 0 ? <div className="empty-state">Nema zapisa za prikaz.</div> : <div className="table-wrap"><table><thead><tr>{resource.columns.map(([, label]) => <th key={label}>{label}</th>)}<th>Akcije</th></tr></thead><tbody>{rows.map((row, index) => { const id = row[resource.id]; return <tr key={id ?? index}>{resource.columns.map(([key]) => <td key={key}>{Array.isArray(row[key]) ? row[key].join(', ') : row[key] == null ? '—' : String(row[key])}</td>)}<td><div className="row-actions"><button onClick={async () => { try { setDetail(await api(`${resource.api}/${encodeURIComponent(id)}`)) } catch (exception) { setError(exception.message) } }}>Detalji</button><button onClick={() => edit(id)}>Izmeni</button><button className="danger-link" onClick={() => remove(id)}>Obriši</button></div></td></tr> })}</tbody></table></div>}
      </section>
    </div>
    {resource.related?.length > 0 && <section className="panel related-panel"><div className="panel-heading"><div><span className="panel-kicker">DODATNE API OPERACIJE</span><h2>Povezani podaci</h2></div></div><div className="related-grid">{resource.related.map((action) => <form key={action.title} className="related-card" onSubmit={(event) => runRelated(action, event)}><h3>{action.title}</h3>{!selectedId && <label className="field"><span>ID zapisa</span><input value={actionValues[action.title]?.id ?? ''} onChange={(event) => setActionValues((old) => ({ ...old, [action.title]: { ...old[action.title], id: event.target.value } }))} required /></label>}{action.fields.map((field) => <Field key={field[0]} definition={field} value={actionValues[action.title]?.[field[0]] ?? ''} onChange={(name, value) => setActionValues((old) => ({ ...old, [action.title]: { ...old[action.title], [name]: value } }))} />)}<button className="button secondary">{action.method === 'GET' ? 'Učitaj podatke' : action.method === 'DELETE' ? 'Raskini vezu' : 'Izvrši operaciju'}</button></form>)}</div>{actionResult && <pre className="result-block">{JSON.stringify(actionResult, null, 2)}</pre>}</section>}
    {detail && <div className="modal-backdrop" onClick={() => setDetail(null)}><section className="detail-modal" onClick={(event) => event.stopPropagation()}><div className="panel-heading"><div><span className="panel-kicker">DETALJI</span><h2>{resource.singular}</h2></div><button className="icon-button" onClick={() => setDetail(null)}>×</button></div><pre className="result-block">{JSON.stringify(detail, null, 2)}</pre></section></div>}
  </section>
}

function App() {
  const [page, setPage] = useState(currentRoute)
  const [apiOnline, setApiOnline] = useState(false)
  const onConnection = useCallback((value) => setApiOnline(value), [])
  useEffect(() => { const handler = () => setPage(currentRoute()); window.addEventListener('hashchange', handler); if (!window.location.hash) window.location.hash = '#/potrosaci'; return () => window.removeEventListener('hashchange', handler) }, [])
  return <div className="app-shell"><aside className="sidebar"><a className="brand" href="#/potrosaci"><span className="brand-mark">E</span><span><strong>EPS Tracker</strong><small>Administracija podataka</small></span></a><div className="nav-label">RADNI PROSTOR</div><nav>{nav.map(([key, resource], index) => <a key={key} href={`#/${key}`} className={page === key ? 'active' : ''}><span className="nav-icon">{['◉', '▤', '⌁', '▧', '⚡', '◷'][index]}</span>{resource.title}</a>)}</nav><div className="sidebar-footer"><span className={`status-dot ${apiOnline ? 'online' : ''}`} />{apiOnline ? 'API povezan' : 'API nije dostupan'}</div></aside><main className="main-area"><header className="topbar"><div><span>EPS /</span> {resources[page].title}</div><div className="topbar-note">Frontend za rad i proveru API-ja</div></header><ResourcePage key={page} resourceKey={page} onConnection={onConnection} /></main></div>
}

export default App
