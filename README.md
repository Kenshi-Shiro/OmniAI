# OmniAI

**OmniAI** is a universal AI gateway that provides a unified API layer for multiple AI providers (OpenAI, Anthropic, Ollama, etc.). It enables seamless integration, intelligent routing, load balancing, and centralized management of AI services.

## Features

- **Unified API**: Single OpenAI-compatible endpoint for all providers
- **Multi-Provider Support**: OpenAI, Anthropic (Claude), Ollama, and custom providers
- **Intelligent Routing**: Rule-based routing with fallback strategies
- **Load Balancing**: Weighted round-robin and least latency distribution
- **API Key Management**: Secure key generation, validation, and usage tracking
- **Rate Limiting**: Per-key and per-model rate limiting with token bucket algorithm
- **Request Logging**: Comprehensive request/response logging with metrics
- **Health Monitoring**: Provider health checks and circuit breaker patterns
- **Model Management**: Dynamic model registration and capability discovery

## Architecture

```
┌─────────────────┐     ┌──────────────────┐     ┌──────────────────┐
│   Client Apps   │────▶│    OmniAI        │────▶│  AI Providers    │
│                 │     │   Gateway        │     │                  │
└─────────────────┘     └──────────────────┘     └──────────────────┘
                              │
                    ┌─────────┼─────────┐
                    ▼         ▼         ▼
              ┌─────────┐ ┌───────┐ ┌────────┐
              │  OpenAI │ │Anthropic│ │ Ollama │
              └─────────┘ └───────┘ └────────┘
```

### Core Components

- **OmniAI.Core** - Domain models, interfaces, and enums
- **OmniAI.Application** - Business logic services (API Key, Provider, Routing)
- **OmniAI.Infrastructure** - Data access, repositories, security, migrations
- **OmniAI.Providers** - Provider implementations (OpenAI, Anthropic, Ollama)
- **OmniAI.Gateway** - ASP.NET Core Web API gateway
- **OmniAI.Desktop** - WPF desktop administration client

## Getting Started

### Prerequisites

- .NET 11 SDK (preview)
- SQLite (included via SQLitePCLRaw)
- Optional: Docker for containerized deployment

### Installation

```bash
# Clone the repository
git clone https://github.com/your-org/OmniAI.git
cd OmniAI

# Restore dependencies
dotnet restore

# Build the solution
dotnet build

# Run the gateway
dotnet run --project src/OmniAI.Gateway/OmniAI.Gateway.csproj
```

### Configuration

The gateway uses `appsettings.json` for configuration:

```json
{
  "Gateway": {
    "Host": "localhost",
    "Port": 5000,
    "DefaultTimeoutSeconds": 30,
    "MaxRetries": 3
  },
  "ConnectionStrings": {
    "Default": "Data Source=omni.db"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

### Environment Variables

- `ASPNETCORE_ENVIRONMENT` - Development/Production
- `OMNIAI_CONNECTION_STRING` - Database connection string
- `OMNIAI_PORT` - Gateway port override

## API Reference

### Base URL
```
http://localhost:5000/v1
```

### Authentication
All endpoints require an API key via the `Authorization` header:
```
Authorization: Bearer omsk_...
```

### Chat Completions

**Non-streaming**
```http
POST /v1/chat/completions
Content-Type: application/json
Authorization: Bearer omsk_...

{
  "model": "gpt-4",
  "messages": [
    {"role": "user", "content": "Hello!"}
  ],
  "temperature": 0.7,
  "max_tokens": 1000
}
```

**Streaming**
```http
POST /v1/chat/completions
Content-Type: application/json
Authorization: Bearer omsk_...

{
  "model": "gpt-4",
  "messages": [
    {"role": "user", "content": "Hello!"}
  ],
  "stream": true
}
```

### Embeddings
```http
POST /v1/embeddings
Content-Type: application/json
Authorization: Bearer omsk_...

{
  "model": "text-embedding-3-small",
  "input": "Hello world"
}
```

### Models
```http
GET /v1/models
GET /v1/models/{model_id}
```

### Admin API (requires admin API key)

#### API Keys
```http
GET    /api/admin/api-keys
POST   /api/admin/api-keys
GET    /api/admin/api-keys/{id}
PUT    /api/admin/api-keys/{id}
DELETE /api/admin/api-keys/{id}
GET    /api/admin/api-keys/{id}/usage
```

#### Providers
```http
GET    /api/admin/providers
POST   /api/admin/providers
GET    /api/admin/providers/{id}
PUT    /api/admin/providers/{id}
DELETE /api/admin/providers/{id}
GET    /api/admin/providers/{id}/health
POST   /api/admin/providers/{id}/test
```

#### Models
```http
GET    /api/admin/models
POST   /api/admin/models
GET    /api/admin/models/{id}
PUT    /api/admin/models/{id}
DELETE /api/admin/models/{id}
GET    /api/admin/providers/{providerId}/models
```

#### Routing Rules
```http
GET    /api/admin/routing/rules
POST   /api/admin/routing/rules
GET    /api/admin/routing/rules/{id}
PUT    /api/admin/routing/rules/{id}
DELETE /api/admin/routing/rules/{id}
POST   /api/admin/routing/test
```

## Provider Configuration

### OpenAI
```json
{
  "name": "OpenAI",
  "type": "OpenAI",
  "baseUrl": "https://api.openai.com/v1",
  "apiKey": "sk-...",
  "isEnabled": true,
  "priority": 100,
  "weight": 1.0,
  "timeoutSeconds": 30,
  "maxRetries": 3
}
```

### Anthropic
```json
{
  "name": "Anthropic",
  "type": "Anthropic",
  "baseUrl": "https://api.anthropic.com",
  "apiKey": "sk-ant-...",
  "isEnabled": true,
  "priority": 100,
  "weight": 1.0,
  "timeoutSeconds": 60,
  "maxRetries": 3
}
```

### Ollama
```json
{
  "name": "Local Ollama",
  "type": "Ollama",
  "baseUrl": "http://localhost:11434",
  "apiKey": "",
  "isEnabled": true,
  "priority": 50,
  "weight": 1.0,
  "timeoutSeconds": 120,
  "maxRetries": 2
}
```

## Routing Rules

Routing rules determine which provider handles a request based on conditions:

```json
{
  "name": "GPT-4 Routing",
  "description": "Route GPT-4 requests to OpenAI",
  "priority": 10,
  "isEnabled": true,
  "conditions": {
    "modelPatterns": ["gpt-4*"],
    "requiredCapabilities": ["chat", "functions"]
  },
  "actions": {
    "providerType": "OpenAI",
    "fallbackProviders": ["Anthropic"],
    "loadBalancingStrategy": "WeightedRoundRobin"
  }
}
```

### Load Balancing Strategies

- **WeightedRoundRobin** - Distributes requests based on provider weights
- **LeastLatency** - Routes to provider with lowest average latency
- **Random** - Random selection among healthy providers
- **Priority** - Uses highest priority healthy provider

## Development

### Project Structure
```
OmniAI/
├── src/
│   ├── OmniAI.Core/              # Domain layer
│   │   ├── Enums/
│   │   ├── Interfaces/
│   │   └── Models/
│   ├── OmniAI.Application/       # Application services
│   │   └── Services/
│   ├── OmniAI.Infrastructure/    # Data & infrastructure
│   │   ├── Data/
│   │   ├── Repositories/
│   │   ├── Security/
│   │   └── Migrations/
│   ├── OmniAI.Providers/         # Provider implementations
│   │   └── Providers/
│   ├── OmniAI.Gateway/           # ASP.NET Core API
│   │   ├── Controllers/
│   │   ├── Services/
│   │   └── Middleware/
│   └── OmniAI.Desktop/           # WPF Admin client
├── tests/
│   ├── OmniAI.UnitTests/
│   └── OmniAI.IntegrationTests/
└── OmniAI.sln
```

### Running Tests
```bash
# Unit tests
dotnet test tests/OmniAI.UnitTests/OmniAI.UnitTests.csproj

# Integration tests
dotnet test tests/OmniAI.IntegrationTests/OmniAI.IntegrationTests.csproj

# All tests
dotnet test
```

### Code Style
- Follows .NET coding conventions
- Uses nullable reference types
- Records for immutable data models
- Primary constructors for services

## Deployment

### Docker
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:11.0-preview AS base
WORKDIR /app
EXPOSE 5000

FROM mcr.microsoft.com/dotnet/sdk:11.0-preview AS build
WORKDIR /src
COPY ["OmniAI.sln", "."]
COPY ["src/OmniAI.Gateway/OmniAI.Gateway.csproj", "src/OmniAI.Gateway/"]
# ... copy other projects
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "OmniAI.Gateway.dll"]
```

### Kubernetes
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: omnigateway
spec:
  replicas: 3
  selector:
    matchLabels:
      app: omnigateway
  template:
    metadata:
      labels:
        app: omnigateway
    spec:
      containers:
      - name: omnigateway
        image: omnigateway:latest
        ports:
        - containerPort: 5000
        env:
        - name: ASPNETCORE_ENVIRONMENT
          value: "Production"
        - name: OMNIAI_CONNECTION_STRING
          valueFrom:
            secretKeyRef:
              name: omnigateway-secrets
              key: connection-string
```

## Security

- API keys are hashed using PBKDF2 before storage
- Rate limiting prevents abuse
- CORS configurable per environment
- Request validation and sanitization
- Audit logging for admin operations

## Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Support

- **Issues**: [GitHub Issues](https://github.com/your-org/OmniAI/issues)
- **Discussions**: [GitHub Discussions](https://github.com/your-org/OmniAI/discussions)
- **Documentation**: [Wiki](https://github.com/your-org/OmniAI/wiki)

## Roadmap

- [ ] Azure OpenAI provider
- [ ] Google Vertex AI provider
- [ ] Webhook notifications for usage alerts
- [ ] GraphQL API support
- [ ] Plugin system for custom providers
- [ ] Multi-tenancy support
- [ ] Advanced analytics dashboard