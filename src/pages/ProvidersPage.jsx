import { useState, useMemo } from 'react'
import { 
  Plus, Edit, Trash2, CheckCircle, AlertCircle, WifiOff, 
  RefreshCw, ExternalLink, Settings, Eye, Copy, 
  Server, Database, Zap, Globe, Cpu, Cloud,
  Search, Filter, MoreHorizontal
} from 'lucide-react'
import { Card, Button, Badge, Input, Select, Modal, EmptyState, Alert } from '../components/UI'
import { DataTable } from '../components/DataTable'

const PROVIDER_TYPES = [
  { value: 'openai', label: 'OpenAI', icon: Server },
  { value: 'anthropic', label: 'Anthropic', icon: Database },
  { value: 'google', label: 'Google AI', icon: Globe },
  { value: 'groq', label: 'Groq', icon: Zap },
  { value: 'ollama', label: 'Ollama (Local)', icon: Cpu },
  { value: 'azure', label: 'Azure OpenAI', icon: Cloud },
  { value: 'custom', label: 'Custom/OpenAI Compatible', icon: Settings },
]

const PROVIDER_ICONS = {
  openai: Server,
  anthropic: Database,
  google: Globe,
  groq: Zap,
  ollama: Cpu,
  azure: Cloud,
  custom: Settings,
}

export function ProvidersPage({ providers, onProvidersChange }) {
  const [modalOpen, setModalOpen] = useState(false)
  const [editingProvider, setEditingProvider] = useState(null)
  const [deleteConfirm, setDeleteConfirm] = useState(null)
  const [searchQuery, setSearchQuery] = useState('')
  const [statusFilter, setStatusFilter] = useState('all')
  const [typeFilter, setTypeFilter] = useState('all')
  const [formData, setFormData] = useState(initialFormData)
  const [formErrors, setFormErrors] = useState({})
  const [testing, setTesting] = useState(null)

  const filteredProviders = useMemo(() => {
    return providers
      .filter(p => {
        if (searchQuery && !p.name.toLowerCase().includes(searchQuery.toLowerCase()) && 
            !p.type.toLowerCase().includes(searchQuery.toLowerCase())) return false
        if (statusFilter !== 'all' && p.status !== statusFilter) return false
        if (typeFilter !== 'all' && p.type !== typeFilter) return false
        return true
      })
      .sort((a, b) => a.priority - b.priority)
  }, [providers, searchQuery, statusFilter, typeFilter])

  const columns = useMemo(() => [
    { key: 'name', header: 'Provider', render: (_, row) => renderProviderName(row) },
    { key: 'type', header: 'Type', render: (val) => renderProviderType(val) },
    { key: 'status', header: 'Status', render: (val) => renderStatus(val) },
    { key: 'models', header: 'Models', render: (_, row) => row.models?.length || 0 },
    { key: 'stats.requests', header: 'Requests', render: (_, row) => (row.stats?.requests || 0).toLocaleString() },
    { key: 'stats.tokens', header: 'Tokens', render: (_, row) => formatTokens(row.stats?.tokens) },
    { key: 'stats.avgLatency', header: 'Avg Latency', render: (_, row) => (row.stats?.avgLatency || 0) + 'ms' },
    { key: 'priority', header: 'Priority' },
  ], [])

  const handleSubmit = async (e) => {
    e.preventDefault()
    const errors = validateForm(formData)
    if (Object.keys(errors).length > 0) {
      setFormErrors(errors)
      return
    }
    setFormErrors({})

    if (editingProvider) {
      const updated = { ...editingProvider, ...formData, updatedAt: Date.now() }
      // In real app, call API
      onProvidersChange?.()
    } else {
      // In real app, call API to add
      onProvidersChange?.()
    }
    closeModal()
  }

  const validateForm = (data) => {
    const errors = {}
    if (!data.name.trim()) errors.name = 'Name is required'
    if (!data.type) errors.type = 'Type is required'
    if (!data.baseUrl.trim()) errors.baseUrl = 'Base URL is required'
    else if (!data.baseUrl.startsWith('http')) errors.baseUrl = 'Must be a valid URL'
    if (data.type !== 'ollama' && !data.apiKey.trim()) errors.apiKey = 'API Key is required'
    return errors
  }

  const openAddModal = () => {
    setEditingProvider(null)
    setFormData(initialFormData)
    setFormErrors({})
    setModalOpen(true)
  }

  const openEditModal = (provider) => {
    setEditingProvider(provider)
    setFormData({
      name: provider.name,
      type: provider.type,
      baseUrl: provider.baseUrl,
      apiKey: provider.apiKey,
      enabled: provider.enabled,
      priority: provider.priority,
      weight: provider.weight,
      timeout: provider.timeout,
      maxRetries: provider.maxRetries,
    })
    setFormErrors({})
    setModalOpen(true)
  }

  const closeModal = () => {
    setModalOpen(false)
    setEditingProvider(null)
    setFormData(initialFormData)
    setFormErrors({})
  }

  const handleDelete = (provider) => {
    setDeleteConfirm(provider)
  }

  const confirmDelete = () => {
    if (deleteConfirm) {
      // In real app, call API
      onProvidersChange?.()
      setDeleteConfirm(null)
    }
  }

  const handleTest = async (provider) => {
    setTesting(provider.id)
    // Simulate test
    await new Promise(r => setTimeout(r, 2000))
    setTesting(null)
    onProvidersChange?.()
  }

  const toggleEnabled = (provider) => {
    // In real app, call API
    onProvidersChange?.()
  }

  return (
    <div className="page">
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 24, flexWrap: 'wrap', gap: 12 }}>
        <div>
          <h1 style={{ fontSize: 28, fontWeight: 700, letterSpacing: '-0.02em' }}>Providers</h1>
          <p style={{ color: 'var(--color-text-secondary)', marginTop: 4 }}>Manage AI providers and their configurations.</p>
        </div>
        <Button variant="primary" onClick={openAddModal} icon={<Plus />}>
          Add Provider
        </Button>
      </div>

      <Card style={{ marginBottom: 16 }}>
        <div style={{ display: 'flex', gap: 12, flexWrap: 'wrap' }}>
          <div style={{ flex: 1, minWidth: 200 }}>
            <Input
              placeholder="Search providers..."
              value={searchQuery}
              onChange={e => setSearchQuery(e.target.value)}
              icon={<Search />}
            />
          </div>
          <Select
            value={statusFilter}
            onChange={e => setStatusFilter(e.target.value)}
            options={[
              { value: 'all', label: 'All Status' },
              { value: 'healthy', label: 'Healthy' },
              { value: 'degraded', label: 'Degraded' },
              { value: 'offline', label: 'Offline' },
              { value: 'unknown', label: 'Unknown' },
            ]}
            style={{ minWidth: 160 }}
          />
          <Select
            value={typeFilter}
            onChange={e => setTypeFilter(e.target.value)}
            options={[
              { value: 'all', label: 'All Types' },
              ...PROVIDER_TYPES.map(t => ({ value: t.value, label: t.label })),
            ]}
            style={{ minWidth: 180 }}
          />
        </div>
      </Card>

      <Card>
        <DataTable
          columns={columns}
          data={filteredProviders}
          keyField="id"
          selectable
          rowActions={[
            { icon: <Eye />, title: 'View', onClick: (row) => openEditModal(row) },
            { icon: <Edit />, title: 'Edit', onClick: (row) => openEditModal(row) },
            { icon: <RefreshCw />, title: 'Test Connection', onClick: handleTest, disabled: (row) => testing === row.id },
            { icon: <Trash2 />, title: 'Delete', onClick: handleDelete, danger: true },
          ]}
          emptyMessage="No providers found"
        />
      </Card>

      <Modal isOpen={modalOpen} onClose={closeModal} title={editingProvider ? 'Edit Provider' : 'Add Provider'} size="lg">
        <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          <div className="grid-2">
            <Input
              label="Provider Name"
              value={formData.name}
              onChange={e => setFormData({...formData, name: e.target.value})}
              error={formErrors.name}
              placeholder="e.g., OpenAI Production"
            />
            <Select
              label="Provider Type"
              value={formData.type}
              onChange={e => setFormData({...formData, type: e.target.value})}
              error={formErrors.type}
              options={PROVIDER_TYPES.map(t => ({ value: t.value, label: t.label }))}
              placeholder="Select type"
            />
          </div>
          <Input
            label="Base URL"
            value={formData.baseUrl}
            onChange={e => setFormData({...formData, baseUrl: e.target.value})}
            error={formErrors.baseUrl}
            placeholder="https://api.openai.com/v1"
            helperText="The base URL for the provider's API"
          />
          <Input
            label="API Key"
            type="password"
            value={formData.apiKey}
            onChange={e => setFormData({...formData, apiKey: e.target.value})}
            error={formErrors.apiKey}
            placeholder="sk-..."
            helperText={formData.type === 'ollama' ? 'Not required for local Ollama' : 'Your API key (stored securely)'}
          />
          <div className="grid-2">
            <Input
              label="Priority"
              type="number"
              min="1"
              max="100"
              value={formData.priority}
              onChange={e => setFormData({...formData, priority: parseInt(e.target.value) || 1})}
              helperText="Lower = higher priority (1 = highest)"
            />
            <Input
              label="Weight"
              type="number"
              min="1"
              max="100"
              value={formData.weight}
              onChange={e => setFormData({...formData, weight: parseInt(e.target.value) || 100})}
              helperText="Load balancing weight"
            />
          </div>
          <div className="grid-2">
            <Input
              label="Timeout (ms)"
              type="number"
              min="1000"
              max="300000"
              value={formData.timeout}
              onChange={e => setFormData({...formData, timeout: parseInt(e.target.value) || 30000})}
            />
            <Input
              label="Max Retries"
              type="number"
              min="0"
              max="10"
              value={formData.maxRetries}
              onChange={e => setFormData({...formData, maxRetries: parseInt(e.target.value) || 3})}
            />
          </div>
          <label style={{ display: 'flex', alignItems: 'center', gap: 8, cursor: 'pointer' }}>
            <input
              type="checkbox"
              checked={formData.enabled}
              onChange={e => setFormData({...formData, enabled: e.target.checked})}
              style={{ width: 18, height: 18, accentColor: 'var(--color-button-primary)' }}
            />
            <span>Enabled</span>
          </label>
          <div className="modal-footer">
            <Button variant="secondary" type="button" onClick={closeModal}>Cancel</Button>
            <Button variant="primary" type="submit" loading={!!testing}>
              {editingProvider ? 'Save Changes' : 'Add Provider'}
            </Button>
          </div>
        </form>
      </Modal>

      {deleteConfirm && (
        <Modal isOpen={!!deleteConfirm} onClose={() => setDeleteConfirm(null)} title="Delete Provider" size="sm">
          <p style={{ color: 'var(--color-text-secondary)' }}>
            Are you sure you want to delete <strong>{deleteConfirm.name}</strong>? This action cannot be undone.
          </p>
          <div className="modal-footer">
            <Button variant="secondary" onClick={() => setDeleteConfirm(null)}>Cancel</Button>
            <Button variant="danger" onClick={confirmDelete}>Delete</Button>
          </div>
        </Modal>
      )}
    </div>
  )
}

const initialFormData = {
  name: '',
  type: '',
  baseUrl: '',
  apiKey: '',
  enabled: true,
  priority: 1,
  weight: 100,
  timeout: 30000,
  maxRetries: 3,
}

function renderProviderName(provider) {
  const Icon = PROVIDER_ICONS[provider.type] || Settings
  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
      <div style={{ width: 36, height: 36, borderRadius: 8, background: 'var(--color-bg-secondary)', display: 'flex', alignItems: 'center', justifyContent: 'center', border: '1px solid var(--color-border)' }}>
        <Icon style={{ width: 18, height: 18, color: 'var(--color-text-secondary)' }} />
      </div>
      <div>
        <div style={{ fontWeight: 500 }}>{provider.name}</div>
        <div style={{ fontSize: 11, color: 'var(--color-text-muted)' }}>{provider.baseUrl}</div>
      </div>
    </div>
  )
}

function renderProviderType(type) {
  const typeInfo = PROVIDER_TYPES.find(t => t.value === type)
  if (!typeInfo) return type
  const Icon = typeInfo.icon
  return (
    <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
      <Icon style={{ width: 14, height: 14, color: 'var(--color-text-secondary)' }} />
      {typeInfo.label}
    </span>
  )
}

function renderStatus(status) {
  const configs = {
    healthy: { label: 'Healthy', variant: 'success', icon: CheckCircle },
    degraded: { label: 'Degraded', variant: 'warning', icon: AlertCircle },
    offline: { label: 'Offline', variant: 'error', icon: WifiOff },
    testing: { label: 'Testing...', variant: 'neutral', icon: RefreshCw },
    unknown: { label: 'Unknown', variant: 'inactive', icon: WifiOff },
  }
  const config = configs[status] || configs.unknown
  const Icon = config.icon
  return (
    <Badge variant={config.variant}>
      <Icon style={{ width: 12, height: 12, marginRight: 4 }} />
      {config.label}
    </Badge>
  )
}

function formatTokens(tokens) {
  if (!tokens) return '0'
  if (tokens >= 1e9) return (tokens / 1e9).toFixed(1) + 'B'
  if (tokens >= 1e6) return (tokens / 1e6).toFixed(1) + 'M'
  if (tokens >= 1e3) return (tokens / 1e3).toFixed(1) + 'K'
  return tokens.toString()
}