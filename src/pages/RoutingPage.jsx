import { useState, useMemo } from 'react'
import { 
  GitBranch, ArrowRightLeft, Layers, Zap, Database, 
  Plus, Edit, Trash2, GripVertical, ChevronUp, ChevronDown,
  Check, X, Settings, Info, AlertTriangle
} from 'lucide-react'
import { Card, Button, Badge, Input, Select, Modal, Alert, Tabs, TabPanel } from '../components/UI'
import { DataTable } from '../components/DataTable'

const STRATEGIES = [
  { value: 'priority', label: 'Priority', description: 'Route to highest priority healthy provider', icon: Layers },
  { value: 'round-robin', label: 'Round Robin', description: 'Distribute evenly across healthy providers', icon: ArrowRightLeft },
  { value: 'weighted', label: 'Weighted', description: 'Distribute based on provider weights', icon: Database },
  { value: 'latency', label: 'Lowest Latency', description: 'Route to fastest responding provider', icon: Zap },
  { value: 'cost', label: 'Lowest Cost', description: 'Route to cheapest available provider', icon: Database },
  { value: 'failover', label: 'Failover', description: 'Primary with automatic fallback', icon: GitBranch },
]

export function RoutingPage({ providers, models, onProvidersChange }) {
  const [activeTab, setActiveTab] = useState('rules')
  const [strategy, setStrategy] = useState('priority')
  const [fallbackEnabled, setFallbackEnabled] = useState(true)
  const [fallbackOrder, setFallbackOrder] = useState(['openai', 'anthropic', 'groq', 'google', 'ollama'])
  const [healthCheckInterval, setHealthCheckInterval] = useState(30000)
  const [rules, setRules] = useState(defaultRules)
  const [modalOpen, setModalOpen] = useState(false)
  const [editingRule, setEditingRule] = useState(null)
  const [formData, setFormData] = useState(initialRuleData)
  const [formErrors, setFormErrors] = useState({})

  const filteredRules = rules.filter(r => r.enabled).sort((a, b) => a.priority - b.priority)

  const columns = useMemo(() => [
    { key: 'priority', header: 'Priority', render: (val) => <span style={{ fontWeight: 600 }}>{val}</span> },
    { key: 'name', header: 'Rule Name' },
    { key: 'condition', header: 'Condition', render: (_, row) => renderCondition(row) },
    { key: 'action', header: 'Action', render: (_, row) => renderAction(row) },
    { key: 'enabled', header: 'Status', render: (val) => val ? <Badge variant="active">Active</Badge> : <Badge variant="inactive">Inactive</Badge> },
  ], [])

  const handleStrategyChange = (newStrategy) => {
    setStrategy(newStrategy)
    // In real app, save to settings
  }

  const openAddRuleModal = () => {
    setEditingRule(null)
    setFormData({ ...initialRuleData, priority: rules.length + 1 })
    setFormErrors({})
    setModalOpen(true)
  }

  const openEditRuleModal = (rule) => {
    setEditingRule(rule)
    setFormData({ ...rule })
    setFormErrors({})
    setModalOpen(true)
  }

  const closeModal = () => {
    setModalOpen(false)
    setEditingRule(null)
    setFormData(initialRuleData)
    setFormErrors({})
  }

  const handleRuleSubmit = (e) => {
    e.preventDefault()
    if (!formData.name.trim()) {
      setFormErrors({ name: 'Rule name is required' })
      return
    }
    if (!formData.condition.type) {
      setFormErrors({ condition: 'Condition is required' })
      return
    }
    setFormErrors({})

    if (editingRule) {
      setRules(rules.map(r => r.id === editingRule.id ? { ...r, ...formData } : r))
    } else {
      setRules([...rules, { ...formData, id: `rule-${Date.now()}` }])
    }
    closeModal()
  }

  const deleteRule = (id) => {
    setRules(rules.filter(r => r.id !== id))
  }

  const toggleRule = (id) => {
    setRules(rules.map(r => r.id === id ? { ...r, enabled: !r.enabled } : r))
  }

  const moveRule = (id, direction) => {
    const index = rules.findIndex(r => r.id === id)
    if (index === -1) return
    const newIndex = index + direction
    if (newIndex < 0 || newIndex >= rules.length) return
    const newRules = [...rules]
    [newRules[index], newRules[newIndex]] = [newRules[newIndex], newRules[index]]
    setRules(newRules.map((r, i) => ({ ...r, priority: i + 1 })))
  }

  return (
    <div className="page">
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 24, flexWrap: 'wrap', gap: 12 }}>
        <div>
          <h1 style={{ fontSize: 28, fontWeight: 700, letterSpacing: '-0.02em' }}>Routing</h1>
          <p style={{ color: 'var(--color-text-secondary)', marginTop: 4 }}>Configure how requests are routed across your AI providers.</p>
        </div>
      </div>

      <Tabs tabs={[
        { id: 'strategy', label: 'Strategy', icon: <GitBranch /> },
        { id: 'rules', label: 'Rules', icon: <Settings /> },
        { id: 'fallback', label: 'Fallback', icon: <ArrowRightLeft /> },
      ]} activeTab={activeTab} onChange={setActiveTab} />

      <TabPanel id="strategy" activeTab={activeTab}>
        <div className="grid-2" style={{ marginBottom: 24 }}>
          <Card>
            <div className="card-header">
              <h3 className="card-title">Routing Strategy</h3>
            </div>
            <p style={{ color: 'var(--color-text-secondary)', marginBottom: 16 }}>
              Choose how OmniAI selects providers for each request.
            </p>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(240px, 1fr))', gap: 12 }}>
              {STRATEGIES.map(s => (
                <StrategyCard
                  key={s.value}
                  strategy={s}
                  active={strategy === s.value}
                  onClick={() => handleStrategyChange(s.value)}
                />
              ))}
            </div>
          </Card>

          <Card>
            <div className="card-header">
              <h3 className="card-title">Health Checks</h3>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
              <label style={{ display: 'flex', alignItems: 'center', gap: 12, cursor: 'pointer' }}>
                <input
                  type="checkbox"
                  checked={fallbackEnabled}
                  onChange={e => setFallbackEnabled(e.target.checked)}
                  style={{ width: 20, height: 20, accentColor: 'var(--color-button-primary)' }}
                />
                <span>Enable automatic failover</span>
              </label>
              <div>
                <label className="label">Health Check Interval</label>
                <Select
                  value={healthCheckInterval}
                  onChange={e => setHealthCheckInterval(parseInt(e.target.value))}
                  options={[
                    { value: 10000, label: '10 seconds' },
                    { value: 30000, label: '30 seconds' },
                    { value: 60000, label: '1 minute' },
                    { value: 300000, label: '5 minutes' },
                  ]}
                />
              </div>
            </div>
          </Card>
        </div>

        <Card>
          <div className="card-header">
            <h3 className="card-title">Provider Priority Order</h3>
            <p className="card-subtitle">Drag to reorder (lower number = higher priority)</p>
          </div>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
            {providers
              .filter(p => p.enabled)
              .sort((a, b) => a.priority - b.priority)
              .map((provider, index) => (
                <ProviderPriorityRow
                  key={provider.id}
                  provider={provider}
                  index={index + 1}
                  onMoveUp={() => index > 0 && moveProviderPriority(provider.id, -1)}
                  onMoveDown={() => index < providers.length - 1 && moveProviderPriority(provider.id, 1)}
                />
              ))}
          </div>
        </Card>
      </TabPanel>

      <TabPanel id="rules" activeTab={activeTab}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
          <h3 style={{ fontSize: 16, fontWeight: 600 }}>Routing Rules</h3>
          <Button variant="primary" onClick={openAddRuleModal} icon={<Plus />}>Add Rule</Button>
        </div>
        <Alert variant="info" title="How Rules Work" description="Rules are evaluated in priority order. The first matching rule determines the routing. If no rule matches, the default strategy is used." />
        <Card>
          {rules.length === 0 ? (
            <EmptyState icon={GitBranch} title="No routing rules" description="Create rules to route specific requests to specific providers based on conditions." action={<Button variant="primary" onClick={openAddRuleModal} icon={<Plus />}>Create First Rule</Button>} />
          ) : (
            <DataTable
              columns={columns}
              data={filteredRules}
              keyField="id"
              rowActions={[
                { icon: <Edit />, title: 'Edit', onClick: openEditRuleModal },
                { icon: <Trash2 />, title: 'Delete', onClick: deleteRule, danger: true },
              ]}
              emptyMessage="No rules configured"
            />
          )}
        </Card>
      </TabPanel>

      <TabPanel id="fallback" activeTab={activeTab}>
        <Card>
          <div className="card-header">
            <h3 className="card-title">Fallback Chain</h3>
            <p className="card-subtitle">When primary provider fails, requests cascade through this chain</p>
          </div>
          <label style={{ display: 'flex', alignItems: 'center', gap: 12, cursor: 'pointer', marginBottom: 16 }}>
            <input
              type="checkbox"
              checked={fallbackEnabled}
              onChange={e => setFallbackEnabled(e.target.checked)}
              style={{ width: 20, height: 20, accentColor: 'var(--color-button-primary)' }}
            />
            <span>Enable fallback chain</span>
          </label>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
            {fallbackOrder.map((providerId, index) => (
              <FallbackRow
                key={providerId}
                provider={providers.find(p => p.id === providerId)}
                index={index + 1}
                onMoveUp={() => index > 0 && moveFallback(providerId, -1)}
                onMoveDown={() => index < fallbackOrder.length - 1 && moveFallback(providerId, 1)}
                onRemove={() => setFallbackOrder(fallbackOrder.filter(id => id !== providerId))}
              />
            ))}
            {fallbackOrder.length < providers.filter(p => p.enabled).length && (
              <Button variant="ghost" size="sm" onClick={() => {
                const available = providers.filter(p => p.enabled && !fallbackOrder.includes(p.id))
                if (available.length) setFallbackOrder([...fallbackOrder, available[0].id])
              }}>
                <Plus style={{ width: 16, height: 16, marginRight: 8 }} />
                Add Provider to Fallback
              </Button>
            )}
          </div>
        </Card>
      </TabPanel>

      <Modal isOpen={modalOpen} onClose={closeModal} title={editingRule ? 'Edit Routing Rule' : 'Add Routing Rule'} size="lg">
        <form onSubmit={handleRuleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          <Input
            label="Rule Name"
            value={formData.name}
            onChange={e => setFormData({...formData, name: e.target.value})}
            error={formErrors.name}
            placeholder="e.g., Route coding tasks to Claude"
          />
          <Input
            label="Priority"
            type="number"
            min="1"
            value={formData.priority}
            onChange={e => setFormData({...formData, priority: parseInt(e.target.value) || 1})}
            helperText="Lower number = higher priority (evaluated first)"
          />
          <div>
            <label className="label">Condition</label>
            <div style={{ display: 'flex', gap: 12, flexWrap: 'wrap', marginTop: 8 }}>
              <Select
                value={formData.condition.type}
                onChange={e => setFormData({...formData, condition: {...formData.condition, type: e.target.value}})}
                options={[
                  { value: 'model', label: 'Model ID' },
                  { value: 'provider', label: 'Provider' },
                  { value: 'capability', label: 'Required Capability' },
                  { value: 'token-limit', label: 'Min Context Length' },
                  { value: 'cost', label: 'Max Cost per 1M tokens' },
                  { value: 'header', label: 'Request Header' },
                ]}
                style={{ minWidth: 200 }}
              />
              <Input
                value={formData.condition.value}
                onChange={e => setFormData({...formData, condition: {...formData.condition, value: e.target.value}})}
                placeholder="Value"
                style={{ flex: 1, minWidth: 150 }}
              />
              <Select
                value={formData.condition.operator}
                onChange={e => setFormData({...formData, condition: {...formData.condition, operator: e.target.value}})}
                options={[
                  { value: 'equals', label: 'Equals' },
                  { value: 'contains', label: 'Contains' },
                  { value: 'starts-with', label: 'Starts With' },
                  { value: 'gt', label: 'Greater Than' },
                  { value: 'lt', label: 'Less Than' },
                ]}
                style={{ minWidth: 140 }}
              />
            </div>
          </div>
          <div>
            <label className="label">Action</label>
            <div style={{ display: 'flex', gap: 12, flexWrap: 'wrap', marginTop: 8 }}>
              <Select
                value={formData.action.type}
                onChange={e => setFormData({...formData, action: {...formData.action, type: e.target.value}})}
                options={[
                  { value: 'route-to-provider', label: 'Route to Provider' },
                  { value: 'route-to-model', label: 'Route to Model' },
                  { value: 'use-strategy', label: 'Use Strategy' },
                  { value: 'block', label: 'Block Request' },
                ]}
                style={{ minWidth: 200 }}
              />
              {formData.action.type === 'route-to-provider' && (
                <Select
                  value={formData.action.providerId}
                  onChange={e => setFormData({...formData, action: {...formData.action, providerId: e.target.value}})}
                  options={providers.map(p => ({ value: p.id, label: p.name }))}
                  placeholder="Select provider"
                  style={{ flex: 1, minWidth: 200 }}
                />
              )}
              {formData.action.type === 'route-to-model' && (
                <Select
                  value={formData.action.modelId}
                  onChange={e => setFormData({...formData, action: {...formData.action, modelId: e.target.value}})}
                  options={models.map(m => ({ value: m.id, label: m.name }))}
                  placeholder="Select model"
                  style={{ flex: 1, minWidth: 200 }}
                />
              )}
              {formData.action.type === 'use-strategy' && (
                <Select
                  value={formData.action.strategy}
                  onChange={e => setFormData({...formData, action: {...formData.action, strategy: e.target.value}})}
                  options={STRATEGIES.map(s => ({ value: s.value, label: s.label }))}
                  placeholder="Select strategy"
                  style={{ flex: 1, minWidth: 200 }}
                />
              )}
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
              {editingRule ? 'Save Changes' : 'Add Rule'}
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  )
}

function StrategyCard({ strategy, active, onClick }) {
  const Icon = strategy.icon
  return (
    <button
      onClick={onClick}
      style={{
        display: 'flex',
        flexDirection: 'column',
        gap: 8,
        padding: 16,
        border: `2px solid ${active ? 'var(--color-button-primary)' : 'var(--color-border)'}`,
        borderRadius: 'var(--radius-lg)',
        background: active ? 'var(--color-button-primary)' : 'var(--color-bg-card)',
        color: active ? 'var(--color-button-primary-text)' : 'var(--color-text-primary)',
        cursor: 'pointer',
        textAlign: 'left',
        transition: 'all var(--transition-fast)',
      }}
    >
      <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
        <Icon style={{ width: 20, height: 20 }} />
        <span style={{ fontWeight: 600, fontSize: 14 }}>{strategy.label}</span>
        {active && <Check style={{ width: 16, height: 16 }} />}
      </div>
      <p style={{ fontSize: 12, opacity: active ? 0.8 : 0.7, margin: 0 }}>{strategy.description}</p>
    </button>
  )
}

function ProviderPriorityRow({ provider, index, onMoveUp, onMoveDown }) {
  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 12, padding: '12px 16px', background: 'var(--color-bg-secondary)', borderRadius: 'var(--radius-md)' }}>
      <span style={{ width: 32, textAlign: 'center', fontWeight: 600, fontSize: 14, color: 'var(--color-text-secondary)' }}>{index}</span>
      <div style={{ display: 'flex', alignItems: 'center', gap: 10, flex: 1 }}>
        <div style={{ width: 36, height: 36, borderRadius: 8, background: 'var(--color-bg-card)', display: 'flex', alignItems: 'center', justifyContent: 'center', border: '1px solid var(--color-border)' }}>
          <Server style={{ width: 18, height: 18, color: 'var(--color-text-secondary)' }} />
        </div>
        <div>
          <div style={{ fontWeight: 500 }}>{provider.name}</div>
          <div style={{ fontSize: 11, color: 'var(--color-text-muted)' }}>{provider.type}</div>
        </div>
      </div>
      <div style={{ display: 'flex', gap: 4 }}>
        <button className="btn btn-ghost btn-sm" onClick={onMoveUp} disabled={index === 1}><ChevronUp style={{ width: 16, height: 16 }} /></button>
        <button className="btn btn-ghost btn-sm" onClick={onMoveDown}><ChevronDown style={{ width: 16, height: 16 }} /></button>
      </div>
    </div>
  )
}

function FallbackRow({ provider, index, onMoveUp, onMoveDown, onRemove }) {
  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 12, padding: '12px 16px', background: 'var(--color-bg-secondary)', borderRadius: 'var(--radius-md)' }}>
      <span style={{ width: 32, textAlign: 'center', fontWeight: 600, fontSize: 14, color: 'var(--color-text-secondary)' }}>{index}</span>
      <div style={{ display: 'flex', alignItems: 'center', gap: 10, flex: 1 }}>
        <div style={{ width: 36, height: 36, borderRadius: 8, background: 'var(--color-bg-card)', display: 'flex', alignItems: 'center', justifyContent: 'center', border: '1px solid var(--color-border)' }}>
          <Server style={{ width: 18, height: 18, color: 'var(--color-text-secondary)' }} />
        </div>
        <div>
          <div style={{ fontWeight: 500 }}>{provider?.name || 'Unknown'}</div>
          <div style={{ fontSize: 11, color: 'var(--color-text-muted)' }}>{provider?.type || 'unknown'}</div>
        </div>
      </div>
      <div style={{ display: 'flex', gap: 4 }}>
        <button className="btn btn-ghost btn-sm" onClick={onMoveUp}><ChevronUp style={{ width: 16, height: 16 }} /></button>
        <button className="btn btn-ghost btn-sm" onClick={onMoveDown}><ChevronDown style={{ width: 16, height: 16 }} /></button>
        <button className="btn btn-ghost btn-sm" onClick={onRemove}><Trash2 style={{ width: 16, height: 16 }} /></button>
      </div>
    </div>
  )
}

function renderCondition(rule) {
  const { condition } = rule
  if (!condition.type) return <span style={{ color: 'var(--color-text-muted)' }}>—</span>
  const typeLabels = {
    model: 'Model',
    provider: 'Provider',
    capability: 'Capability',
    'token-limit': 'Min Context',
    cost: 'Max Cost',
    header: 'Header',
  }
  const opLabels = {
    equals: '=',
    contains: 'contains',
    'starts-with': 'starts with',
    gt: '>',
    lt: '<',
  }
  return (
    <span style={{ fontFamily: 'monospace', fontSize: 12 }}>
      {typeLabels[condition.type] || condition.type} {opLabels[condition.operator] || condition.operator} {condition.value}
    </span>
  )
}

function renderAction(rule) {
  const { action } = rule
  if (!action.type) return <span style={{ color: 'var(--color-text-muted)' }}>—</span>
  const typeLabels = {
    'route-to-provider': 'Route to Provider',
    'route-to-model': 'Route to Model',
    'use-strategy': 'Use Strategy',
    block: 'Block',
  }
  let detail = ''
  if (action.type === 'route-to-provider') detail = action.providerId
  if (action.type === 'route-to-model') detail = action.modelId
  if (action.type === 'use-strategy') detail = action.strategy
  return (
    <div>
      <div style={{ fontWeight: 500 }}>{typeLabels[action.type] || action.type}</div>
      {detail && <div style={{ fontSize: 11, color: 'var(--color-text-muted)', fontFamily: 'monospace' }}>{detail}</div>}
    </div>
  )
}

const defaultRules = [
  { id: 'rule-1', name: 'Code Tasks → Claude', priority: 1, enabled: true, condition: { type: 'capability', operator: 'contains', value: 'code' }, action: { type: 'route-to-provider', providerId: 'anthropic' } },
  { id: 'rule-2', name: 'Vision Tasks → GPT-4o', priority: 2, enabled: true, condition: { type: 'capability', operator: 'contains', value: 'vision' }, action: { type: 'route-to-provider', providerId: 'openai' } },
  { id: 'rule-3', name: 'Long Context → Gemini', priority: 3, enabled: true, condition: { type: 'token-limit', operator: 'gt', value: '100000' }, action: { type: 'route-to-provider', providerId: 'google' } },
]

const initialRuleData = {
  name: '',
  priority: 1,
  enabled: true,
  condition: { type: '', operator: 'equals', value: '' },
  action: { type: 'route-to-provider', providerId: '' },
}

import { Server, Plus, Edit, Trash2, ChevronUp, ChevronDown, Check, Trash2 as TrashIcon } from 'lucide-react'