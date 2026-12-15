import { useState, useMemo } from 'react'
import { ChevronUp, ChevronDown, Search, Filter } from 'lucide-react'

export function DataTable({ 
  columns, 
  data, 
  keyField = 'id',
  sortable = true,
  filterable = true,
  selectable = false,
  onSelectionChange,
  selectedRows = [],
  loading = false,
  emptyMessage = 'No data available',
  rowActions,
  className = ''
}) {
  const [sortConfig, setSortConfig] = useState({ key: null, direction: 'asc' })
  const [filterText, setFilterText] = useState('')
  const [columnFilters, setColumnFilters] = useState({})

  const processedData = useMemo(() => {
    let result = [...data]

    if (filterText) {
      const search = filterText.toLowerCase()
      result = result.filter(row => 
        columns.some(col => {
          const value = row[col.key]
          return value != null && String(value).toLowerCase().includes(search)
        })
      )
    }

    Object.entries(columnFilters).forEach(([key, value]) => {
      if (value) {
        result = result.filter(row => String(row[key]).toLowerCase().includes(value.toLowerCase()))
      }
    })

    if (sortConfig.key) {
      result.sort((a, b) => {
        const aVal = a[sortConfig.key]
        const bVal = b[sortConfig.key]
        if (aVal == null && bVal == null) return 0
        if (aVal == null) return 1
        if (bVal == null) return -1
        const comparison = String(aVal).localeCompare(String(bVal), undefined, { numeric: true })
        return sortConfig.direction === 'asc' ? comparison : -comparison
      })
    }

    return result
  }, [data, columns, filterText, columnFilters, sortConfig])

  const handleSort = (key) => {
    if (!sortable) return
    setSortConfig(prev => ({
      key,
      direction: prev.key === key && prev.direction === 'asc' ? 'desc' : 'asc'
    }))
  }

  const handleSelectAll = () => {
    if (selectedRows.length === processedData.length) {
      onSelectionChange?.([])
    } else {
      onSelectionChange?.(processedData.map(row => row[keyField]))
    }
  }

  const handleRowSelect = (id) => {
    onSelectionChange?.(
      selectedRows.includes(id)
        ? selectedRows.filter(x => x !== id)
        : [...selectedRows, id]
    )
  }

  const allSelected = processedData.length > 0 && selectedRows.length === processedData.length
  const someSelected = selectedRows.length > 0 && !allSelected

  if (loading) {
    return (
      <div className="table-container">
        <table className="table">
          <thead>
            <tr>
              {selectable && <th style={{ width: 48 }} />}
              {columns.map(col => <th key={col.key}>{col.header}</th>)}
              {rowActions && <th style={{ width: 80 }} />}
            </tr>
          </thead>
          <tbody>
            {[...Array(5)].map((_, i) => (
              <tr key={i}>
                {selectable && <td />}
                {columns.map(col => <td key={col.key}><div className="skeleton" style={{ height: 16, width: '60%' }} /></td>)}
                {rowActions && <td />}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    )
  }

  return (
    <div className={`${className}`}>
      {filterable && (
        <div style={{ marginBottom: 16, display: 'flex', gap: 12, flexWrap: 'wrap' }}>
          <div style={{ flex: 1, minWidth: 200, position: 'relative' }}>
            <Search style={{ position: 'absolute', left: 12, top: '50%', transform: 'translateY(-50%)', width: 18, height: 18, color: 'var(--color-text-muted)' }} />
            <input
              type="search"
              className="input"
              placeholder="Search..."
              value={filterText}
              onChange={(e) => setFilterText(e.target.value)}
              style={{ paddingLeft: 36 }}
            />
          </div>
        </div>
      )}

      <div className="table-container">
        <table className="table">
          <thead>
            <tr>
              {selectable && (
                <th style={{ width: 48, padding: '12px 8px' }}>
                  <input
                    type="checkbox"
                    checked={allSelected}
                    indeterminate={someSelected}
                    onChange={handleSelectAll}
                    aria-label="Select all rows"
                  />
                </th>
              )}
              {columns.map(col => (
                <th
                  key={col.key}
                  style={{
                    cursor: col.sortable !== false && sortable ? 'pointer' : 'default',
                    userSelect: 'none',
                    display: 'flex',
                    alignItems: 'center',
                    gap: 8,
                  }}
                  onClick={() => handleSort(col.key)}
                >
                  <span>{col.header}</span>
                  {col.sortable !== false && sortable && sortConfig.key === col.key && (
                    sortConfig.direction === 'asc' ? <ChevronUp style={{ width: 14, height: 14 }} /> : <ChevronDown style={{ width: 14, height: 14 }} />
                  )}
                </th>
              ))}
              {rowActions && <th style={{ width: 80, textAlign: 'right' }}>Actions</th>}
            </tr>
            {filterable && columns.some(c => c.filterable) && (
              <tr style={{ background: 'var(--color-bg-secondary)' }}>
                {selectable && <th />}
                {columns.map(col => (
                  <th key={`filter-${col.key}`} style={{ padding: 8 }}>
                    {col.filterable ? (
                      <input
                        type="text"
                        className="input"
                        placeholder={`Filter ${col.header}...`}
                        value={columnFilters[col.key] || ''}
                        onChange={(e) => setColumnFilters(prev => ({ ...prev, [col.key]: e.target.value }))}
                        onClick={(e) => e.stopPropagation()}
                        style={{ padding: '6px 10px', fontSize: 12 }}
                      />
                    ) : null}
                  </th>
                ))}
                {rowActions && <th />}
              </tr>
            )}
          </thead>
          <tbody>
            {processedData.length === 0 ? (
              <tr>
                <td colSpan={columns.length + (selectable ? 1 : 0) + (rowActions ? 1 : 0)} style={{ textAlign: 'center', padding: 48, color: 'var(--color-text-muted)' }}>
                  {emptyMessage}
                </td>
              </tr>
            ) : (
              processedData.map(row => (
                <tr key={row[keyField]}>
                  {selectable && (
                    <td style={{ padding: '12px 8px' }}>
                      <input
                        type="checkbox"
                        checked={selectedRows.includes(row[keyField])}
                        onChange={() => handleRowSelect(row[keyField])}
                        onClick={(e) => e.stopPropagation()}
                      />
                    </td>
                  )}
                  {columns.map(col => (
                    <td key={col.key}>
                      {col.render ? col.render(row[col.key], row) : row[col.key] ?? '—'}
                    </td>
                  ))}
                  {rowActions && (
                    <td style={{ textAlign: 'right', paddingRight: 16 }}>
                      <div style={{ display: 'inline-flex', gap: 4 }}>
                        {rowActions.map((action, i) => (
                          <button
                            key={i}
                            className="btn btn-ghost btn-sm"
                            onClick={(e) => { e.stopPropagation(); action.onClick(row); }}
                            disabled={action.disabled?.(row)}
                            title={action.title}
                          >
                            {action.icon}
                          </button>
                        ))}
                      </div>
                    </td>
                  )}
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      {processedData.length > 0 && (
        <div style={{ marginTop: 12, display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 13, color: 'var(--color-text-secondary)' }}>
          <span>Showing {processedData.length} of {data.length} rows</span>
        </div>
      )}
    </div>
  )
}