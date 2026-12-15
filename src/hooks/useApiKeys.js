import { useState, useEffect, useCallback } from 'react'

const STORAGE_KEY = 'omni_api_keys'

const DEFAULT_API_KEYS = [
  { id: 'key-1', name: 'Production API Key', key: 'sk-omni-prod-' + Math.random().toString(36).substr(2, 32), prefix: 'sk-omni-prod-', createdAt: Date.now() - 86400000 * 30, lastUsed: Date.now() - 3600000, requests: 45230, rateLimit: 1000, enabled: true },
  { id: 'key-2', name: 'Development Key', key: 'sk-omni-dev-' + Math.random().toString(36).substr(2, 32), prefix: 'sk-omni-dev-', createdAt: Date.now() - 86400000 * 14, lastUsed: Date.now() - 86400000, requests: 12450, rateLimit: 100, enabled: true },
  { id: 'key-3', name: 'Analytics Read-Only', key: 'sk-omni-analytics-' + Math.random().toString(36).substr(2, 32), prefix: 'sk-omni-analytics-', createdAt: Date.now() - 86400000 * 7, lastUsed: Date.now() - 172800000, requests: 890, rateLimit: 50, enabled: true },
]

export function useApiKeys() {
  const [apiKeys, setApiKeys] = useState([])
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const loadKeys = () => {
      try {
        const stored = localStorage.getItem(STORAGE_KEY)
        if (stored) {
          setApiKeys(JSON.parse(stored))
        } else {
          setApiKeys(DEFAULT_API_KEYS)
          localStorage.setItem(STORAGE_KEY, JSON.stringify(DEFAULT_API_KEYS))
        }
      } catch (e) {
        setApiKeys(DEFAULT_API_KEYS)
      } finally {
        setLoading(false)
      }
    }
    loadKeys()
  }, [])

  const saveKeys = useCallback((newKeys) => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(newKeys))
    setApiKeys(newKeys)
  }, [])

  const refetch = useCallback(() => {
    setLoading(true)
    try {
      const stored = localStorage.getItem(STORAGE_KEY)
      if (stored) setApiKeys(JSON.parse(stored))
    } finally {
      setLoading(false)
    }
  }, [])

  const addKey = useCallback((keyData) => {
    const newKey = {
      id: `key-${Date.now()}`,
      prefix: 'sk-omni-' + keyData.name.toLowerCase().replace(/\s+/g, '-') + '-',
      createdAt: Date.now(),
      requests: 0,
      rateLimit: keyData.rateLimit || 100,
      enabled: true,
      ...keyData,
      key: keyData.prefix + Math.random().toString(36).substr(2, 32),
    }
    saveKeys([...apiKeys, newKey])
    return newKey
  }, [apiKeys, saveKeys])

  const updateKey = useCallback((id, updates) => {
    saveKeys(apiKeys.map(k => k.id === id ? { ...k, ...updates } : k))
  }, [apiKeys, saveKeys])

  const deleteKey = useCallback((id) => {
    saveKeys(apiKeys.filter(k => k.id !== id))
  }, [apiKeys, saveKeys])

  const toggleKey = useCallback((id) => {
    const key = apiKeys.find(k => k.id === id)
    if (key) updateKey(id, { enabled: !key.enabled })
  }, [apiKeys, updateKey])

  const regenerateKey = useCallback((id) => {
    const key = apiKeys.find(k => k.id === id)
    if (key) {
      updateKey(id, { 
        key: key.prefix + Math.random().toString(36).substr(2, 32),
        requests: 0,
        lastUsed: null,
      })
    }
  }, [apiKeys, updateKey])

  return {
    apiKeys,
    loading,
    refetch,
    addKey,
    updateKey,
    deleteKey,
    toggleKey,
    regenerateKey,
  }
}