export function readPath(object, path) {
  return path.split('.').reduce((value, key) => value?.[key], object)
}

export function inputValue(value, type) {
  if (value == null) return ''
  if (type === 'date') return String(value).slice(0, 10)
  if (type === 'datetime-local') return String(value).slice(0, 16)
  return value
}

export function makeBlank(resource) {
  return Object.fromEntries(resource.fields.map(([path, , type]) => [path, type === 'multi' ? [] : '']))
}

export function makePayload(resource, values) {
  const payload = {}
  for (const [path, , type] of resource.fields) {
    if (path === 'datumiZameneText') continue
    if (path.startsWith('domacinstvo.') && values.tip !== 'DOMACINSTVO') continue
    if (path.startsWith('firma.') && values.tip !== 'FIRMA') continue
    const raw = values[path]
    if (raw === '' || raw == null) continue

    const value = type === 'number'
      ? Number(raw)
      : ['date', 'datetime-local'].includes(type)
        ? new Date(raw).toISOString()
        : raw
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
    payload.datumiZamene = (values.datumiZameneText ?? '')
      .split(',').map((item) => item.trim()).filter(Boolean)
      .map((item) => new Date(item).toISOString())
    for (const type of ['mehanicko', 'pametno', 'trofazno', 'rasvetno']) {
      if (!(values.tipoviBrojila ?? []).includes(type.toUpperCase())) payload[type] = null
      else payload[type] ??= {}
    }
  }

  return payload
}
