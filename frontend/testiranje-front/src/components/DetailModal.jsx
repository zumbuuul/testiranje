export default function DetailModal({ resource, detail, onClose }) {
  if (!detail) return null
  return <div className="modal-backdrop" onClick={onClose}>
    <section className="detail-modal" onClick={(event) => event.stopPropagation()}>
      <div className="panel-heading"><div><span className="panel-kicker">DETALJI</span><h2>{resource.singular}</h2></div><button className="icon-button" onClick={onClose}>×</button></div>
      <pre className="result-block">{JSON.stringify(detail, null, 2)}</pre>
    </section>
  </div>
}
