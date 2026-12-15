import { useState } from 'react'
import { Card, Select, Button, Tabs, TabPanel } from '../components/UI'
import { ChartArea } from '../components/Charts'

export function AnalyticsPage() {
  const [activeTab, setActiveTab] = useState('overview')
  const data = [
    { time: '00:00', requests: 400, tokens: 12000, latency: 250 },
    { time: '04:00', requests: 300, tokens: 9000, latency: 220 },
    { time: '08:00', requests: 1200, tokens: 36000, latency: 310 },
    { time: '12:00', requests: 2500, tokens: 75000, latency: 450 },
    { time: '16:00', requests: 1800, tokens: 54000, latency: 380 },
    { time: '20:00', requests: 900, tokens: 27000, latency: 290 },
  ]

  return (
    <div className="page">
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 24, flexWrap: 'wrap', gap: 12 }}>
        <div>
          <h1 style={{ fontSize: 28, fontWeight: 700, letterSpacing: '-0.02em' }}>Analytics</h1>
          <p style={{ color: 'var(--color-text-secondary)', marginTop: 4 }}>Monitor usage, costs, and performance.</p>
        </div>
      </div>

      <Tabs tabs={[
        { id: 'overview', label: 'Overview' },
        { id: 'costs', label: 'Costs' },
        { id: 'performance', label: 'Performance' },
      ]} activeTab={activeTab} onChange={setActiveTab} />

      <TabPanel id="overview" activeTab={activeTab}>
        <div className="grid-2">
          <Card>
            <div className="card-header"><h3 className="card-title">Request Traffic</h3></div>
            <ChartArea data={data} xKey="time" yKeys={['requests']} colors={['var(--color-text-primary)']} />
          </Card>
          <Card>
            <div className="card-header"><h3 className="card-title">Token Consumption</h3></div>
            <ChartArea data={data} xKey="time" yKeys={['tokens']} colors={['var(--color-text-secondary)']} />
          </Card>
        </div>
      </TabPanel>
    </div>
  )
}