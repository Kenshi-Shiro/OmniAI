import { Card, EmptyState, Button } from '../components/UI'

export function AboutPage() {
  return (
    <div className="page">
      <div style={{ maxWidth: 640 }}>
        <Card>
          <h3 style={{ marginTop: 20, marginBottom: 20 }}>About OmniAI</h3>
          <p style={{ color: 'var(--color-text-secondary)', lineHeight: 1.6, marginBottom: 24 }}>
            OmniAI is a unified gateway for all your AI providers. We believe in one gateway, all your AI.
          </p>
          <div style={{ display: 'flex', gap: 24, marginBottom: 32 }}>
            <div style={{ flex: 1, minWidth: 200 }}>
              <h4 style={{ color: 'var(--color-text-primary)', marginBottom: 12 }}>Features</h4>
              <ul style={{ color: 'var(--color-text-secondary)', lineHeight: 1.8 }}>
                <li>Unified API across 15+ AI providers</li>
                <li>Smart routing with priority and fallback</li>
                <li>Real-time health monitoring</li>
                <li>Cost tracking and analytics</li>
                <li>Rate limiting and IP whitelist</li>
              </ul>
            </div>
            <div style={{ flex: 1, minWidth: 200 }}>
              <h4 style={{ color: 'var(--color-text-primary)', marginBottom: 12 }}>Supported Providers</h4>
              <div style={{ display: 'flex', gap: 24, marginBottom: 8, flexWrap: 'wrap' }}>
                <div style={{ display: 'flex', alignItems: 'center', gap: 6, color: 'var(--color-text-secondary)' }}>
                  <svg width="18" height="18" style={{ color: '#166534' }}><path d="M8 16L14 22L24 10" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round"/><rect width="32" height="32" rx="8" fill="none" stroke="currentColor"/></svg>
                  OpenAI
                </div>
                <div style={{ display: 'flex', alignItems: 'center', gap: 6, color: 'var(--color-text-secondary)' }}>
                  <svg width="18" height="18" style={{ color: '#166534' }}><circle cx="12" cy="12" r="10" fill="none" stroke="currentColor" strokeWidth="2"/><path d="M8 14l7-7 7 7"/></svg>
                  Anthropic
                </div>
                <div style={{ display: 'flex', alignItems: 'center', gap: 6, color: 'var(--color-text-secondary)' }}>
                  <svg width="18" height="18" style={{ color: '#166534' }}><circle cx="12" cy="12" r="10" fill="none" stroke="currentColor" strokeWidth="2"/><path d="M8 14l7-7 7 7"/></svg>
                  Google AI
                </div>
                <div style={{ display: 'flex', alignItems: 'center', gap: 6, color: 'var(--color-text-secondary)' }}>
                  <svg width="18" height="18" style={{ color: '#166534' }}><circle cx="12" cy="12" r="10" fill="none" stroke="currentColor" strokeWidth="2"/><path d="M8 14l7-7 7 7"/></svg>
                  Groq
                </div>
              </div>
            </div>
          </div>
          <Card style={{ padding: 24, marginTop: 24, borderTop: '1px solid var(--color-border)' }}>
            <p style={{ color: 'var(--color-text-secondary)' }}>
              <strong>Version:</strong> 1.0.0
            </p>
            <p style={{ color: 'var(--color-text-secondary)', marginTop: 4 }}>
              <strong>Tagline:</strong> ONE GATEWAY. ALL YOUR AI.
            </p>
          </Card>
        </Card>
      </div>
    </div>
  )
}