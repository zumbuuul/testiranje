import Field from './Field'

export default function RelatedActions({ actions, values, result, selectedId, onChange, onSubmit }) {
  if (!actions?.length) return null

  return <section className="panel related-panel">
    <div className="panel-heading"><div><span className="panel-kicker">DODATNE API OPERACIJE</span><h2>Povezani podaci</h2></div></div>
    <div className="related-grid">{actions.map((action) => <form key={action.title} className="related-card" onSubmit={(event) => onSubmit(action, event)}>
      <h3>{action.title}</h3>
      {!selectedId && <label className="field"><span>ID zapisa</span><input value={values[action.title]?.id ?? ''} onChange={(event) => onChange(action.title, 'id', event.target.value)} required /></label>}
      {action.fields.map((field) => <Field key={field[0]} definition={field} value={values[action.title]?.[field[0]] ?? ''} onChange={(name, value) => onChange(action.title, name, value)} />)}
      <button className="button secondary">{action.method === 'GET' ? 'Učitaj podatke' : action.method === 'DELETE' ? 'Raskini vezu' : 'Izvrši operaciju'}</button>
    </form>)}</div>
    {result && <pre className="result-block">{JSON.stringify(result, null, 2)}</pre>}
  </section>
}
