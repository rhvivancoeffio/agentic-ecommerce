# Estructura del Proyecto

Este proyecto sigue la estructura del repositorio de referencia [mcp-ecommerce](https://github.com/rhvivancoeffio/mcp-ecommerce) con Clean Architecture, CQRS y Vertical Slice.

## Estructura de Carpetas

```
agentic-ecommerce/
├── aspire/
│   └── AppHost/                    # Aspire orchestration host
│       └── AppHost/
│           ├── AppHost.cs
│           └── AppHost.csproj
│
├── src/
│   ├── Backend/                    # Backend projects (Clean Architecture)
│   │   ├── Domain/                 # Domain Layer
│   │   │   ├── Entities/           # Domain entities
│   │   │   ├── ValueObjects/       # Value objects
│   │   │   ├── Events/             # Domain events
│   │   │   └── Common/              # Common domain types
│   │   │
│   │   ├── Application/            # Application Layer (CQRS)
│   │   │   ├── Catalog/            # Catalog feature (Vertical Slice)
│   │   │   │   ├── Queries/        # Query handlers
│   │   │   │   └── Dtos/           # Data transfer objects
│   │   │   ├── ProductRequests/    # Product Requests feature
│   │   │   │   ├── Commands/       # Command handlers
│   │   │   │   ├── Queries/        # Query handlers
│   │   │   │   └── Dtos/           # DTOs
│   │   │   └── Common/             # Common interfaces
│   │   │
│   │   ├── Infrastructure/        # Infrastructure Layer
│   │   │   ├── Persistence/        # Database (PostgreSQL)
│   │   │   │   ├── ApplicationDbContext.cs
│   │   │   │   └── Repositories/   # Repository implementations
│   │   │   ├── Vtex/               # VTEX API integration
│   │   │   └── Messaging/          # RabbitMQ integration
│   │   │
│   │   └── Server/                 # MCP Server (separate project)
│   │   ├── Server.csproj
│   │   ├── MCP/                    # MCP infrastructure
│   │   │   ├── Attributes/         # MCP metadata attributes
│   │   │   │   ├── OpenAiToolMetadataAttribute.cs
│   │   │   │   └── OpenAiResourceMetadataAttribute.cs
│   │   │   ├── Models/             # MCP result models
│   │   │   │   ├── CallToolResult.cs
│   │   │   │   └── ReadResourceResult.cs
│   │   │   └── McpServerConfiguration.cs
│   │   ├── Catalog/                # Catalog MCP components
│   │   │   ├── McpTools/           # MCP Tools
│   │   │   │   └── CatalogListTool.cs
│   │   │   └── McpResources/       # MCP Resources
│   │   │       └── CatalogHtmlResource.cs
│   │   └── ProductRequests/       # Product Requests MCP components
│   │       ├── McpTools/
│   │       └── McpResources/
│   │
│   ├── Presentation/               # Presentation Layer (API + Controllers)
│   │   ├── Controllers/            # API Controllers
│   │   │   ├── CatalogController.cs
│   │   │   ├── ProductRequestsController.cs
│   │   │   └── McpServerController.cs    # MCP Protocol handler
│   │   └── Program.cs              # Startup configuration
│   │
│   ├── BackgroundJobs/             # Background Jobs
│   │   └── Services/               # RabbitMQ consumers
│   │
│   └── Frontend/                   # Frontend React app
│       └── react-app/
│           └── wwwroot/            # React source files
│               ├── src/
│               │   ├── components/ # React components
│               │   └── widgets/    # Widget components
│               └── package.json
│
└── scripts/                        # Utility scripts
```

## Nombres de Proyectos Simplificados

Los proyectos han sido renombrados para eliminar el prefijo "AgenticEcommerce" y hacerlos más concisos:

- `Domain` (antes `AgenticEcommerce.Domain`)
- `Application` (antes `AgenticEcommerce.Application`)
- `Infrastructure` (antes `AgenticEcommerce.Infrastructure`)
- `Server` (antes `AgenticEcommerce.Server`) - ubicado en `Backend/Server/`
- `Presentation` (antes `AgenticEcommerce.Presentation`)
- `BackgroundJobs` (antes `AgenticEcommerce.BackgroundJobs`)
- `AppHost` (antes `AgenticEcommerce.AppHost`)

## Registro Manual de MCP Tools y Resources

Siguiendo el patrón del repositorio de referencia, los MCP Tools y Resources se registran manualmente:

### 1. Crear MCP Tool

1. Crear clase en `Backend/Server/<Feature>/McpTools/`
2. Agregar atributo `[OpenAiToolMetadata]` con metadata
3. Implementar método que retorna `CallToolResult`

Ejemplo:
```csharp
[OpenAiToolMetadata(
    ToolName = "catalog_list",
    OutputTemplate = "ui://widget/catalog.html",
    WidgetAccessible = true,
    ResultCanProduceWidget = true,
    Visibility = "public",
    InvokingMessage = "Buscando productos...",
    InvokedMessage = "Catálogo obtenido.")]
public class CatalogListTool
{
    public async Task<CallToolResult> CatalogList(...)
    {
        // Implementation
    }
}
```

### 2. Crear MCP Resource

1. Crear clase en `Backend/Server/<Feature>/McpResources/`
2. Agregar atributo `[OpenAiResourceMetadata]` con metadata
3. Implementar método que retorna `ReadResourceResult` con HTML

Ejemplo:
```csharp
[OpenAiResourceMetadata(
    Uri = "ui://widget/catalog.html",
    Title = "HTML widget view of the product catalog",
    MimeType = "text/html+skybridge",
    InvokingMessage = "Cargando catálogo...",
    InvokedMessage = "Catálogo cargado.")]
public class CatalogHtmlResource
{
    public async Task<ReadResourceResult> Catalog(...)
    {
        // Returns HTML widget
    }
}
```

### 3. Registrar en Program.cs

Los tools y resources se registran automáticamente mediante `McpServerConfiguration.RegisterMcpTools()` que escanea las clases con los atributos correspondientes.

## MCP Protocol Endpoint

El servidor MCP expone un endpoint JSON-RPC 2.0 en `/mcp` que maneja:

- `tools/list` - Lista todos los tools disponibles
- `tools/call` - Ejecuta un tool
- `resources/list` - Lista todos los resources disponibles
- `resources/read` - Lee un resource

## Frontend

El frontend React está en `src/Frontend/react-app/wwwroot/` y usa:
- Apps SDK UI de OpenAI
- Componentes modulares
- Widgets HTML servidos via MCP Resources

## Vertical Slice Architecture

Cada feature (Catalog, ProductRequests) contiene:
- Domain: Entidades y lógica de dominio
- Application: Commands/Queries con MediatR
- Infrastructure: Implementaciones específicas
- Server: MCP Tools y Resources

Esto permite que cada feature sea independiente y fácil de mantener.
