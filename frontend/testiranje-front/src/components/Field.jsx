import { inputValue } from '../lib/resourceForm'

export default function Field({ definition, value, onChange, disabled = false }) {
  const [name, label, type, options = [], required = false] = definition

  if (type === 'multi') {
    return <label className="field">
      <span>{label}{required && ' *'}</span>
      <select multiple value={Array.isArray(value) ? value : []} onChange={(event) => onChange(name, Array.from(event.target.selectedOptions, (option) => option.value))} disabled={disabled}>
        {options.map((option) => <option key={option}>{option}</option>)}
      </select>
      <small>Drži Ctrl/Cmd za izbor više tipova.</small>
    </label>
  }

  const common = { required, disabled, value: value ?? '', onChange: (event) => onChange(name, event.target.value) }
  const control = type === 'textarea'
    ? <textarea {...common} rows="3" />
    : type === 'select'
      ? <select {...common}><option value="">Izaberite…</option>{options.map((option) => <option key={option}>{option}</option>)}</select>
      : <input {...common} type={type} step={type === 'number' ? 'any' : undefined} value={inputValue(value, type)} />

  return <label className="field"><span>{label}{required && ' *'}</span>{control}</label>
}
