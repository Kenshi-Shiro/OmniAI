import { useState, useEffect, useCallback } from 'react'
import { Layout, Home, Server, Database, GitBranch, Zap, KeyRound, BarChart2, ListChecks, Settings, Info, Menu, X, Search, Bell, ChevronLeft, ChevronRight, Sun, Moon, Globe, Shield, Activity, TrendingUp, Users, Cpu, Cloud, Download, Upload, Eye, Edit, Trash2, Plus, Copy, Check, AlertCircle, CheckCircle, WifiOff, RefreshCw, Filter, MoreHorizontal, ChevronDown, ExternalLink, Lock, Unlock, Key, Monitor, Smartphone, Tablet, Laptop, Server as ServerIcon, Database as DatabaseIcon, Globe as GlobeIcon, Zap as ZapIcon, BarChart2 as BarChartIcon, ListChecks as ListIcon, Settings as SettingsIcon, Info as InfoIcon } from 'lucide-react'
import { DashboardPage } from './pages/DashboardPage'
import { ProvidersPage } from './pages/ProvidersPage'
import { ModelsPage } from './pages/ModelsPage'
import { RoutingPage } from './pages/RoutingPage'
import { APIServerPage } from './pages/APIServerPage'
import { APIKeysPage } from './pages/APIKeysPage'
import { AnalyticsPage } from './pages/AnalyticsPage'
import { RequestLogsPage } from './pages/RequestLogsPage'
import { SettingsPage } from './pages/SettingsPage'
import { AboutPage } from './pages/AboutPage'
import { Modal } from './components/Modal'
import { Dropdown } from './components/Dropdown'
import { Tooltip } from './components/Tooltip'
import { useProviders } from './hooks/useProviders'
import { useModels } from './hooks/useModels'
import { useApiKeys } from './hooks/useApiKeys'
import { useSettings } from './hooks/useSettings'

const NAV_ITEMS = [
  { id: 'dashboard', label: 'Dashboard', icon: Home },
  { id: 'providers', label: 'Providers', icon: Server },
  { id: 'models', label: 'Models', icon: Database },
  { id: 'routing', label: 'Routing', icon: GitBranch },
  { id: 'api-server', label: 'API Server', icon: Zap },
  { id: 'api-keys', label: 'API Keys', icon: KeyRound },
  { id: 'analytics', label: 'Analytics', icon: BarChart2 },
  { id: 'request-logs', label: 'Request Logs', icon: ListChecks },
  { id: 'settings', label: 'Settings', icon: Settings },
  { id: 'about', label: 'About', icon: Info },
]

const PAGE_COMPONENTS = {
  dashboard: DashboardPage,
  providers: ProvidersPage,
  models: ModelsPage,
  routing: RoutingPage,
  'api-server': APIServerPage,
  'api-keys': APIKeysPage,
  analytics: AnalyticsPage,
  'request-logs': RequestLogsPage,
  settings: SettingsPage,
  about: AboutPage,
}

function App() {
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false)
  const [sidebarOpen, setSidebarOpen] = useState(false)
  const [activePage, setActivePage] = useState('dashboard')
  const [searchQuery, setSearchQuery] = useState('')
  const [notificationsOpen, setNotificationsOpen] = useState(false)
  const [userMenuOpen, setUserMenuOpen] = useState(false)
  const [theme, setTheme] = useState('light')

  const { providers, loading: providersLoading, error: providersError, refetch: refetchProviders } = useProviders()
  const { models, loading: modelsLoading, refetch: refetchModels } = useModels()
  const { apiKeys, loading: apiKeysLoading, refetch: refetchApiKeys } = useApiKeys()
  const { settings: appSettings, loading: settingsLoading, updateSettings } = useSettings()

  useEffect(() => {
    const savedTheme = localStorage.getItem('theme') || 'light'
    setTheme(savedTheme)
    document.documentElement.classList.toggle('dark', savedTheme === 'dark')
  }, [])

  const toggleTheme = () => {
    const newTheme = theme === 'light' ? 'dark' : 'light'
    setTheme(newTheme)
    localStorage.setItem('theme', newTheme)
    document.documentElement.classList.toggle('dark', newTheme === 'dark')
  }

  const handleSidebarToggle = () => {
    if (window.innerWidth <= 768) {
      setSidebarOpen(!sidebarOpen)
    } else {
      setSidebarCollapsed(!sidebarCollapsed)
    }
  }

  const handleNavClick = (pageId) => {
    setActivePage(pageId)
    setSidebarOpen(false)
  }

  const ActivePageComponent = PAGE_COMPONENTS[activePage] || DashboardPage

  const gatewayStatus = providers.some(p => p.status === 'healthy') ? 'healthy' : 
                        providers.some(p => p.status === 'degraded') ? 'degraded' : 'offline'

  const notificationItems = [
    { id: 1, title: 'Provider connected', message: 'OpenAI provider is now healthy', time: '2 min ago', read: false },
    { id: 2, title: 'New model available', message: 'GPT-4o-mini added to OpenAI', time: '1 hour ago', read: false },
    { id: 3, title: 'Rate limit warning', message: 'Anthropic approaching 80% limit', time: '3 hours ago', read: true },
  ]

  const unreadCount = notificationItems.filter(n => !n.read).length

  return (
    <div className={`app ${sidebarCollapsed ? 'sidebar-collapsed' : ''}`}>
      <aside className={`sidebar ${sidebarOpen ? 'open' : ''}`}>
        <div className="sidebar-header">
          <div className="logo">
            <LogoIcon className="logo-icon" />
            <span className="logo-text">OmniAI</span>
          </div>
        </div>
        <nav className="sidebar-nav" role="navigation" aria-label="Main navigation">
          <div className="nav-section">
            <span className="nav-section-title">Core</span>
            {NAV_ITEMS.slice(0, 5).map(item => (
              <NavItem
                key={item.id}
                item={item}
                active={activePage === item.id}
                onClick={() => handleNavClick(item.id)}
                collapsed={sidebarCollapsed}
              />
            ))}
          </div>
          <div className="nav-section">
            <span className="nav-section-title">Management</span>
            {NAV_ITEMS.slice(5).map(item => (
              <NavItem
                key={item.id}
                item={item}
                active={activePage === item.id}
                onClick={() => handleNavClick(item.id)}
                collapsed={sidebarCollapsed}
              />
            ))}
          </div>
        </nav>
        <div className="sidebar-footer">
          <button
            className="sidebar-toggle"
            onClick={handleSidebarToggle}
            aria-label={sidebarCollapsed ? 'Expand sidebar' : 'Collapse sidebar'}
            aria-expanded={!sidebarCollapsed}
          >
            <ChevronLeft className={sidebarCollapsed ? 'rotate-180' : ''} />
            <span className="sidebar-toggle-text">{sidebarCollapsed ? 'Expand' : 'Collapse'}</span>
          </button>
        </div>
      </aside>

      {window.innerWidth <= 768 && sidebarOpen && (
        <div className="sidebar-overlay open" onClick={() => setSidebarOpen(false)} />
      )}

      <header className="header">
        <div className="header-left">
          <button
            className="mobile-menu-btn header-btn"
            onClick={() => setSidebarOpen(true)}
            aria-label="Open menu"
          >
            <Menu />
          </button>
          <h1 className="page-title">
            {NAV_ITEMS.find(i => i.id === activePage)?.label || 'Dashboard'}
          </h1>
        </div>
        <div className="header-center">
          <div className="search-wrapper">
            <Search className="search-icon" />
            <input
              type="search"
              className="search-input"
              placeholder="Search providers, models, keys..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              aria-label="Global search"
            />
          </div>
        </div>
        <div className="header-right">
          <Tooltip data-tooltip="Gateway Status">
            <GatewayStatusIndicator status={gatewayStatus} />
          </Tooltip>
          <div className="dropdown">
            <button
              className="header-btn notification-btn"
              onClick={() => setNotificationsOpen(!notificationsOpen)}
              aria-label="Notifications"
              aria-expanded={notificationsOpen}
            >
              <Bell />
              {unreadCount > 0 && <span className="notification-badge" />}
            </button>
            {notificationsOpen && (
              <div className="dropdown-menu" style={{ width: 320, right: 0 }}>
                <div style={{ padding: '12px 16px', borderBottom: '1px solid var(--color-border)', fontWeight: 600 }}>
                  Notifications
                </div>
                {notificationItems.map(n => (
                  <div
                    key={n.id}
                    className="dropdown-item"
                    style={{ padding: '12px 16px', flexDirection: 'column', alignItems: 'flex-start', gap: 4 }}
                  >
                    <span style={{ fontWeight: 500 }}>{n.title}</span>
                    <span style={{ fontSize: 12, color: 'var(--color-text-muted)' }}>{n.message}</span>
                    <span style={{ fontSize: 11, color: 'var(--color-text-muted)' }}>{n.time}</span>
                  </div>
                ))}
                <div className="dropdown-divider" />
                <button className="dropdown-item" style={{ justifyContent: 'center', color: 'var(--color-text-secondary)' }}>
                  View all notifications
                </button>
              </div>
            )}
          </div>
          <div className="dropdown">
            <button
              className="header-btn user-menu-btn"
              onClick={() => setUserMenuOpen(!userMenuOpen)}
              aria-label="User menu"
              aria-expanded={userMenuOpen}
            >
              <div className="user-avatar">OA</div>
              <span className="user-name">Admin</span>
              <ChevronDown style={{ width: 16, height: 16 }} />
            </button>
            {userMenuOpen && (
              <div className="dropdown-menu" style={{ right: 0 }}>
                <button className="dropdown-item">
                  <User className="dropdown-icon" /> Profile
                </button>
                <button className="dropdown-item">
                  <Shield className="dropdown-icon" /> Security
                </button>
                <button className="dropdown-item" onClick={toggleTheme}>
                  <Sun className="dropdown-icon" /> {theme === 'light' ? 'Dark Mode' : 'Light Mode'}
                </button>
                <div className="dropdown-divider" />
                <button className="dropdown-item danger">
                  <LogOut className="dropdown-icon" /> Sign Out
                </button>
              </div>
            )}
          </div>
        </div>
      </header>

      <main className="main" role="main">
        <ActivePageComponent
          providers={providers}
          models={models}
          apiKeys={apiKeys}
          settings={appSettings}
          onProvidersChange={refetchProviders}
          onModelsChange={refetchModels}
          onApiKeysChange={refetchApiKeys}
          onSettingsChange={updateSettings}
        />
      </main>
    </div>
  )
}

function NavItem({ item, active, onClick, collapsed }) {
  const Icon = item.icon
  return (
    <button
      className={`nav-item ${active ? 'active' : ''}`}
      onClick={onClick}
      aria-current={active ? 'page' : undefined}
      title={collapsed ? item.label : undefined}
    >
      <Icon strokeWidth={2} />
      <span className="nav-item-text">{item.label}</span>
    </button>
  )
}

function LogoIcon({ className }) {
  return (
    <svg className={className} viewBox="0 0 32 32" fill="none" xmlns="http://www.w3.org/2000/svg">
      <rect width="32" height="32" rx="8" fill="currentColor"/>
      <path d="M8 16L14 22L24 10" stroke="white" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round"/>
    </svg>
  )
}

function GatewayStatusIndicator({ status }) {
  const colors = {
    healthy: 'var(--color-text-secondary)',
    degraded: '#854d0e',
    offline: '#991b1b'
  }
  const labels = {
    healthy: 'Healthy',
    degraded: 'Degraded',
    offline: 'Offline'
  }
  return (
    <div className="tooltip" data-tooltip={`Gateway: ${labels[status]}`} style={{ display: 'flex', alignItems: 'center', gap: 8, padding: '0 8px' }}>
      <span
        style={{
          width: 8,
          height: 8,
          borderRadius: '50%',
          background: colors[status],
          boxShadow: `0 0 8px ${colors[status]}`
        }}
      />
      <span style={{ fontSize: 12, fontWeight: 500, color: 'var(--color-text-secondary)' }}>
        {labels[status]}
      </span>
    </div>
  )
}

// Icons needed for user menu
function User({ className }) {
  return <svg className={className} width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/></svg>
}
function Shield({ className }) {
  return <svg className={className} width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/></svg>
}
function LogOut({ className }) {
  return <svg className={className} width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/><polyline points="16 17 21 12 16 7"/><line x1="21" y1="12" x2="9" y2="12"/></svg>
}
function Sun({ className }) {
  return <svg className={className} width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><circle cx="12" cy="12" r="5"/><line x1="12" y1="1" x2="12" y2="3"/><line x1="12" y1="21" x2="12" y2="23"/><line x1="4.22" y1="4.22" x2="5.64" y2="5.64"/><line x1="18.36" y1="18.36" x2="19.78" y2="19.78"/><line x1="1" y1="12" x2="3" y2="12"/><line x1="21" y1="12" x2="23" y2="12"/><line x1="4.22" y1="19.78" x2="5.64" y2="18.36"/><line x1="18.36" y1="5.64" x2="19.78" y2="4.22"/></svg>
}

export default App