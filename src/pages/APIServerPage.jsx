import { useState, useMemo } from 'react'
import { 
  Zap, Server, ToggleLeft, ToggleRight, Copy, Check, 
  ExternalLink, Settings, Terminal, Globe, Shield, 
  RefreshCw, Play, Pause, Square
} from 'lucide-react'
import { Card, Button, Badge, Input, Select, Alert, Tabs, TabPanel } from '../components/UI'

export function APIServerPage({ settings, onSettingsChange }) {
  const [serverRunning, setServerRunning] = useState(true)
  const [activeTab, setActiveTab] = useState('overview')
  const [config, setConfig] = useState({
    port: settings?.gatewayPort || 3000,
    host: settings?.gatewayHost || '0.0.0.0',
    enableCors: settings?.enableCors !== false,
    corsOrigin: settings?.corsOrigin || '*',
    requestTimeout: settings?.requestTimeout || 60000,
    maxRequestSize: settings?.maxRequestSize || '50mb',
    requireApiKey: settings?.requireApiKey !== false,
    apiKeyHeader: settings?.apiKeyHeader || 'Authorization',
    enableIpWhitelist: settings?.enableIpWhitelist || false,
    allowedIps: settings?.allowedIps || [],
    logLevel: settings?.logLevel || 'info',
    logRequests: settings?.logRequests !== false,
    logResponses: settings?.logResponses || false,
  })
  const [logs, setLogs] = useState(initialLogs)
  const [logFilter, setLogFilter] = useState('all')
  const [copied, setCopied] = useState(null)

  const endpoints = useMemo(() => [
    { method: 'POST', path: '/v1/chat/completions', description: 'Chat completions (OpenAI compatible)' },
    { method: 'POST', path: '/v1/completions', description: 'Text completions (OpenAI compatible)' },
    { method: 'POST', path: '/v1/embeddings', description: 'Generate embeddings' },
    { method: 'GET', path: '/v1/models', description: 'List available models' },
    { method: 'GET', path: '/v1/providers', description: 'List configured providers' },
    { method: 'GET', path: '/health', description: 'Health check endpoint' },
    { method: 'GET', path: '/metrics', description: 'Prometheus metrics' },
  ], [])

  const handleConfigChange = (key, value) => {
    setConfig(prev => ({ ...prev, [key]: value }))
    onSettingsChange?.({ [key]: value })
  }

  const handleIpChange = (ips) => {
    setConfig(prev => ({ ...prev, allowedIps: ips }))
    onSettingsChange?.({ allowedIps: ips })
  }

  const copyToClipboard = (text, key) => {
    navigator.clipboard.writeText(text)
    setCopied(key)
    setTimeout(() => setCopied(null), 2000)
  }

  const toggleServer = () => {
    setServerRunning(!serverRunning)
    // In real app, start/stop server
  }

  const clearLogs = () => {
    setLogs([])
  }

  const exportConfig = () => {
    const blob = new Blob([JSON.stringify(config, null, 2)], { type: 'application/json' })
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = 'omni-gateway-config.json'
    a.click()
    URL.revokeObjectURL(url)
  }

  const baseUrl = `http://${config.host === '0.0.0.0' ? 'localhost' : config.host}:${config.port}`

  return (
    <div className="page">
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 24, flexWrap: 'wrap', gap: 12 }}>
        <div>
          <h1 style={{ fontSize: 28, fontWeight: 700, letterSpacing: '-0.02em' }}>API Server</h1>
          <p style={{ color: 'var(--color-text-secondary)', marginTop: 4 }}>Configure and manage the OmniAI gateway server.</p>
        </div>
        <div style={{ display: 'flex', gap: 8 }}>
          <Button variant="secondary" onClick={exportConfig} icon={<Settings />}>Export Config</Button>
          <Button variant={serverRunning ? 'secondary' : 'primary'} onClick={toggleServer} icon={serverRunning ? <Pause /> : <Play />}>
            {serverRunning ? 'Stop Server' : 'Start Server'}
          </Button>
        </div>
      </div>

      <Tabs tabs={[
        { id: 'overview', label: 'Overview', icon: <Zap /> },
        { id: 'config', label: 'Configuration', icon: <Settings /> },
        { id: 'endpoints', label: 'Endpoints', icon: <Globe /> },
        { id: 'security', label: 'Security', icon: <Shield /> },
        { id: 'logs', label: 'Live Logs', icon: <Terminal /> },
      ]} activeTab={activeTab} onChange={setActiveTab} />

      <TabPanel id="overview" activeTab={activeTab}>
        <div className="grid-4" style={{ marginBottom: 24 }}>
          <StatCardSimple label="Server Status" value={serverRunning ? 'Running' : 'Stopped'} icon={serverRunning ? <CheckCircle style={{ color: '#166534' }} /> : <Square style={{ color: '#991b1b' }} />} />
          <StatCardSimple label="Port" value={config.port} icon={<Settings />} />
          <StatCardSimple label="Host" value={config.host} icon={<Globe />} />
          <StatCardSimple label="Uptime" value="2h 34m" icon={<RefreshCw />} />
        </div>

        <div className="grid-2" style={{ marginBottom: 24 }}>
          <Card>
            <div className="card-header">
              <h3 className="card-title">Server URL</h3>
            </div>
            <div style={{ display: 'flex', gap: 12, alignItems: 'center', flexWrap: 'wrap' }}>
              <code style={{ background: 'var(--color-bg-secondary)', padding: '8px 12px', borderRadius: 'var(--radius-md)', fontSize: 14, flex: 1, minWidth: 200 }}>{baseUrl}</code>
              <Button variant="secondary" onClick={() => copyToClipboard(baseUrl, 'url')} icon={copied === 'url' ? <Check style={{ width: 16, height: 16 }} /> : <Copy />} aria-label="Copy URL">
                {copied === 'url' ? 'Copied!' : 'Copy'}
              </Button>
              <Button variant="ghost" onClick={() => window.open(baseUrl, '_blank')} icon={<ExternalLink />}>Open</Button>
            </div>
            <p style={{ color: 'var(--color-text-secondary)', fontSize: 13, marginTop: 8 }}>Use this base URL for all API requests. Add your API key as <code>Authorization: Bearer &lt;key&gt;</code> header.</p>
          </Card>

          <Card>
            <div className="card-header">
              <h3 className="card-title">Quick Test</h3>
            </div>
            <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
              <Button variant="primary" icon={<Play />}>Test Chat Completion</Button>
              <Button variant="secondary" icon={<Database />}><ExternalLink /> View Models</Button>
              <Button variant="ghost" icon={<Terminal />}>View Metrics</Button>
            </div>
            <pre style={{ marginTop: 16, padding: 16, background: 'var(--color-bg-secondary)', borderRadius: 'var(--radius-md)', fontSize: 12, overflow: 'auto' }}>{`curl -X POST ${baseUrl}/v1/chat/completions \\
  -H "Content-Type: application/json" \\
  -H "Authorization: Bearer sk-omni-..." \\
  -d '{
    "model": "gpt-4o-mini",
    "messages": [{"role": "user", "content": "Hello!"}]
  }'`}</pre>
          </Card>
        </div>

        <Card>
          <div className="card-header">
            <h3 className="card-title">Connected Providers</h3>
          </div>
          <p style={{ color: 'var(--color-text-secondary)', marginBottom: 16 }}>The gateway routes requests through these providers based on your routing configuration.</p>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(200px, 1fr))', gap: 12 }}>
            {[
              { name: 'OpenAI', status: 'healthy', models: 4 },
              { name: 'Anthropic', status: 'healthy', models: 3 },
              { name: 'Google', status: 'degraded', models: 3 },
              { name: 'Groq', status: 'healthy', models: 3 },
              { name: 'Ollama', status: 'healthy', models: 4 },
            ].map(p => (
              <div key={p.name} style={{ padding: 16, background: 'var(--color-bg-secondary)', borderRadius: 'var(--radius-md)', border: '1px solid var(--color-border)' }}>
                <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 8 }}>
                  <span style={{ fontWeight: 600 }}>{p.name}</span>
                  <Badge variant={p.status === 'healthy' ? 'success' : 'warning'} style={{ fontSize: 10 }}>{p.status}</Badge>
                </div>
                <div style={{ fontSize: 13, color: 'var(--color-text-secondary)' }}>{p.models} models available</div>
              </div>
            ))}
          </div>
        </Card>
      </TabPanel>

      <TabPanel id="config" activeTab={activeTab}>
        <Card>
          <div className="card-header">
            <h3 className="card-title">Network Settings</h3>
          </div>
          <div className="grid-2">
            <Input label="Port" type="number" min="1" max="65535" value={config.port} onChange={e => handleConfigChange('port', parseInt(e.target.value))} />
            <Input label="Host" value={config.host} onChange={e => handleConfigChange('host', e.target.value)} placeholder="0.0.0.0" />
          </div>
          <div className="grid-2" style={{ marginTop: 16 }}>
            <Input label="Request Timeout (ms)" type="number" min="1000" value={config.requestTimeout} onChange={e => handleConfigChange('requestTimeout', parseInt(e.target.value))} />
            <Input label="Max Request Size" value={config.maxRequestSize} onChange={e => handleConfigChange('maxRequestSize', e.target.value)} placeholder="50mb" />
          </div>
        </Card>

        <Card style={{ marginTop: 16 }}>
          <div className="card-header">
            <h3 className="card-title">CORS Settings</h3>
          </div>
          <label style={{ display: 'flex', alignItems: 'center', gap: 12, cursor: 'pointer', marginBottom: 16 }}>
            <input type="checkbox" checked={config.enableCors} onChange={e => handleConfigChange('enableCors', e.target.checked)} style={{ width: 20, height: 20, accentColor: 'var(--color-button-primary)' }} />
            <span>Enable CORS</span>
          </label>
          <Input label="Allowed Origins" value={config.corsOrigin} onChange={e => handleConfigChange('corsOrigin', e.target.value)} placeholder="*" helperText="Comma-separated origins, or * for all" />
        </Card>

        <Card style={{ marginTop: 16 }}>
          <div className="card-header">
            <h3 className="card-title">Logging</h3>
          </div>
          <div className="grid-2">
            <Select label="Log Level" value={config.logLevel} onChange={e => handleConfigChange('logLevel', e.target.value)} options={[
              { value: 'debug', label: 'Debug' },
              { value: 'info', label: 'Info' },
              { value: 'warn', label: 'Warning' },
              { value: 'error', label: 'Error' },
            ]} />
          </div>
          <div style={{ display: 'flex', gap: 24, marginTop: 16, flexWrap: 'wrap' }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, cursor: 'pointer' }}>
              <input type="checkbox" checked={config.logRequests} onChange={e => handleConfigChange('logRequests', e.target.checked)} style={{ width: 18, height: 18, accentColor: 'var(--color-button-primary)' }} />
              <span>Log Requests</span>
            </label>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, cursor: 'pointer' }}>
              <input type="checkbox" checked={config.logResponses} onChange={e => handleConfigChange('logResponses', e.target.checked)} style={{ width: 18, height: 18, accentColor: 'var(--color-button-primary)' }} />
              <span>Log Responses</span>
            </label>
          </div>
        </Card>
      </TabPanel>

      <TabPanel id="endpoints" activeTab={activeTab}>
        <Card>
          <div className="card-header">
            <h3 className="card-title">Available Endpoints</h3>
            <p className="card-subtitle">All endpoints are prefixed with the base URL</p>
          </div>
          <div style={{ overflowX: 'auto' }}>
            <table className="table">
              <thead>
                <tr>
                  <th style={{ width: 100 }}>Method</th>
                  <th>Path</th>
                  <th>Description</th>
                </tr>
              </thead>
              <tbody>
                {endpoints.map((ep, i) => (
                  <tr key={i}>
                    <td><Badge variant={ep.method === 'GET' ? 'success' : 'neutral'}>{ep.method}</Badge></td>
                    <td><code>{ep.path}</code></td>
                    <td>{ep.description}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>

        <Card style={{ marginTop: 16 }}>
          <div className="card-header">
            <h3 className="card-title">OpenAPI Specification</h3>
          </div>
          <div style={{ display: 'flex', gap: 12, flexWrap: 'wrap' }}>
            <Button variant="secondary" icon={<Download />}>Download OpenAPI JSON</Button>
            <Button variant="ghost" icon={<ExternalLink />}>View Swagger UI</Button>
          </div>
          <p style={{ color: 'var(--color-text-secondary)', marginTop: 12, fontSize: 13 }}>
            The OpenAPI spec is auto-generated from your provider configurations and routing rules.
          </p>
        </Card>
      </TabPanel>

      <TabPanel id="security" activeTab={activeTab}>
        <Card>
          <div className="card-header">
            <h3 className="card-title">Authentication</h3>
          </div>
          <label style={{ display: 'flex', alignItems: 'center', gap: 12, cursor: 'pointer', marginBottom: 16 }}>
            <input type="checkbox" checked={config.requireApiKey} onChange={e => handleConfigChange('requireApiKey', e.target.checked)} style={{ width: 20, height: 20, accentColor: 'var(--color-button-primary)' }} />
            <span>Require API Key for all requests</span>
          </label>
          <Input label="API Key Header" value={config.apiKeyHeader} onChange={e => handleConfigChange('apiKeyHeader', e.target.value)} placeholder="Authorization" helperText="Header name for API key (e.g., Authorization, X-API-Key)" />
        </Card>

        <Card style={{ marginTop: 16 }}>
          <div className="card-header">
            <h3 className="card-title">IP Whitelist</h3>
            <p className="card-subtitle">Restrict access to specific IP addresses or CIDR ranges</p>
          </div>
          <label style={{ display: 'flex', alignItems: 'center', gap: 12, cursor: 'pointer', marginBottom: 16 }}>
            <input type="checkbox" checked={config.enableIpWhitelist} onChange={e => handleConfigChange('enableIpWhitelist', e.target.checked)} style={{ width: 20, height: 20, accentColor: 'var(--color-button-primary)' }} />
            <span>Enable IP Whitelist</span>
          </label>
          <IPWhitelistEditor ips={config.allowedIps} onChange={handleIpChange} />
        </Card>

        <Card style={{ marginTop: 16 }}>
          <div className="card-header">
            <h3 className="card-title">Rate Limiting</h3>
          </div>
          <p style={{ color: 'var(--color-text-secondary)', marginBottom: 16 }}>Configure default rate limits in Settings → Rate Limiting</p>
          <Alert variant="info" title="Rate Limiting" description="Rate limits are enforced per API key. Configure default limits and per-key overrides in the Settings page." />
        </Card>
      </TabPanel>

      <TabPanel id="logs" activeTab={activeTab}>
        <Card>
          <div className="card-header">
            <h3 className="card-title">Live Server Logs</h3>
            <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
              <Select value={logFilter} onChange={e => setLogFilter(e.target.value)} options={[
                { value: 'all', label: 'All' },
                { value: 'info', label: 'Info' },
                { value: 'warn', label: 'Warning' },
                { value: 'error', label: 'Error' },
                { value: 'request', label: 'Requests' },
              ]} style={{ minWidth: 140 }} />
              <Button variant="ghost" onClick={clearLogs} icon={<Trash2 />} size="sm">Clear</Button>
            </div>
          </div>
          <div style={{ height: 400, overflow: 'auto', background: '#0d0d0d', borderRadius: 'var(--radius-md)', fontFamily: 'monospace', fontSize: 12, padding: 16 }}>
            {logs.filter(l => logFilter === 'all' || l.level === logFilter || (logFilter === 'request' && l.type === 'request')).map((log, i) => (
              <LogLine key={i} log={log} />
            ))}
          </div>
        </Card>
      </TabPanel>
    </div>
  )
}

function StatCardSimple({ label, value, icon }) {
  return (
    <div className="card" style={{ padding: 20, textAlign: 'center' }}>
      <div style={{ display: 'flex', justifyContent: 'center', marginBottom: 8 }}>{icon}</div>
      <div style={{ fontSize: 24, fontWeight: 700, color: 'var(--color-text-primary)' }}>{value}</div>
      <div style={{ fontSize: 12, color: 'var(--color-text-secondary)', marginTop: 4 }}>{label}</div>
    </div>
  )
}

function IPWhitelistEditor({ ips, onChange }) {
  const [newIp, setNewIp] = useState('')
  const [editingIndex, setEditingIndex] = useState(-1)
  const [editValue, setEditValue] = useState('')

  const addIp = () => {
    if (newIp.trim() && !ips.includes(newIp.trim())) {
      onChange([...ips, newIp.trim()])
      setNewIp('')
    }
  }

  const removeIp = (index) => {
    onChange(ips.filter((_, i) => i !== index))
  }

  const saveEdit = (index) => {
    const newIps = [...ips]
    newIps[index] = editValue.trim()
    onChange(newIps)
    setEditingIndex(-1)
    setEditValue('')
  }

  return (
    <div>
      {ips.map((ip, index) => (
        <div key={index} style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 8 }}>
          {editingIndex === index ? (
            <>
              <input
                type="text"
                value={editValue}
                onChange={e => setEditValue(e.target.value)}
                onKeyDown={e => e.key === 'Enter' && saveEdit(index)}
                onBlur={() => saveEdit(index)}
                autoFocus
                className="input"
                style={{ flex: 1 }}
              />
              <button className="btn btn-ghost btn-sm" onClick={() => setEditingIndex(-1)}><X style={{ width: 16, height: 16 }} /></button>
            </>
          ) : (
            <>
              <code style={{ flex: 1, background: 'var(--color-bg-secondary)', padding: '6px 10px', borderRadius: 'var(--radius-sm)', fontSize: 13 }}>{ip}</code>
              <button className="btn btn-ghost btn-sm" onClick={() => { setEditingIndex(index); setEditValue(ip) }}><Edit style={{ width: 16, height: 16 }} /></button>
              <button className="btn btn-ghost btn-sm" onClick={() => removeIp(index)}><Trash2 style={{ width: 16, height: 16 }} /></button>
            </>
          )}
        </div>
      ))}
      <div style={{ display: 'flex', gap: 8 }}>
        <input
          type="text"
          value={newIp}
          onChange={e => setNewIp(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && addIp()}
          placeholder="Add IP or CIDR (e.g., 192.168.1.0/24)"
          className="input"
          style={{ flex: 1 }}
        />
        <Button variant="primary" onClick={addIp} icon={<Plus />} size="sm">Add</Button>
      </div>
      {ips.length === 0 && <p style={{ color: 'var(--color-text-muted)', fontSize: 13, marginTop: 8 }}>No IPs configured. All IPs allowed.</p>}
    </div>
  )
}

function LogLine({ log }) {
  const levelColors = {
    info: '#6b7280',
    warn: '#d97706',
    error: '#dc2626',
    debug: '#3b82f6',
  }
  return (
    <div style={{ display: 'flex', gap: 12, lineHeight: 1.6, borderBottom: '1px solid #1f1f1f', paddingBottom: 4 }}>
      <span style={{ color: '#6b7280', whiteSpace: 'nowrap' }}>{log.time}</span>
      <span style={{ color: levelColors[log.level] || levelColors.info, textTransform: 'uppercase', fontWeight: 500, width: 60 }}>{log.level}</span>
      <span style={{ color: '#e5e5e5', flex: 1 }}>{log.message}</span>
    </div>
  )
}

const initialLogs = [
  { time: '10:23:45', level: 'info', message: 'Gateway server started on port 3000', type: 'system' },
  { time: '10:23:46', level: 'info', message: 'Loaded 5 providers, 17 models', type: 'system' },
  { time: '10:23:47', level: 'info', message: 'Health check: OpenAI - healthy (42ms)', type: 'health' },
  { time: '10:23:47', level: 'info', message: 'Health check: Anthropic - healthy (38ms)', type: 'health' },
  { time: '10:23:48', level: 'info', message: 'Health check: Google - degraded (550ms)', type: 'health' },
  { time: '10:23:48', level: 'info', message: 'Health check: Groq - healthy (180ms)', type: 'health' },
  { time: '10:23:49', level: 'info', message: 'Health check: Ollama - healthy (1200ms)', type: 'health' },
  { time: '10:24:12', level: 'info', message: 'POST /v1/chat/completions - 200 - 245ms - gpt-4o-mini', type: 'request' },
  { time: '10:24:15', level: 'info', message: 'POST /v1/chat/completions - 200 - 189ms - claude-3-5-sonnet', type: 'request' },
  { time: '10:24:18', level: 'warn', message: 'Rate limit approaching for key sk-omni-dev-...', type: 'request' },
  { time: '10:24:22', level: 'info', message: 'GET /v1/models - 200 - 12ms', type: 'request' },
  { time: '10:25:01', level: 'info', message: 'POST /v1/chat/completions - 200 - 412ms - gemini-1.5-pro', type: 'request' },
]

import { useState } from 'react'
import { CheckCircle, Square, Settings, Globe, RefreshCw, Download, ExternalLink, Terminal, Shield, Trash2, Edit, X, Copy, Plus } from 'lucide-react'