import { useState, useMemo } from 'react'
import { Plus, Edit, Trash2, KeyRound, Copy, Check, RefreshCw, Eye } from 'lucide-react'
import { Card, Button, Input, Badge, Modal, ConfirmModal, DataTable, CopyButton } from '../components/UI'

export function APIKeysPage({ apiKeys, onApiKeysChange }) {
  const [modalOpen, setModalOpen] = useState(false)
  const [deleteConfirm, setDeleteConfirm] = useState(null)
  const [formData, setFormData] = useState({ name: '', rateLimit: 100 })
  const [formErrors, setFormErrors] = useState({})

  const columns = useMemo(() => [
    { key: 'name', header: 'Key Name' },
    { key: 'key', header: 'API Key', render: (val, row) => (
      <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
        <code style={{ background: 'var(--color-bg-secondary)', padding: '4px 8px', borderRadius: 4, fontFamily: 'monospace' }}>
          {val.substring(0, 12)}...
        </code>
        <CopyButton value={val} />
      </div>
    )},
    { key: 'requests', header: 'Requests' },
    { key: 'rateLimit', header: 'Rate Limit (req/min)' },
    { key: 'lastUsed', header: 'Last Used', render: (val) => val ? new Date(val).toLocaleString() : 'Never' },
    { key: 'enabled', header: 'Status', render: (val) => val ? <Badge variant="active">Active</Badge> : <Badge variant="inactive">Disabled</Badge> },
  ], [])

  const handleSubmit = (e) => {
    e.preventDefault()
    if (!formData.name.trim()) {
      setFormErrors({ name: 'Name is required' })
      return
    }
    // In real app, call API
    onApiKeysChange?.()
    closeModal()
  }

  const closeModal = () => {
    setModalOpen(false)
    setFormData({ name: '', rateLimit: 100 })
    setFormErrors({})
  }

  const handleDelete = (row) => setDeleteConfirm(row)
  
  const handleToggle = (row) => {
    // In real app, call API
    onApiKeysChange?.()
  }

  const handleRegenerate = (row) => {
    // In real app, call API
    onApiKeysChange?.()
  }

  return (
    <div className="page">
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 24, flexWrap: 'wrap', gap: 12 }}>
        <div>
          <h1 style={{ fontSize: 28, fontWeight: 700, letterSpacing: '-0.02em' }}>API Keys</h1>
          <p style={{ color: 'var(--color-text-secondary)', marginTop: 4 }}>Manage API keys for accessing the OmniAI gateway.</p>
        </div>
        <Button variant="primary" onClick={() => setModalOpen(true)} icon={<Plus />}>Create New Key</Button>
      </div>

      <Card>
        <DataTable
          columns={columns}
          data={apiKeys}
          keyField="id"
          rowActions={[
            { icon: <RefreshCw />, title: 'Regenerate', onClick: handleRegenerate },
            { icon: <ToggleLeft />, title: 'Toggle', onClick: handleToggle },
            { icon: <Trash2 />, title: 'Delete', onClick: handleDelete, danger: true },
          ]}
          emptyMessage="No API keys found"
        />
      </Card>

      <Modal isOpen={modalOpen} onClose={closeModal} title="Create New API Key" size="sm">
        <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          <Input 
            label="Key Name" 
            value={formData.name} 
            onChange={e => setFormData({...formData, name: e.target.value})} 
            error={formErrors.name} 
            placeholder="e.g., Application Production Key"
          />
          <Input 
            label="Rate Limit (req/min)" 
            type="number" 
            value={formData.rateLimit} 
            onChange={e => setFormData({...formData, rateLimit: parseInt(e.target.value) || 100})} 
            placeholder="100"
          />
          <div className="modal-footer">
            <Button variant="secondary" type="button" onClick={closeModal}>Cancel</Button>
            <Button variant="primary" type="submit">Create Key</Button>
          </div>
        </form>
      </Modal>

      <ConfirmModal
        isOpen={!!deleteConfirm}
        onClose={() => setDeleteConfirm(null)}
        onConfirm={() => { onApiKeysChange?.(); setDeleteConfirm(null); }}
        title="Delete API Key"
        message={`Are you sure you want to delete the key "${deleteConfirm?.name}"? This will immediately revoke access for all applications using this key.`}
      />
    </div>
  )
}

import { ToggleLeft } from 'lucide-react'