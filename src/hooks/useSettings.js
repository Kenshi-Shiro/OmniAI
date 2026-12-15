import { useState, useEffect, useCallback } from 'react'

const STORAGE_KEY = 'omni_settings'

const DEFAULT_SETTINGS = {
  // Gateway
  gatewayPort: 3000,
  gatewayHost: '0.0.0.0',
  enableCors: true,
  corsOrigin: '*',
  requestTimeout: 60000,
  maxRequestSize: '50mb',
  
  // Routing
  defaultStrategy: 'priority',
  enableFallback: true,
  fallbackOrder: ['openai', 'anthropic', 'groq', 'google', 'ollama'],
  enableLoadBalancing: true,
  healthCheckInterval: 30000,
  
  // Rate Limiting
  enableRateLimiting: true,
  defaultRateLimit: 100,
  rateLimitWindow: 60000,
  burstAllowance: 10,
  
  // Logging
  logLevel: 'info',
  logRequests: true,
  logResponses: false,
  logRetentionDays: 30,
  enableRequestLogging: true,
  
  // Security
  requireApiKey: true,
  apiKeyHeader: 'Authorization',
  enableIpWhitelist: false,
  allowedIps: [],
  
  // UI
  theme: 'light',
  sidebarCollapsed: false,
  compactMode: false,
  showRequestIds: true,
  autoRefreshInterval: 30000,
  
  // Providers
  defaultTimeout: 30000,
  defaultMaxRetries: 3,
  retryDelay: 1000,
  
  // Analytics
  enableAnalytics: true,
  analyticsRetentionDays: 90,
  trackTokens: true,
  trackLatency: true,
  trackErrors: true,
}

export function useSettings() {
  const [settings, setSettings] = useState(DEFAULT_SETTINGS)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const loadSettings = () => {
      try {
        const stored = localStorage.getItem(STORAGE_KEY)
        if (stored) {
          setSettings({ ...DEFAULT_SETTINGS, ...JSON.parse(stored) })
        }
      } catch (e) {
        console.error('Failed to load settings:', e)
      } finally {
        setLoading(false)
      }
    }
    loadSettings()
  }, [])

  const updateSettings = useCallback((updates) => {
    const newSettings = { ...settings, ...updates }
    setSettings(newSettings)
    localStorage.setItem(STORAGE_KEY, JSON.stringify(newSettings))
  }, [settings])

  const resetSettings = useCallback(() => {
    setSettings(DEFAULT_SETTINGS)
    localStorage.setItem(STORAGE_KEY, JSON.stringify(DEFAULT_SETTINGS))
  }, [])

  const exportSettings = useCallback(() => {
    return JSON.stringify(settings, null, 2)
  }, [settings])

  const importSettings = useCallback((json) => {
    try {
      const parsed = JSON.parse(json)
      const newSettings = { ...DEFAULT_SETTINGS, ...parsed }
      setSettings(newSettings)
      localStorage.setItem(STORAGE_KEY, JSON.stringify(newSettings))
      return { success: true }
    } catch (e) {
      return { success: false, error: e.message }
    }
  }, [])

  return {
    settings,
    loading,
    updateSettings,
    resetSettings,
    exportSettings,
    importSettings,
  }
}