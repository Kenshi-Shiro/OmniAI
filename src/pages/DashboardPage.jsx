import { useState, useMemo } from 'react'
import { 
  Server, Database, Zap, TrendingUp, Activity, Users, 
  ArrowUpRight, ArrowDownRight, Minus, CheckCircle, AlertCircle, 
  WifiOff, RefreshCw, BarChart2, Clock, ExternalLink 
} from 'lucide-react'
import { Card, StatCard, Badge, Button, EmptyState, Skeleton } from '../components/UI'
import { ChartArea } from '../components/Charts'

export function DashboardPage({ providers, models, apiKeys, onProvidersChange }) {
  const [timeRange, setTimeRange] = useState('24h')
  const [refreshing, setRefreshing] = useState(false)

  const handleRefresh = async () => {
    setRefreshing(true)
    await new Promise(r => setTimeout(r, 1000))
    onProvidersChange?.()
    setRefreshing(false)
  }

  const stats = useMemo(() => {
    const totalRequests = providers.reduce((sum, p) => sum + (p.stats?.requests || 0), 0)
    const totalTokens = providers.reduce((sum, p) => sum + (p.stats?.tokens || 0), 0)
    const totalErrors = providers.reduce((sum, p) => sum + (p.stats?.errors || 0), 0)
    const avgLatency = providers.length > 0 
      ? Math.round(providers.reduce((sum, p) => sum + (p.stats?.avgLatency || 0), 0) / providers.filter(p => p.stats?.avgLatency).length)
      : 0
    const healthyProviders = providers.filter(p => p.status === 'healthy').length
    const activeModels = models.filter(m => m.enabled).length

    return [
      { label: 'Total Requests', value: totalRequests.toLocaleString(), change: '+12.5%', trend: 'up', icon: Activity, color: 'var(--color-text-primary)' },
      { label: 'Total Tokens', value: (totalTokens / 1e6).toFixed(1) + 'M', change: '+8.2%', trend: 'up', icon: Database, color: 'var(--color-text-primary)' },
      { label: 'Avg Latency', value: avgLatency + 'ms', change: '-5.3%', trend: 'down', icon: Clock, color: 'var(--color-text-primary)' },
      { label: 'Error Rate', value: totalRequests > 0 ? ((totalErrors / totalRequests) * 100).toFixed(2) + '%' : '0%', change: '+0.1%', trend: 'up', icon: AlertCircle, color: '#991b1b' },
      { label: 'Healthy Providers', value: `${healthyProviders}/${providers.length}`, change: healthyProviders === providers.length ? 'All healthy' : `${providers.length - healthyProviders} degraded`, trend: healthyProviders === providers.length ? 'up' : 'neutral', icon: CheckCircle, color: healthyProviders === providers.length ? '#166534' : '#854d0e' },
      { label: 'Active Models', value: activeModels.toString(), change: `${models.length - activeModels} disabled`, trend: 'neutral', icon: Database, color: 'var(--color-text-primary)' },
    ]
  }, [providers, models])

  const recentActivity = useMemo(() => {
    const activities = []
    providers.forEach(p => {
      if (p.stats?.requests > 0) {
        activities.push({
          id: `req-${p.id}`,
          type: 'requests',
          provider: p.name,
          providerId: p.id,
          count: p.stats.requests,
          tokens: p.stats.tokens,
          latency: p.stats.avgLatency,
          status: p.status,
          time: Date.now() - Math.random() * 3600000,
        })
      }
    })
    return activities.sort((a, b) => b.time - a.time).slice(0, 10)
  }, [providers])

  const chartData = useMemo(() => {
    const points = 24
    const data = []
    for (let i = points - 1; i >= 0; i--) {
      const baseRequests = 1200 + Math.sin(i * 0.3) * 400
      const noise = (Math.random() - 0.5) * 200
      data.push({
        time: new Date(Date.now() - i * 3600000).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }),
        requests: Math.max(0, Math.round(baseRequests + noise)),
        tokens: Math.max(0, Math.round((baseRequests + noise) * 1200)),
        latency: Math.max(50, Math.round(300 + Math.sin(i * 0.5) * 100 + (Math.random() - 0.5) * 50)),
      })
    }
    return data
  }, [])

  return (
    <div className="page">
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 24, flexWrap: 'wrap', gap: 12 }}>
        <div>
          <h1 style={{ fontSize: 28, fontWeight: 700, letterSpacing: '-0.02em' }}>Dashboard</h1>
          <p style={{ color: 'var(--color-text-secondary)', marginTop: 4 }}>Welcome back. Here's what's happening with your AI gateway.</p>
        </div>
        <div style={{ display: 'flex', gap: 8 }}>
          <select className="input" value={timeRange} onChange={e => setTimeRange(e.target.value)} style={{ width: 'auto', paddingRight: 36 }}>
            <option value="1h">Last Hour</option>
            <option value="24h">Last 24 Hours</option>
            <option value="7d">Last 7 Days</option>
            <option value="30d">Last 30 Days</option>
          </select>
          <Button variant="secondary" onClick={handleRefresh} disabled={refreshing} icon={<RefreshCw />} iconSpin={refreshing}>
            Refresh
          </Button>
        </div>
      </div>

      <div className="stats-grid">
        {stats.map((stat, i) => (
          <StatCard
            key={i}
            label={stat.label}
            value={stat.value}
            change={stat.change}
            trend={stat.trend}
            icon={stat.icon}
            iconColor={stat.color}
          />
        ))}
      </div>

      <div className="grid-2" style={{ marginBottom: 24 }}>
        <Card>
          <div className="card-header">
            <h3 className="card-title">Request Volume</h3>
            <span className="card-subtitle">{timeRange}</span>
          </div>
          <ChartArea
            data={chartData}
            xKey="time"
            yKeys={['requests']}
            colors={['var(--color-text-primary)']}
            height={280}
            showGrid
            showTooltip
          />
        </Card>
        <Card>
          <div className="card-header">
            <h3 className="card-title">Latency Trend</h3>
            <span className="card-subtitle">Average response time</span>
          </div>
          <ChartArea
            data={chartData}
            xKey="time"
            yKeys={['latency']}
            colors={['var(--color-text-secondary)']}
            height={280}
            showGrid
            showTooltip
            yFormatter={v => v + 'ms'}
          />
        </Card>
      </div>

      <div className="grid-2">
        <Card>
          <div className="card-header">
            <h3 className="card-title">Provider Health</h3>
            <Button variant="ghost" size="sm" onClick={handleRefresh} icon={<RefreshCw />} iconSpin={refreshing}>
              Refresh
            </Button>
          </div>
          {providers.length === 0 ? (
            <EmptyState
              icon={Server}
              title="No providers configured"
              description="Add your first AI provider to start routing requests."
            />
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              {providers.map(provider => (
                <ProviderHealthRow key={provider.id} provider={provider} />
              ))}
            </div>
          )}
        </Card>
        <Card>
          <div className="card-header">
            <h3 className="card-title">Recent Activity</h3>
          </div>
          {recentActivity.length === 0 ? (
            <EmptyState
              icon={Activity}
              title="No recent activity"
              description="Activity will appear here once requests start flowing."
            />
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
              {recentActivity.slice(0, 8).map(activity => (
                <ActivityRow key={activity.id} activity={activity} />
              ))}
            </div>
          )}
        </Card>
      </div>

      <Card>
        <div className="card-header">
          <h3 className="card-title">Quick Actions</h3>
        </div>
        <div style={{ display: 'flex', gap: 12, flexWrap: 'wrap' }}>
          <Button variant="primary" icon={<Plus />}>Add Provider</Button>
          <Button variant="secondary" icon={<KeyRound />}>Create API Key</Button>
          <Button variant="secondary" icon={<GitBranch />}>Configure Routing</Button>
          <Button variant="ghost" icon={<BarChart2 />}>View Analytics</Button>
          <Button variant="ghost" icon={<Settings />}>Settings</Button>
        </div>
      </Card>
    </div>
  )
}

function ProviderHealthRow({ provider }) {
  const statusConfig = {
    healthy: { label: 'Healthy', color: '#166534', bg: '#f0fdf4', border: '#dcfce7', icon: CheckCircle },
    degraded: { label: 'Degraded', color: '#854d0e', bg: '#fffbeb', border: '#fef3c7', icon: AlertCircle },
    offline: { label: 'Offline', color: '#991b1b', bg: '#fef2f2', border: '#fecaca', icon: WifiOff },
    testing: { label: 'Testing...', color: 'var(--color-text-secondary)', bg: 'var(--color-bg-secondary)', border: 'var(--color-border)', icon: RefreshCw },
    unknown: { label: 'Unknown', color: 'var(--color-text-muted)', bg: 'var(--color-bg-secondary)', border: 'var(--color-border)', icon: Minus },
  }
  const config = statusConfig[provider.status] || statusConfig.unknown
  const StatusIcon = config.icon

  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 12, padding: 12, background: 'var(--color-bg-secondary)', borderRadius: 8 }}>
      <div style={{ width: 40, height: 40, borderRadius: 8, background: 'var(--color-bg-card)', display: 'flex', alignItems: 'center', justifyContent: 'center', border: '1px solid var(--color-border)' }}>
        <StatusIcon style={{ width: 20, height: 20, color: config.color }} />
      </div>
      <div style={{ flex: 1, minWidth: 0 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          <span style={{ fontWeight: 600, fontSize: 14 }}>{provider.name}</span>
          <Badge variant={provider.status === 'healthy' ? 'success' : provider.status === 'degraded' ? 'warning' : provider.status === 'offline' ? 'error' : 'neutral'}>
            {config.label}
          </Badge>
        </div>
        <div style={{ display: 'flex', gap: 16, marginTop: 4, fontSize: 12, color: 'var(--color-text-secondary)' }}>
          <span>{provider.stats?.requests?.toLocaleString() || 0} requests</span>
          <span>{(provider.stats?.tokens / 1e6 || 0).toFixed(1)}M tokens</span>
          <span>{provider.stats?.avgLatency || 0}ms avg</span>
        </div>
      </div>
      <div style={{ textAlign: 'right', fontSize: 12, color: 'var(--color-text-muted)' }}>
        Priority: {provider.priority}
      </div>
    </div>
  )
}

function ActivityRow({ activity }) {
  const statusConfig = {
    healthy: { color: '#166534', icon: CheckCircle },
    degraded: { color: '#854d0e', icon: AlertCircle },
    offline: { color: '#991b1b', icon: WifiOff },
  }
  const config = statusConfig[activity.status] || { color: 'var(--color-text-muted)', icon: Minus }
  const StatusIcon = config.icon

  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 12, padding: '10px 12px', background: 'var(--color-bg-secondary)', borderRadius: 8 }}>
      <div style={{ width: 32, height: 32, borderRadius: 6, background: config.color + '15', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
        <StatusIcon style={{ width: 16, height: 16, color: config.color }} />
      </div>
      <div style={{ flex: 1, minWidth: 0 }}>
        <div style={{ fontWeight: 500, fontSize: 13 }}>{activity.provider}</div>
        <div style={{ fontSize: 11, color: 'var(--color-text-muted)' }}>
          {activity.count.toLocaleString()} requests • {activity.latency}ms avg
        </div>
      </div>
      <div style={{ textAlign: 'right', fontSize: 11, color: 'var(--color-text-secondary)' }}>
        <div>{new Date(activity.time).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}</div>
      </div>
    </div>
  )
}

import { Card, StatCard, Badge, Button, EmptyState } from '../components/UI'
import { ChartArea } from '../components/Charts'