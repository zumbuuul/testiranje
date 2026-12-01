export default function ResourceTable({ resource, rows, busy, onDetails, onEdit, onDelete }) {
  return <section className="panel table-panel">
    <div className="panel-heading"><div><span className="panel-kicker">PODACI IZ API-JA</span><h2>{resource.title} <span className="count">{rows.length}</span></h2></div></div>
    {busy && rows.length === 0 ? <div className="empty-state">Učitavanje…</div> : rows.length === 0 ? <div className="empty-state">Nema zapisa za prikaz.</div> : <div className="table-wrap"><table>
      <thead><tr>{resource.columns.map(([, label]) => <th key={label}>{label}</th>)}<th>Akcije</th></tr></thead>
      <tbody>{rows.map((row, index) => {
        const id = row[resource.id]
        return <tr key={id ?? index}>
          {resource.columns.map(([key]) => <td key={key}>{Array.isArray(row[key]) ? row[key].join(', ') : row[key] == null ? '—' : String(row[key])}</td>)}
          <td><div className="row-actions"><button onClick={() => onDetails(id)}>Detalji</button><button onClick={() => onEdit(id)}>Izmeni</button><button className="danger-link" onClick={() => onDelete(id)}>Obriši</button></div></td>
        </tr>
      })}</tbody>
    </table></div>}
  </section>
}
