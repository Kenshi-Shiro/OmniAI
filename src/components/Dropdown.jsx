import { useEffect, useRef, useState } from 'react'

export function Dropdown({ trigger, items, align = 'right', closeOnSelect = true }) {
  const [open, setOpen] = useState(false)
  const ref = useRef(null)

  useEffect(() => {
    const handleClickOutside = (e) => {
      if (ref.current && !ref.current.contains(e.target)) {
        setOpen(false)
      }
    }
    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [])

  const handleItemClick = (item, e) => {
    item.onClick?.(e)
    if (closeOnSelect) setOpen(false)
  }

  const handleKeyDown = (e) => {
    if (e.key === 'Escape') setOpen(false)
  }

  return (
    <div className="dropdown" ref={ref} onKeyDown={handleKeyDown}>
      <div onClick={() => setOpen(!open)}>{trigger}</div>
      {open && (
        <div
          className="dropdown-menu"
          style={{
            minWidth: 180,
            [align === 'right' ? 'right' : 'left']: 0,
            [align === 'right' ? 'left' : 'right']: 'auto',
          }}
          role="menu"
        >
          {items.map((item, index) => (
            item.divider ? (
              <div key={`divider-${index}`} className="dropdown-divider" />
            ) : (
              <button
                key={item.id || index}
                className={`dropdown-item ${item.danger ? 'danger' : ''} ${item.disabled ? 'disabled' : ''}`}
                onClick={(e) => handleItemClick(item, e)}
                disabled={item.disabled}
                role="menuitem"
                tabIndex={-1}
              >
                {item.icon && <span style={{ display: 'flex' }}>{item.icon}</span>}
                <span>{item.label}</span>
                {item.shortcut && <span style={{ marginLeft: 'auto', fontSize: 11, color: 'var(--color-text-muted)' }}>{item.shortcut}</span>}
              </button>
            )
          ))}
        </div>
      )}
    </div>
  )
}

export function Select({ options, value, onChange, placeholder, disabled, error, className = '' }) {
  const [open, setOpen] = useState(false)
  const ref = useRef(null)
  const selectedOption = options.find(o => o.value === value)

  useEffect(() => {
    const handleClickOutside = (e) => {
      if (ref.current && !ref.current.contains(e.target)) setOpen(false)
    }
    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [])

  return (
    <div className="dropdown" ref={ref} style={{ width: '100%' }}>
      <button
        className={`input ${error ? 'input-error' : ''} ${className}`}
        onClick={() => !disabled && setOpen(!open)}
        disabled={disabled}
        aria-haspopup="listbox"
        aria-expanded={open}
        style={{ justifyContent: 'space-between', textAlign: 'left' }}
      >
        <span style={{ color: value ? 'var(--color-text-primary)' : 'var(--color-text-muted)' }}>
          {selectedOption?.label || placeholder}
        </span>
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" style={{ transition: 'transform 0.2s', transform: open ? 'rotate(180deg)' : 'rotate(0)' }}>
          <polyline points="6 9 12 15 18 9"/>
        </svg>
      </button>
      {open && (
        <div className="dropdown-menu" style={{ width: '100%', maxHeight: 240, overflow: 'auto', zIndex: 100 }} role="listbox">
          {options.map((option) => (
            <button
              key={option.value}
              className={`dropdown-item ${value === option.value ? 'active' : ''}`}
              onClick={() => { onChange(option.value); setOpen(false); }}
              role="option"
              aria-selected={value === option.value}
              tabIndex={-1}
              style={{ justifyContent: 'space-between' }}
            >
              <span>{option.label}</span>
              {value === option.value && (
                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5"><polyline points="20 6 9 17 4 12"/></svg>
              )}
            </button>
          ))}
        </div>
      )}
    </div>
  )
}