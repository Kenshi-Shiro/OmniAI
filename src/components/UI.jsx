import { forwardRef } from 'react'
import { X, ChevronDown, Loader2, Copy, Check, AlertCircle, CheckCircle, Info, AlertTriangle } from 'lucide-react'

export const Card = forwardRef(({ children, className = '', padding = true, ...props }, ref) => (
  <div
    ref={ref}
    className={`card ${className}`}
    style={{ padding: padding ? 'var(--spacing-6)' : 0, ...props.style }}
    {...props}
  >
    {children}
  </div>
))
Card.displayName = 'Card'

export const StatCard = ({ label, value, change, trend, icon: Icon, iconColor }) => (
  <div className="stat-card">
    <div className="stat-header">
      <div className="stat-icon" style={{ color: iconColor || 'var(--color-text-secondary)' }}>
        <Icon strokeWidth={2} />
      </div>
      {change && (
        <span className={`stat-trend ${trend === 'up' ? 'trend-up' : trend === 'down' ? 'trend-down' : ''}`}>
          {trend === 'up' ? '↑' : trend === 'down' ? '↓' : '→'} {change}
        </span>
      )}
    </div>
    <div className="stat-value" style={{ color: iconColor || 'var(--color-text-primary)' }}>{value}</div>
    <div className="stat-label">{label}</div>
  </div>
)

export const Button = forwardRef(({ 
  children, 
  variant = 'primary', 
  size = 'md', 
  icon, 
  iconSpin,
  loading, 
  disabled, 
  className = '', 
  fullWidth,
  ...props 
}, ref) => {
  const variants = {
    primary: 'btn btn-primary',
    secondary: 'btn btn-secondary',
    ghost: 'btn btn-ghost',
    danger: 'btn btn-primary', // Same styling, semantic difference
  }
  const sizes = {
    sm: 'btn-sm',
    md: '',
    lg: 'btn-lg',
  }

  return (
    <button
      ref={ref}
      className={`${variants[variant]} ${sizes[size]} ${className} ${fullWidth ? 'w-full' : ''}`}
      disabled={disabled || loading}
      {...props}
    >
      {loading ? (
        <Loader2 className="spin" style={{ width: 16, height: 16 }} />
      ) : icon ? (
        <span style={{ display: 'flex', animation: iconSpin ? 'spin 1s linear infinite' : 'none' }}>{icon}</span>
      ) : null}
      <span>{children}</span>
    </button>
  )
})
Button.displayName = 'Button'

export const Input = forwardRef(({ label, error, helperText, className = '', id, ...props }, ref) => {
  const inputId = id || `input-${Math.random().toString(36).substr(2, 9)}`
  const errorId = `${inputId}-error`
  const helperId = `${inputId}-helper`

  return (
    <div className="form-group" style={{ width: '100%' }}>
      {label && <label htmlFor={inputId} className="label">{label}</label>}
      <input
        ref={ref}
        id={inputId}
        className={`input ${error ? 'input-error' : ''} ${className}`}
        aria-invalid={error ? 'true' : 'false'}
        aria-describedby={error ? errorId : helperText ? helperId : undefined}
        {...props}
      />
      {error && <div id={errorId} className="helper-text" style={{ color: '#b00020' }}><AlertCircle style={{ width: 12, height: 12, display: 'inline-block', verticalAlign: 'middle', marginRight: 4 }} />{error}</div>}
      {helperText && !error && <div id={helperId} className="helper-text">{helperText}</div>}
    </div>
  )
})
Input.displayName = 'Input'

export const Textarea = forwardRef(({ label, error, helperText, className = '', id, rows = 4, ...props }, ref) => {
  const inputId = id || `textarea-${Math.random().toString(36).substr(2, 9)}`
  const errorId = `${inputId}-error`
  const helperId = `${inputId}-helper`

  return (
    <div className="form-group" style={{ width: '100%' }}>
      {label && <label htmlFor={inputId} className="label">{label}</label>}
      <textarea
        ref={ref}
        id={inputId}
        className={`input ${error ? 'input-error' : ''} ${className}`}
        aria-invalid={error ? 'true' : 'false'}
        aria-describedby={error ? errorId : helperText ? helperId : undefined}
        rows={rows}
        style={{ resize: 'vertical', minHeight: rows * 24, ...props.style }}
        {...props}
      />
      {error && <div id={errorId} className="helper-text" style={{ color: '#b00020' }}><AlertCircle style={{ width: 12, height: 12, display: 'inline-block', verticalAlign: 'middle', marginRight: 4 }} />{error}</div>}
      {helperText && !error && <div id={helperId} className="helper-text">{helperText}</div>}
    </div>
  )
})
Textarea.displayName = 'Textarea'

export const Select = forwardRef(({ label, error, helperText, options, placeholder, className = '', id, ...props }, ref) => {
  const selectId = id || `select-${Math.random().toString(36).substr(2, 9)}`
  const errorId = `${selectId}-error`
  const helperId = `${selectId}-helper`

  return (
    <div className="form-group" style={{ width: '100%' }}>
      {label && <label htmlFor={selectId} className="label">{label}</label>}
      <select
        ref={ref}
        id={selectId}
        className={`input ${error ? 'input-error' : ''} ${className}`}
        aria-invalid={error ? 'true' : 'false'}
        aria-describedby={error ? errorId : helperText ? helperId : undefined}
        {...props}
      >
        {placeholder && <option value="" disabled>{placeholder}</option>}
        {options.map(opt => (
          <option key={opt.value} value={opt.value}>{opt.label}</option>
        ))}
      </select>
      {error && <div id={errorId} className="helper-text" style={{ color: '#b00020' }}>{error}</div>}
      {helperText && !error && <div id={helperId} className="helper-text">{helperText}</div>}
    </div>
  )
})
Select.displayName = 'Select'

export const Badge = ({ children, variant = 'neutral', className = '', ...props }) => {
  const variants = {
    success: 'badge badge-success',
    warning: 'badge badge-warning',
    error: 'badge badge-error',
    neutral: 'badge badge-neutral',
    active: 'badge badge-active',
    inactive: 'badge badge-inactive',
  }
  return <span className={`${variants[variant]} ${className}`} {...props}>{children}</span>
}

export const EmptyState = ({ icon: Icon, title, description, action, className = '' }) => (
  <div className={`empty-state ${className}`}>
    <Icon style={{ width: 64, height: 64, color: 'var(--color-border)' }} />
    <h3 className="empty-state-title">{title}</h3>
    {description && <p className="empty-state-description">{description}</p>}
    {action && <div style={{ marginTop: 16 }}>{action}</div>}
  </div>
)

export const Skeleton = ({ className = '', style = {}, ...props }) => (
  <div className={`skeleton ${className}`} style={{ ...style, ...props.style }} {...props} />
)

export const Spinner = ({ size = 24, className = '' }) => (
  <div className={`spinner ${className}`} style={{ width: size, height: size }} />
)

export const Label = ({ children, required, className = '', ...props }) => (
  <label className={`label ${className}`} {...props}>
    {children}
    {required && <span style={{ color: '#b00020', marginLeft: 4 }}>*</span>}
  </label>
)

export const Divider = ({ className = '', children, ...props }) => (
  <div className={className} style={{ display: 'flex', alignItems: 'center', gap: 16, ...props.style }} {...props}>
    <div style={{ flex: 1, height: 1, background: 'var(--color-border)' }} />
    {children && <span style={{ color: 'var(--color-text-muted)', fontSize: 12, textTransform: 'uppercase', letterSpacing: '0.05em' }}>{children}</span>}
    <div style={{ flex: 1, height: 1, background: 'var(--color-border)' }} />
  </div>
)

export const Tabs = ({ tabs, activeTab, onChange, className = '' }) => (
  <div className={`tabs ${className}`} role="tablist">
    {tabs.map(tab => (
      <button
        key={tab.id}
        role="tab"
        aria-selected={activeTab === tab.id}
        aria-controls={`${tab.id}-panel`}
        id={`${tab.id}-tab`}
        className={`tab ${activeTab === tab.id ? 'active' : ''}`}
        onClick={() => onChange(tab.id)}
        disabled={tab.disabled}
      >
        {tab.icon && <span style={{ display: 'inline-flex', marginRight: 8 }}>{tab.icon}</span>}
        {tab.label}
        {tab.badge && <Badge variant="neutral" style={{ marginLeft: 8, fontSize: 10 }}>{tab.badge}</Badge>}
      </button>
    ))}
  </div>
)

export const TabPanel = ({ id, activeTab, children, className = '' }) => (
  activeTab === id ? (
    <div role="tabpanel" id={`${id}-panel`} aria-labelledby={`${id}-tab`} className={className}>
      {children}
    </div>
  ) : null
)

export const Alert = ({ title, description, variant = 'info', className = '', onClose }) => {
  const variants = {
    info: { bg: 'var(--color-bg-secondary)', border: 'var(--color-border)', icon: Info, color: 'var(--color-text-primary)' },
    success: { bg: '#f0fdf4', border: '#dcfce7', icon: CheckCircle, color: '#166534' },
    warning: { bg: '#fffbeb', border: '#fef3c7', icon: AlertTriangle, color: '#854d0e' },
    error: { bg: '#fef2f2', border: '#fecaca', icon: AlertCircle, color: '#991b1b' },
  }
  const config = variants[variant]
  const Icon = config.icon

  return (
    <div
      className={`card ${className}`}
      style={{ 
        background: config.bg, 
        borderColor: config.border,
        display: 'flex', 
        alignItems: 'flex-start', 
        gap: 12,
        padding: 16,
      }}
      role="alert"
    >
      <Icon style={{ width: 20, height: 20, color: config.color, flexShrink: 0, marginTop: 2 }} />
      <div style={{ flex: 1, minWidth: 0 }}>
        {title && <div style={{ fontWeight: 600, color: config.color, marginBottom: 4 }}>{title}</div>}
        {description && <div style={{ color: config.color, fontSize: 14, lineHeight: 1.5 }}>{description}</div>}
      </div>
      {onClose && (
        <button onClick={onClose} className="btn btn-ghost btn-sm" style={{ padding: 4 }}>
          <X style={{ width: 16, height: 16 }} />
        </button>
      )}
    </div>
  )
}

export const CopyButton = ({ value, onCopy, children, className = '' }) => {
  const [copied, setCopied] = useState(false)
  
  const handleCopy = async () => {
    await navigator.clipboard.writeText(value)
    setCopied(true)
    onCopy?.()
    setTimeout(() => setCopied(false), 2000)
  }

  return (
    <button 
      className={`btn btn-ghost btn-sm ${className}`}
      onClick={handleCopy}
      aria-label={copied ? 'Copied!' : 'Copy to clipboard'}
    >
      {copied ? <Check style={{ width: 16, height: 16, color: '#166534' }} /> : <Copy style={{ width: 16, height: 16 }} />}
      {children && <span style={{ marginLeft: 6 }}>{children}</span>}
    </button>
  )
}

import { useState } from 'react'