import { useState, useMemo } from 'react'
import { 
  Search, Filter, Brain, Eye, Edit, Trash2, ToggleLeft, ToggleRight,
  CheckCircle, XCircle, Tag, ChevronDown, ChevronUp
} from 'lucide-react'
import { Card, Button, Badge, Input, Select, Modal, EmptyState } from '../components/UI'
import { DataTable } from '../components/DataTable'

const CAPABILITIES = ['chat', 'vision', 'function-calling', 'video', 'code', 'embedding', 'audio']

export function ModelsPage({ models, providers, onModelsChange }) {
  const [modalOpen, setModalOpen] = useState(false)
  const [editingModel, setEditingModel] = useState(null)
  const [deleteConfirm, setDeleteConfirm] = useState(null)
  const [searchQuery, setSearchQuery] = useState('')
  const [providerFilter, setProviderFilter] = useState('all')
  const [capabilityFilter, setCapabilityFilter] = useState('all')
  const [enabledFilter, setEnabledFilter] = useState('all')
  const [formData, setFormData] = useState(initialFormData)
  const [formErrors, setFormErrors] = useState({})

  const filteredModels = useMemo(() => {
    return models
      .filter(m => {
        if (searchQuery && !m.name.toLowerCase().includes(searchQuery.toLowerCase()) &&
            !m.id.toLowerCase().includes(searchQuery.toLowerCase())) return false
        if (providerFilter !== 'all' && m.providerId !== providerFilter) return false
        if (enabledFilter !== 'all' && m.enabled !== (enabledFilter === 'enabled')) return false
        if (capabilityFilter !== 'all' && !m.capabilities?.includes(capabilityFilter)) return false
        return true
      })
      .sort((a, b) => a.name.localeCompare(b.name))
  }, [models, searchQuery, providerFilter, capabilityFilter, enabledFilter])

  const providerOptions = useMemo(() => [
    { value: 'all', label: 'All Providers' },
    ...providers.map(p => ({ value: p.id, label: p.name })),
  ], [providers])

  const columns = useMemo(() => [
    { key: 'name', header: 'Model', render: (_, row) => renderModelName(row) },
    { key: 'providerId', header: 'Provider', render: (val) => providers.find(p => p.id === val)?.name || val },
    { key: 'contextLength', header: 'Context', render: (val) => formatNumber(val) },
    { key: 'maxOutput', header: 'Max Output', render: (val) => formatNumber(val) },
    { key: 'capabilities', header: 'Capabilities', render: (val) => renderCapabilities(val) },
    { key: 'inputCost', header: 'Input Cost', render: (val) => val > 0 ? `$${val}/1M` : 'Free' },
    { key: 'outputCost', header: 'Output Cost', render: (val) => val > 0 ? `$${val}/1M` : 'Free' },
    { key: 'enabled', header: 'Status', render: (val) => val ? (
      <Badge variant="active"><CheckCircle style={{ width: 12, height: 12, marginRight: 4 }} />Enabled</Badge>
    ) : (
      <Badge variant="inactive"><XCircle style={{ width: 12, height: 12, marginRight: 4 }} />Disabled</Badge>
    )},
  ], [providers])

  const handleSubmit = (e) => {
    e.preventDefault()
    const errors = validateForm(formData)
    if (Object.keys(errors).length > 0) {
      setFormErrors(errors)
      return
    }
    setFormErrors({})
    // In real app, call API
    onModelsChange?.()
    closeModal()
  }

  const validateForm = (data) => {
    const errors = {}
    if (!data.name.trim()) errors.name = 'Name is required'
    if (!data.id.trim()) errors.id = 'Model ID is required'
    if (!data.providerId) errors.providerId = 'Provider is required'
    if (data.contextLength < 1) errors.contextLength = 'Must be at least 1'
    return errors
  }

  const openAddModal = () => {
    setEditingModel(null)
    setFormData(initialFormData)
    setFormErrors({})
    setModalOpen(true)
  }

  const openEditModal = (model) => {
    setEditingModel(model)
    setFormData({
      name: model.name,
      id: model.id,
      providerId: model.providerId,
      contextLength: model.contextLength,
      maxOutput: model.maxOutput,
      inputCost: model.inputCost,
      outputCost: model.outputCost,
      capabilities: model.capabilities || [],
      enabled: model.enabled,
      tags: model.tags || [],
    })
    setFormErrors({})
    setModalOpen(true)
  }

  const closeModal = () => {
    setModalOpen(false)
    setEditingModel(null)
    setFormData(initialFormData)
    setFormErrors({})
  }

  const handleDelete = (model) => {
    setDeleteConfirm(model)
  }

  const confirmDelete = () => {
    if (deleteConfirm) {
      onModelsChange?.()
      setDeleteConfirm(null)
    }
  }

  const toggleEnabled = (model) => {
    // In real app, call API
    onModelsChange?.()
  }

  const toggleCapability = (cap) => {
    const caps = formData.capabilities || []
    setFormData({
      ...formData,
      capabilities: caps.includes(cap) ? caps.filter(c => c !== cap) : [...caps, cap]
    })
  }

  return (
    <div className="page">
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 24, flexWrap: 'wrap', gap: 12 }}>
        <div>
          <h1 style={{ fontSize: 28, fontWeight: 700, letterSpacing: '-0.02em' }}>Models</h1>
          <p style={{ color: 'var(--color-text-secondary)', marginTop: 4 }}>Browse and manage available AI models across all providers.</p>
        </div>
        <Button variant="primary" onClick={openAddModal} icon={<Plus />}>
          Add Model
        </Button>
      </div>

      <Card style={{ marginBottom: 16 }}>
        <div style={{ display: 'flex', gap: 12, flexWrap: 'wrap' }}>
          <div style={{ flex: 1, minWidth: 200 }}>
            <Input placeholder="Search models..." value={searchQuery} onChange={e => setSearchQuery(e.target.value)} icon={<Search />} />
          </div>
          <Select value={providerFilter} onChange={e => setProviderFilter(e.target.value)} options={providerOptions} style={{ minWidth: 180 }} />
          <Select value={enabledFilter} onChange={e => setEnabledFilter(e.target.value)} options={[
            { value: 'all', label: 'All Status' },
            { value: 'enabled', label: 'Enabled' },
            { value: 'disabled', label: 'Disabled' },
          ]} style={{ minWidth: 140 }} />
          <Select value={capabilityFilter} onChange={e => setCapabilityFilter(e.target.value)} options={[
            { value: 'all', label: 'All Capabilities' },
            ...CAPABILITIES.map(c => ({ value: c, label: c.charAt(0).toUpperCase() + c.slice(1).replace('-', ' ') })),
          ]} style={{ minWidth: 180 }} />
        </div>
      </Card>

      <Card>
        <DataTable
          columns={columns}
          data={filteredModels}
          keyField="id"
          selectable
          rowActions={[
            { icon: <Eye />, title: 'View', onClick: (row) => openEditModal(row) },
            { icon: <Edit />, title: 'Edit', onClick: (row) => openEditModal(row) },
            { icon: <ToggleLeft />, title: 'Toggle', onClick: toggleEnabled },
            { icon: <Trash2 />, title: 'Delete', onClick: handleDelete, danger: true },
          ]}
          emptyMessage="No models found"
        />
      </Card>

      <Modal isOpen={modalOpen} onClose={closeModal} title={editingModel ? 'Edit Model' : 'Add Model'} size="lg">
        <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          <div className="grid-2">
            <Input
              label="Display Name"
              value={formData.name}
              onChange={e => setFormData({...formData, name: e.target.value})}
              error={formErrors.name}
              placeholder="e.g., GPT-4o"
            />
            <Input
              label="Model ID"
              value={formData.id}
              onChange={e => setFormData({...formData, id: e.target.value})}
              error={formErrors.id}
              placeholder="e.g., gpt-4o"
              helperText="Identifier used in API calls"
            />
          </div>
          <Select
            label="Provider"
            value={formData.providerId}
            onChange={e => setFormData({...formData, providerId: e.target.value})}
            error={formErrors.providerId}
            options={providers.map(p => ({ value: p.id, label: p.name }))}
            placeholder="Select provider"
          />
          <div className="grid-2">
            <Input
              label="Context Length"
              type="number"
              min="1"
              value={formData.contextLength}
              onChange={e => setFormData({...formData, contextLength: parseInt(e.target.value) || 4096})}
              error={formErrors.contextLength}
              placeholder="128000"
            />
            <Input
              label="Max Output Tokens"
              type="number"
              min="1"
              value={formData.maxOutput}
              onChange={e => setFormData({...formData, maxOutput: parseInt(e.target.value) || 4096})}
              placeholder="4096"
            />
          </div>
          <div className="grid-2">
            <Input
              label="Input Cost ($/1M tokens)"
              type="number"
              min="0"
              step="0.001"
              value={formData.inputCost}
              onChange={e => setFormData({...formData, inputCost: parseFloat(e.target.value) || 0})}
              placeholder="0.15"
            />
            <Input
              label="Output Cost ($/1M tokens)"
              type="number"
              min="0"
              step="0.001"
              value={formData.outputCost}
              onChange={e => setFormData({...formData, outputCost: parseFloat(e.target.value) || 0})}
              placeholder="0.60"
            />
          </div>
          <div>
            <label className="label">Capabilities</label>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8 }}>
              {CAPABILITIES.map(cap => (
                <label key={cap} style={{ display: 'flex', alignItems: 'center', gap: 6, padding: '6px 12px', border: '1px solid var(--color-border)', borderRadius: 'var(--radius-md)', cursor: 'pointer', background: formData.capabilities?.includes(cap) ? 'var(--color-button-primary)' : 'var(--color-bg-card)', color: formData.capabilities?.includes(cap) ? 'var(--color-button-primary-text)' : 'var(--color-text-secondary)' }}>
                  <input
                    type="checkbox"
                    checked={formData.capabilities?.includes(cap)}
                    onChange={() => toggleCapability(cap)}
                    style={{ width: 16, height: 16, accentColor: 'var(--color-button-primary)' }}
                  />
                  <span style={{ textTransform: 'capitalize' }}>{cap.replace('-', ' ')}</span>
                </label>
              ))}
            </div>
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
            <Button variant="primary" type="submit">
              {editingModel ? 'Save Changes' : 'Add Model'}
            </Button>
          </div>
        </form>
      </Modal>

      {deleteConfirm && (
        <Modal isOpen={!!deleteConfirm} onClose={() => setDeleteConfirm(null)} title="Delete Model" size="sm">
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
  id: '',
  providerId: '',
  contextLength: 4096,
  maxOutput: 4096,
  inputCost: 0,
  outputCost: 0,
  capabilities: [],
  enabled: true,
  tags: [],
}

function renderModelName(model) {
  return (
    <div>
      <div style={{ fontWeight: 500 }}>{model.name}</div>
      <div style={{ fontSize: 11, color: 'var(--color-text-muted)', fontFamily: 'monospace' }}>{model.id}</div>
    </div>
  )
}

function renderCapabilities(caps) {
  if (!caps?.length) return <span style={{ color: 'var(--color-text-muted)' }}>—</span>
  return (
    <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4 }}>
      {caps.slice(0, 3).map(cap => (
        <Badge key={cap} variant="neutral" style={{ fontSize: 10, textTransform: 'capitalize' }}>
          {cap.replace('-', ' ')}
        </Badge>
      ))}
      {caps.length > 3 && <Badge variant="neutral" style={{ fontSize: 10 }}>+{caps.length - 3}</Badge>}
    </div>
  )
}

function formatNumber(num) {
  if (!num) return '—'
  if (num >= 1e6) return (num / 1e6).toFixed(1) + 'M'
  if (num >= 1e3) return (num / 1e3).toFixed(1) + 'K'
  return num.toString()
}