import { useCallback, useEffect, useState } from 'react'
import { api } from '../lib/api'
import { inputValue, makeBlank, makePayload, readPath } from '../lib/resourceForm'
import { resources } from '../config/resources'
import DetailModal from './DetailModal'
import Notice from './Notice'
import PotrosacVezePanel from './PotrosacVezePanel'
import RelatedActions from './RelatedActions'
import ResourceForm from './ResourceForm'
import ResourceTable from './ResourceTable'

export default function ResourcePage({ resourceKey, onConnection }) {
  const resource = resources[resourceKey]
  const [rows, setRows] = useState([])
  const [values, setValues] = useState(() => makeBlank(resource))
  const [mode, setMode] = useState('create')
  const [selectedId, setSelectedId] = useState(null)
  const [busy, setBusy] = useState(true)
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
  useEffect(() => {
    let cancelled = false
    api(resource.api)
      .then((result) => {
        if (!cancelled) { setRows(result ?? []); onConnection(true) }
      })
      .catch((exception) => {
        if (!cancelled) { setError(exception.message); onConnection(false) }
      })
      .finally(() => { if (!cancelled) setBusy(false) })
    return () => { cancelled = true }
  }, [resource.api, onConnection])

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
    const path = `${resource.api}/${action.path(id, data)}`
    setError(''); setActionResult(null)
    try {
      const result = await api(path, { method: action.method, ...(['POST', 'PUT'].includes(action.method) ? { body: JSON.stringify(body) } : {}) })
      setActionResult(result ?? { message: 'Operacija je uspešno izvršena.' })
      if (action.method !== 'GET') await load()
    } catch (exception) { setError(exception.message) }
  }

  async function openDetails(id) {
    try { setDetail(await api(`${resource.api}/${encodeURIComponent(id)}`)) }
    catch (exception) { setError(exception.message) }
  }

  function changeActionValue(actionTitle, name, value) {
    setActionValues((previous) => ({ ...previous, [actionTitle]: { ...previous[actionTitle], [name]: value } }))
  }

  return <section className="page-content">
    <div className="page-heading"><div><p className="eyebrow">RESURSI / {resource.title.toLocaleUpperCase('sr-Latn')}</p><h1>{resource.title}</h1><p>{resource.description}</p></div><button className="button secondary" onClick={load} disabled={busy}>↻ Osveži</button></div>
    <Notice kind="success" onDismiss={() => setNotice('')}>{notice}</Notice>
    <Notice kind="error" onDismiss={() => setError('')}>{error}</Notice>
    <div className="content-grid">
      <ResourceForm resource={resource} fields={fields} values={values} mode={mode} busy={busy} onChange={change} onSubmit={save} onReset={reset} />
      <ResourceTable resource={resource} rows={rows} busy={busy} onDetails={openDetails} onEdit={edit} onDelete={remove} />
    </div>
    {resourceKey === 'potrosaci' && <PotrosacVezePanel potrosaci={rows} onChanged={load} />}
    <RelatedActions actions={resource.related} values={actionValues} result={actionResult} selectedId={selectedId} onChange={changeActionValue} onSubmit={runRelated} />
    <DetailModal resource={resource} detail={detail} onClose={() => setDetail(null)} />
  </section>
}
