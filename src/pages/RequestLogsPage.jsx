import { useState } from 'react'
import { Card, DataTable } from '../components/UI'

export function RequestLogsPage() {
  const logs = [
    { id: 1, time: '10:24:12', method: 'POST', path: '/v1/chat/completions', provider: 'OpenAI', model: 'gpt-4o-mini', status: 200, latency: '245ms' },
    { id: 2, time: '10:24:15', method: 'POST', path: '/v1/chat/completions', provider: 'Anthropic', model: 'claude-3-5-sonnet', status: 200, latency: '189ms' },
    { id: 3, time: '10:25:01', method: 'POST', path: '/v1/chat/completions', provider: 'Google', model: 'gemini-1.5-pro', status: 200, latency: '412ms' },
  ]
  const columns = [
    { key: 'time', header: 'Time' },
    { key: 'method', header: 'Method' },
    { key: 'path', header: 'Path' },
    { key: 'provider', header: 'Provider' },
    { key: 'status', header: 'Status' },
    { key: 'latency', header: 'Latency' },
  ]
  return (
    <div className="page">
      <h1 style={{ fontSize: 28, fontWeight: 700, marginBottom: 24 }}>Request Logs</h1>
      <Card>
        <DataTable columns={columns} data={logs} keyField="id" />
      </Card>
    </div>
  )
}