import { useState, useEffect, useCallback } from 'react'

const STORAGE_KEY = 'omni_models'

const DEFAULT_MODELS = [
  // OpenAI
  { id: 'gpt-4o', providerId: 'openai', name: 'GPT-4o', contextLength: 128000, maxOutput: 16384, inputCost: 2.50, outputCost: 10.00, capabilities: ['chat', 'vision', 'function-calling'], enabled: true, tags: ['flagship', 'multimodal'] },
  { id: 'gpt-4o-mini', providerId: 'openai', name: 'GPT-4o Mini', contextLength: 128000, maxOutput: 16384, inputCost: 0.15, outputCost: 0.60, capabilities: ['chat', 'vision', 'function-calling'], enabled: true, tags: ['cost-effective', 'multimodal'] },
  { id: 'gpt-4-turbo', providerId: 'openai', name: 'GPT-4 Turbo', contextLength: 128000, maxOutput: 4096, inputCost: 10.00, outputCost: 30.00, capabilities: ['chat', 'vision', 'function-calling'], enabled: true, tags: ['legacy'] },
  { id: 'gpt-3.5-turbo', providerId: 'openai', name: 'GPT-3.5 Turbo', contextLength: 16385, maxOutput: 4096, inputCost: 0.50, outputCost: 1.50, capabilities: ['chat', 'function-calling'], enabled: true, tags: ['legacy', 'cost-effective'] },
  
  // Anthropic
  { id: 'claude-3-5-sonnet-20241022', providerId: 'anthropic', name: 'Claude 3.5 Sonnet', contextLength: 200000, maxOutput: 8192, inputCost: 3.00, outputCost: 15.00, capabilities: ['chat', 'vision', 'function-calling'], enabled: true, tags: ['flagship', 'multimodal'] },
  { id: 'claude-3-5-haiku-20241022', providerId: 'anthropic', name: 'Claude 3.5 Haiku', contextLength: 200000, maxOutput: 8192, inputCost: 0.80, outputCost: 4.00, capabilities: ['chat', 'vision', 'function-calling'], enabled: true, tags: ['fast', 'cost-effective', 'multimodal'] },
  { id: 'claude-3-opus-20240229', providerId: 'anthropic', name: 'Claude 3 Opus', contextLength: 200000, maxOutput: 4096, inputCost: 15.00, outputCost: 75.00, capabilities: ['chat', 'vision'], enabled: true, tags: ['legacy', 'reasoning'] },
  
  // Google
  { id: 'gemini-1.5-pro', providerId: 'google', name: 'Gemini 1.5 Pro', contextLength: 2000000, maxOutput: 8192, inputCost: 1.25, outputCost: 5.00, capabilities: ['chat', 'vision', 'function-calling', 'video'], enabled: true, tags: ['flagship', 'multimodal', 'long-context'] },
  { id: 'gemini-1.5-flash', providerId: 'google', name: 'Gemini 1.5 Flash', contextLength: 1000000, maxOutput: 8192, inputCost: 0.075, outputCost: 0.30, capabilities: ['chat', 'vision', 'function-calling', 'video'], enabled: true, tags: ['fast', 'cost-effective', 'multimodal', 'long-context'] },
  { id: 'gemini-1.0-pro', providerId: 'google', name: 'Gemini 1.0 Pro', contextLength: 32768, maxOutput: 2048, inputCost: 0.50, outputCost: 1.50, capabilities: ['chat', 'function-calling'], enabled: true, tags: ['legacy'] },
  
  // Groq
  { id: 'llama-3.1-70b-versatile', providerId: 'groq', name: 'Llama 3.1 70B', contextLength: 131072, maxOutput: 8192, inputCost: 0.59, outputCost: 0.79, capabilities: ['chat', 'function-calling'], enabled: true, tags: ['fast', 'open-source'] },
  { id: 'llama-3.1-8b-instant', providerId: 'groq', name: 'Llama 3.1 8B', contextLength: 131072, maxOutput: 8192, inputCost: 0.05, outputCost: 0.08, capabilities: ['chat', 'function-calling'], enabled: true, tags: ['fast', 'cost-effective', 'open-source'] },
  { id: 'mixtral-8x7b-32768', providerId: 'groq', name: 'Mixtral 8x7B', contextLength: 32768, maxOutput: 8192, inputCost: 0.24, outputCost: 0.24, capabilities: ['chat', 'function-calling'], enabled: true, tags: ['open-source'] },
  
  // Ollama
  { id: 'llama3.1:70b', providerId: 'ollama', name: 'Llama 3.1 70B (Local)', contextLength: 131072, maxOutput: 8192, inputCost: 0, outputCost: 0, capabilities: ['chat'], enabled: true, tags: ['local', 'open-source', 'free'] },
  { id: 'llama3.1:8b', providerId: 'ollama', name: 'Llama 3.1 8B (Local)', contextLength: 131072, maxOutput: 8192, inputCost: 0, outputCost: 0, capabilities: ['chat'], enabled: true, tags: ['local', 'open-source', 'free', 'fast'] },
  { id: 'mistral:7b', providerId: 'ollama', name: 'Mistral 7B (Local)', contextLength: 32768, maxOutput: 8192, inputCost: 0, outputCost: 0, capabilities: ['chat'], enabled: true, tags: ['local', 'open-source', 'free'] },
  { id: 'codellama:13b', providerId: 'ollama', name: 'CodeLlama 13B (Local)', contextLength: 16384, maxOutput: 4096, inputCost: 0, outputCost: 0, capabilities: ['chat', 'code'], enabled: true, tags: ['local', 'open-source', 'free', 'code'] },
]

export function useModels() {
  const [models, setModels] = useState([])
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const loadModels = () => {
      try {
        const stored = localStorage.getItem(STORAGE_KEY)
        if (stored) {
          setModels(JSON.parse(stored))
        } else {
          setModels(DEFAULT_MODELS)
          localStorage.setItem(STORAGE_KEY, JSON.stringify(DEFAULT_MODELS))
        }
      } catch (e) {
        setModels(DEFAULT_MODELS)
      } finally {
        setLoading(false)
      }
    }
    loadModels()
  }, [])

  const saveModels = useCallback((newModels) => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(newModels))
    setModels(newModels)
  }, [])

  const refetch = useCallback(() => {
    setLoading(true)
    try {
      const stored = localStorage.getItem(STORAGE_KEY)
      if (stored) setModels(JSON.parse(stored))
    } finally {
      setLoading(false)
    }
  }, [])

  const getModelsByProvider = useCallback((providerId) => {
    return models.filter(m => m.providerId === providerId)
  }, [models])

  const toggleModel = useCallback((id) => {
    saveModels(models.map(m => m.id === id ? { ...m, enabled: !m.enabled } : m))
  }, [models, saveModels])

  const updateModel = useCallback((id, updates) => {
    saveModels(models.map(m => m.id === id ? { ...m, ...updates } : m))
  }, [models, saveModels])

  return {
    models,
    loading,
    refetch,
    getModelsByProvider,
    toggleModel,
    updateModel,
  }
}