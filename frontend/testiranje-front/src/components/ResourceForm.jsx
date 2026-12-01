import Field from './Field'

export default function ResourceForm({ resource, fields, values, mode, busy, onChange, onSubmit, onReset }) {
  return <section className="panel form-panel">
    <div className="panel-heading"><div><span className="panel-kicker">{mode === 'edit' ? 'IZMENA ZAPISA' : 'NOVI ZAPIS'}</span><h2>{mode === 'edit' ? `Izmeni ${resource.singular}` : `Dodaj ${resource.singular}`}</h2></div>{mode === 'edit' && <button className="icon-button" onClick={onReset}>＋</button>}</div>
    <form onSubmit={onSubmit} className="entity-form">
      <div className="form-fields">{fields.map((field) => <Field key={field[0]} definition={field} value={values[field[0]]} onChange={onChange} disabled={busy || (mode === 'edit' && field[0] === resource.id)} />)}</div>
      <div className="form-actions"><button className="button primary" disabled={busy}>{busy ? 'Radim…' : mode === 'edit' ? 'Sačuvaj izmene' : 'Kreiraj zapis'}</button>{mode === 'edit' && <button className="button secondary" type="button" onClick={onReset}>Odustani</button>}</div>
    </form>
  </section>
}
