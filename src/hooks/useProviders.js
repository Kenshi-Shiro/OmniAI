import { useState, useEffect, useCallback } from 'react'

const STORAGE_KEY = 'omni_providers'

const DEFAULT_PROVIDERS = [
  {
    id: 'openai',
    name: 'OpenAI',
    type: 'openai',
    baseUrl: 'https://api.openai.com/v1',
    apiKey: '',
    models: ['gpt-4o', 'gpt-4o-mini', 'gpt-4-turbo', 'gpt-3.5-turbo'],
    enabled: true,
    status: 'healthy',
    priority: 1,
    weight: 100,
    timeout: 30000,
    maxRetries: 3,
    createdAt: Date.now() - 86400000 * 30,
    updatedAt: Date.now(),
    stats: { requests: 12458, tokens: 45230000, errors: 23, avgLatency: 420 }
  },
  {
    id: 'anthropic',
    name: 'Anthropic',
    type: 'anthropic',
    baseUrl: 'https://api.anthropic.com',
    apiKey: '',
    models: ['claude-3-5-sonnet-20241022', 'claude-3-5-haiku-20241022', 'claude-3-opus-20240229'],
    enabled: true,
    status: 'healthy',
    priority: 2,
    weight: 90,
    timeout: 30000,
    maxRetries: 3,
    createdAt: Date.now() - 86400000 * 15,
    updatedAt: Date.now(),
    stats: { requests: 8934, tokens: 32150000, errors: 12, avgLatency: 380 }
  },
  {
    id: 'google',
    name: 'Google AI',
    type: 'google',
    baseUrl: 'https://generativelanguage.googleapis.com/v1beta',
    apiKey: '',
    models: ['gemini-1.5-pro', 'gemini-1.5-flash', 'gemini-1.0-pro'],
    enabled: true,
    status: 'degraded',
    priority: 3,
    weight: 80,
    timeout: 30000,
    maxRetries: 2,
    createdAt: Date.now() - 86400000 * 7,
    updatedAt: Date.now(),
    stats: { requests: 5621, tokens: 18900000, errors: 45, avgLatency: 550 }
  },
  {
    id: 'groq',
    name: 'Groq',
    type: 'groq',
    baseUrl: 'https://api.groq.com/openai/v1',
    apiKey: '',
    models: ['llama-3.1-70b-versatile', 'llama-3.1-8b-instant', 'mixtral-8x7b-32768'],
    enabled: true,
    status: 'healthy',
    priority: 4,
    weight: 95,
    timeout: 15000,
    maxRetries: 2,
    createdAt: Date.now() - 86400000 * 3,
    updatedAt: Date.now(),
    stats: { requests: 15678, tokens: 67800000, errors: 8, avgLatency: 180 }
  },
  {
    id: 'ollama',
    name: 'Ollama (Local)',
    type: 'ollama',
    baseUrl: 'http://localhost:11434/v1',
    apiKey: '',
    models: ['llama3.1:70b', 'llama3.1:8b', 'mistral:7b', 'codellama:13b'],
    enabled: true,
    status: 'healthy',
    priority: 5,
    weight: 70,
    timeout: 60000,
    maxRetries: 1,
    createdAt: Date.now() - 86400000 * 1,
    updatedAt: Date.now(),
    stats: { requests: 3421, tokens: 12400000, errors: 2, avgLatency: 1200 }
  },
]

export function useProviders() {
  const [providers, setProviders] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState(null)

  useEffect(() => {
    const loadProviders = () => {
      try {
        const stored = localStorage.getItem(STORAGE_KEY)
        if (stored) {
          setProviders(JSON.parse(stored))
        } else {
          setProviders(DEFAULT_PROVIDERS)
          localStorage.setItem(STORAGE_KEY, JSON.stringify(DEFAULT_PROVIDERS))
        }
      } catch (e) {
        setError(e.message)
        setProviders(DEFAULT_PROVIDERS)
      } finally {
        setLoading(false)
      }
    }
    loadProviders()
  }, [])

  const saveProviders = useCallback((newProviders) => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(newProviders))
    setProviders(newProviders)
  }, [])

  const refetch = useCallback(() => {
    setLoading(true)
    try {
      const stored = localStorage.getItem(STORAGE_KEY)
      if (stored) setProviders(JSON.parse(stored))
    } catch (e) {
      setError(e.message)
    } finally {
      setLoading(false)
    }
  }, [])

  const addProvider = useCallback((provider) => {
    const newProvider = {
      ...provider,
      id: provider.id || `provider-${Date.now()}`,
      createdAt: Date.now(),
      updatedAt: Date.now(),
      stats: { requests: 0, tokens: 0, errors: 0, avgLatency: 0 },
      status: 'unknown',
    }
    saveProviders([...providers, newProvider])
    return newProvider
  }, [providers, saveProviders])

  const updateProvider = useCallback((id, updates) => {
    saveProviders(providers.map(p => p.id === id ? { ...p, ...updates, updatedAt: Date.now() } : p))
  }, [providers, saveProviders])

  const deleteProvider = useCallback((id) => {
    saveProviders(providers.filter(p => p.id !== id))
  }, [providers, saveProviders])

  const toggleProvider = useCallback((id) => {
    updateProvider(id, { enabled: !providers.find(p => p.id === id)?.enabled })
  }, [providers, updateProvider])

  const testProvider = useCallback(async (id) => {
    const provider = providers.find(p => p.id === id)
    if (!provider) return { success: false, error: 'Provider not found' }

    updateProvider(id, { status: 'testing' })

    try {
      // Simulate health check
      await new Promise(r => setTimeout(r, 1500))
      
      // Mock health check - in real app, would call provider's /models endpoint
      const success = Math.random() > 0.1
      const latency = Math.floor(Math.random() * 500) + 100
      
      updateProvider(id, { 
        status: success ? 'healthy' : 'degraded',
        stats: { ...provider.stats, avgLatency: latency }
      })
      
      return { success, latency }
    } catch (e) {
      updateProvider(id, { status: 'offline' })
      return { success: false, error: e.message }
    }
  }, [providers, updateProvider])

  return {
    providers,
    loading,
    error,
    refetch,
    addProvider,
    updateProvider,
    deleteProvider,
    toggleProvider,
    testProvider,
  }
}