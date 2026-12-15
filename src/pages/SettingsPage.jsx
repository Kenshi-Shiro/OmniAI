import { useState } from 'react'
import { Card, Input, Select, Alert, Button } from '../components/UI'

export function SettingsPage({ settings, onSettingsChange }) {
  const [form, setForm] = useState(settings)
  const [loading, setLoading] = useState(false)

  const handleChange = (e) => {
    const { name, value, type, checked } = e.target
    setForm(prev => ({
      ...prev,
      [name]: type === 'checkbox' ? checked : type === 'number' ? parseInt(value) : type === 'select' ? value : value,
    }))
  }

  const handleSubmit = async (e) => {
    e.preventDefault()
    setLoading(true)
    try {
      await new Promise(r => setTimeout(r, 500)) // simulate async
      onSettingsChange?.(form)
    } finally {
      setLoading(false)
    }
  }

  const defaultFields = {
    gatewayPort: settings?.gatewayPort || 3000,
    gatewayHost: settings?.gatewayHost || '0.0.0.0',
    enableCors: settings?.enableCors !== false,
    corsOrigin: settings?.corsOrigin || '*',
    requestTimeout: settings?.requestTimeout || 60000,
    maxRequestSize: settings?.maxRequestSize || '50mb',
    requireApiKey: settings?.requireApiKey !== false,
    apiKeyHeader: settings?.apiKeyHeader || 'Authorization',
    enableIpWhitelist: settings?.enableIpWhitelist || false,
    logLevel: settings?.logLevel || 'info',
    logRequests: settings?.logRequests !== false,
    logResponses: settings?.logResponses || false,
  }

  return (
    <div className="page">
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 24, flexWrap: 'wrap', gap: 12 }}>
        <h1 style={{ fontSize: 28, fontWeight: 700, letterSpacing: '-0.02em' }}>Settings</h1>
      </div>

      <Card style={{ marginBottom: 24 }}>
        <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 16, maxWidth: 600 }}>
          <Input
            name="gatewayPort"
            label="Gateway Port"
            type="number"
            value={form.gatewayPort || 3000}
            onChange={handleChange}
            min="1024"
            max="65535"
          />
          <Input
            name="gatewayHost"
            label="Gateway Host"
            value={form.gatewayHost || '0.0.0.0'}
            onChange={handleChange}
            placeholder="0.0.0.0"
          />
          <div style={{ display: 'flex', gap: 24, marginTop: 16, flexWrap: 'wrap' }}>
            <Select
              name="logLevel"
              label="Log Level"
              value={form.logLevel || 'info'}
              onChange={handleChange}
              options={[
                { value: 'debug', label: 'Debug' },
                { value: 'info', label: 'Info' },
                { value: 'warn', label: 'Warning' },
                { value: 'error', label: 'Error' },
              ]}
            />
          </div>
        </form>
      </Card>

      <Card style={{ marginBottom: 24 }}>
        <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 16, maxWidth: 600 }}>
          <Input
            name="requireApiKey"
            label="Require API Key"
            type="checkbox"
            checked={form.requireApiKey !== false}
            onChange={handleChange}
          />
          <Input
            name="enableCors"
            label="Enable CORS"
            type="checkbox"
            checked={form.enableCors !== false}
            onChange={handleChange}
          />
          <Input
            name="corsOrigin"
            label="CORS Allowed Origins"
            value={form.corsOrigin || '*'}
            onChange={handleChange}
            placeholder="*"
            helperText="Comma-separated list, or * for all origins"
          />
          <Select
            name="logRequests"
            label="Log Requests"
            value={form.logRequests !== false}
            onChange={handleChange}
            options={[
              { value: true, label: 'Yes' },
              { value: false, label: 'No' },
            ]}
          />
          <Select
            name="logResponses"
            label="Log Responses"
            value={form.logResponses !== false}
            onChange={handleChange}
            options={[
              { value: true, label: 'Yes' },
              { value: false, label: 'No' },
            ]}
          />
        </form>
      </Card>

      <Card>
        <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 16, maxWidth: 600 }}>
          <Input
            name="enableIpWhitelist"
            label="IP Whitelist"
            type="checkbox"
            checked={form.enableIpWhitelist !== false}
            onChange={handleChange}
          />
          <p style={{ color: 'var(--color-text-secondary)', marginTop: 12, fontSize: 13 }}>
            Restrict the gateway to only accept requests from specific IP addresses or CIDR ranges.
          </p>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginTop: 8 }}>
            <Button variant="ghost" onClick={() => window.open('/docs#rate-limiting', '_blank')}>Rate Limiting Docs</Button>
            <Button variant="ghost" onClick={() => window.open('/security', '_blank')}>Security Docs</Button>
          </div>
        </form>
      </Card>

      {loading && (
        <div style={{ textAlign: 'center', padding: 32, color: 'var(--color-text-secondary)' }}>
          <Spinner size={32} />
          <div style={{ marginTop: 12 }}>Saving settings...</div>
        </div>
      )}
    </div>
  )
}