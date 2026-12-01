export default function Notice({ kind, children, onDismiss }) {
  if (!children) return null
  return <div className={`notice ${kind}`} role={kind === 'error' ? 'alert' : 'status'}>{children}{onDismiss && <button onClick={onDismiss}>×</button>}</div>
}
