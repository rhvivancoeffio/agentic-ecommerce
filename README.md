# Agentic E-Commerce MCP Server

A modern e-commerce MCP (Model Context Protocol) Server built with .NET 10, following Clean Architecture principles, Domain-Driven Design (DDD), CQRS pattern, and Vertical Slice Architecture. Features a React frontend using OpenAI Apps SDK UI for interactive widgets within ChatGPT, enabling users to browse products and request discounts through an AI-powered interface.

## 🏗️ Architecture

This platform follows **Clean Architecture** with clear separation of concerns:

- **Domain Layer**: Core business entities (Product, ProductRequest, Seller) and interfaces
- **Application Layer**: CQRS handlers (Commands/Queries), business logic, interfaces
- **Infrastructure Layer**: Persistence (PostgreSQL), external services (VTEX API), messaging (RabbitMQ)
- **Server Layer**: MCP Tools, MCP Resources, HTTP endpoints, static file serving

### Architecture Principles

- **Clean Architecture**: Clear separation of concerns across layers
- **Domain-Driven Design (DDD)**: Domain-centric design with rich domain models
- **CQRS**: Command Query Responsibility Segregation using MediatR
- **Vertical Slice Architecture**: Feature-based organization (Catalog, ProductRequests, Sellers)
- **MCP Protocol**: Model Context Protocol for AI agent integration
- **Headless**: API-first approach with React widgets for UI

## 🛠️ Technology Stack

### Backend
- **.NET 10**: Target framework
- **.NET Aspire 13.1.0**: Application orchestration
- **C#**: Primary programming language
- **ModelContextProtocol**: MCP SDK for .NET (v0.4.0-preview.3)
- **MediatR**: CQRS implementation
- **Entity Framework Core**: ORM with PostgreSQL provider
- **RabbitMQ**: Message broker for event-driven architecture
- **PostgreSQL**: Relational database

### Frontend
- **React 18.3**: UI framework
- **TypeScript**: Type-safe JavaScript
- **Vite**: Build tool and dev server
- **Tailwind CSS 4**: Utility-first CSS framework
- **OpenAI Apps SDK UI**: Component library for ChatGPT widgets
- **React Hooks**: Custom hooks for OpenAI integration (`useWidgetProps`, `useWidgetState`, `useRequestsCount`)

### Infrastructure
- **ASP.NET Core**: Web framework
- **HTTP Transport**: MCP server over HTTP with Server-Sent Events (SSE)
- **Static File Serving**: React widgets served as static HTML/JS/CSS
- **CORS**: Configured for ChatGPT UI and ngrok
- **VTEX Integration**: E-commerce platform API integration

## 📁 Project Structure

```
agentic-ecommerce/
├── aspire/
│   └── AppHost/              # Aspire orchestration host
├── src/
│   ├── Backend/
│   │   ├── Domain/           # Domain entities and interfaces
│   │   │   ├── Entities/    # Product, ProductRequest, Seller
│   │   │   ├── Events/      # Domain events
│   │   │   ├── Repositories/# Repository interfaces
│   │   │   └── ValueObjects/# Email, Money
│   │   ├── Application/     # CQRS handlers and business logic
│   │   │   ├── Catalog/     # Catalog queries
│   │   │   ├── ProductRequests/# Request commands/queries
│   │   │   └── Sellers/     # Seller queries
│   │   ├── Infrastructure/  # External services and persistence
│   │   │   ├── Persistence/ # EF Core DbContext and repositories
│   │   │   ├── Vtex/        # VTEX API integration
│   │   │   └── Messaging/   # RabbitMQ message publisher
│   │   └── Server/          # MCP Tools, Resources, HTTP server
│   │       ├── Catalog/
│   │       │   ├── McpTools/     # MCP Tools (catalog_list, etc.)
│   │       │   ├── McpResources/ # MCP Resources (HTML widgets)
│   │       │   └── Endpoints/   # HTTP endpoints
│   │       ├── Requests/
│   │       │   ├── McpTools/     # Product request tools
│   │       │   ├── McpResources/ # My Requests widget
│   │       │   └── Endpoints/   # HTTP endpoints
│   │       └── MCP/         # MCP configuration and attributes
│   └── Frontend/
│       └── react-app/       # React frontend
│           ├── src/
│           │   ├── components/
│           │   │   └── widgets/    # React widgets (CatalogWidget, MyRequestsView, etc.)
│           │   ├── hooks/          # Custom React hooks
│           │   └── widgets/       # Widget entry points
│           └── wwwroot/            # Compiled output (served by Server)
├── scripts/                 # Development and testing scripts
├── docs/
│   └── images/             # Documentation screenshots
├── Directory.Packages.props # Central package management
└── Makefile                 # Development automation
```

## 🚀 Getting Started

### Prerequisites

- **.NET 10 SDK** or later
- **Node.js 20+** and npm
- **Docker Desktop** (for PostgreSQL and RabbitMQ via Aspire)
- **Visual Studio 2022** or **VS Code** / **Rider** (recommended)

### Installation

1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd agentic-ecommerce
   ```

2. **Install dependencies**
   ```bash
   make install
   # Or manually:
   cd src/Frontend/react-app && npm install
   dotnet restore
   ```

3. **Build the solution**
   ```bash
   make build
   # Or manually:
   make build-frontend  # Build React frontend
   make build-backend   # Build .NET backend
   ```

### Running the Application

#### Using Makefile (Recommended)

```bash
# Run all services with Aspire (PostgreSQL, RabbitMQ, Server, Worker)
make aspire
# Or
make up

# Run only HTTP server (for development)
make dev-http

# Open catalog widget in browser (requires server running)
make open-widget
```

#### Using .NET CLI

```bash
# Run the server (HTTP + MCP)
dotnet run --project src/Backend/Server/Server.csproj
```

The server will be available at:
- **HTTP Server**: `http://localhost:4444`
- **MCP Endpoint**: `http://localhost:4444/mcp`
- **Static Files**: `http://localhost:4444/` (serves React widgets)

### Database Setup

```bash
# Apply database migrations
make migration-up

# Create a new migration
make migration-add

# Revert last migration
make migration-down
```

### Testing MCP Tools and Resources

```bash
# List all available MCP Tools
make test-tools

# Verify _meta is present in tools/list response
make test-meta
```

## 📋 Features

### MCP Tools

The server exposes the following MCP Tools:

#### Catalog Tools
- **`catalog_list`**: List products with filtering (category, brand, search term, pagination)
  - Returns structured product data with images, prices, stock, features
  - Supports `shopKey` parameter (required) - use `get_available_sellers` first
- **`get_available_sellers`**: List all available sellers (shops)
  - **IMPORTANT**: Use this tool FIRST to get `shopKey` before calling catalog tools
- **`get_available_categories`**: List all available product categories for a shop
- **`get_available_brands`**: List all available product brands for a shop

#### Product Request Tools
- **`create_request`**: Create a new product discount request
  - Requires: productId, vtexProductId, productName, productImage, productPrice, userEmail, userName, suggestedPrice
  - Optional: sessionId (auto-generated if not provided)
  - Returns: Created request with sessionId in metadata
- **`list_requests`**: List all product requests for a session
  - Optional: sessionId (uses widget sessionId if not provided)
  - Returns: Array of requests with status, prices, and admin comments
- **`open_my_requests`**: Opens the "My Requests" widget view
  - Returns: Widget resource URI and structured content with requests
- **`update_request`**: Update the suggested price of a pending request
  - Requires: requestId, suggestedPrice
- **`delete_request`**: Delete a product request
  - Requires: requestId

### MCP Resources

The server exposes HTML widgets as MCP Resources:

- **`ui://widget/catalog.html`**: Interactive product catalog widget
  - Product cards with images, prices, stock
  - Category and brand filters
  - Price range slider
  - "Quiero un descuento" (Request Discount) functionality
  - Product detail modal
  - Available options widget with suggested prompts
- **`ui://widget/my-requests.html`**: Product requests management widget
  - List of user's discount requests
  - Request status badges (Pending, Accepted, Rejected)
  - Edit suggested price for pending requests
  - View admin accepted price
  - Delete requests
  - Payment button for accepted requests
  - Admin comments for rejected requests

### Frontend Widgets

React widgets built with OpenAI Apps SDK UI:

- **CatalogWidget**: Main product catalog with filters and discount request form
- **MyRequestsView**: Product requests management interface
- **DiscountRequestForm**: Inline form for requesting product discounts
- **ProductDetailModal**: Product details with image carousel
- **AvailableOptionsWidget**: Dynamic context-aware suggested prompts
- **ImageCarousel**: Multi-image carousel component

### Key Features

- **Session Management**: Uses `openai/widgetSessionId` for user session tracking
- **Real-time Updates**: Widgets reactively update when tool outputs change
- **Price Validation**: Ensures suggested prices are valid (0 < price < product price)
- **Request Status Tracking**: Pending, Accepted, Rejected states with admin comments
- **VTEX Integration**: Fetches products, categories, and brands from VTEX e-commerce platform

## 🎨 Feature Showcase

This section demonstrates the key features of the Agentic E-Commerce platform with real-world examples.

### 1. Product Catalog with Discount Requests

**Feature Type**: Interactive Product Catalog Widget

**Description**: Displays an interactive product catalog with filtering capabilities including category dropdown, brand dropdown, and price range slider. Products are displayed in a grid layout with images, prices, stock status, and brand badges. Users can click "Quiero un descuento" (Request Discount) to open an inline form for requesting a discount on a product.

![Catalog Listing with Discount Requests](./docs/images/catalog-listing.png)

**Key Features**:
- Product grid with images, prices, and stock information
- Category and brand filtering
- Price range slider
- "Quiero un descuento" button for each product
- Inline discount request form
- "Mis Solicitudes" button with request count badge
- Available options widget with suggested prompts

### 2. My Requests Management

**Feature Type**: Product Requests Widget

**Description**: Displays all product discount requests for the current user session. Shows request status (Pending, Accepted, Rejected), allows editing suggested prices for pending requests, displays admin accepted prices, and enables payment for accepted requests.

![My Requests View](./docs/images/my-requests.png)

**Key Features**:
- List of all user's discount requests
- Status badges (Pending, Accepted, Rejected)
- Edit suggested price for pending requests
- View admin accepted price
- Delete requests
- Payment button for accepted requests
- Admin comments display for rejected requests
- Context-aware available options widget

### 3. Discount Request Flow

**Feature Type**: Inline Discount Request Form

**Description**: When a user clicks "Quiero un descuento" on a product, an inline form appears below the product card. The form includes fields for email, name, and suggested price. The form validates that the suggested price is greater than 0 and less than the product's current price. On submission, the request is created via the MCP tool `create_request`.

![Discount Request Form](./docs/images/discount-request-form.png)

**Key Features**:
- Inline form (not a modal) for better UX in ChatGPT
- Email and name fields (persisted in localStorage)
- Suggested price input with validation
- Real-time price validation
- Toast notifications for success/error
- Automatic sessionId management

## 🔧 Development

### Adding a New MCP Tool

1. Create tool class in `Server/Catalog/McpTools/` (or appropriate folder)
2. Add `[OpenAiToolMetadata]` attribute with tool metadata
3. Register in `Program.cs` within the global tool registry:
   ```csharp
   var toolMethod = typeof(YourTool).GetMethod(nameof(YourTool.MethodName));
   if (toolMethod != null)
   {
       var metadataAttr = toolMethod.GetCustomAttribute<OpenAiToolMetadataAttribute>();
       var descriptionAttr = toolMethod.GetCustomAttribute<DescriptionAttribute>();
       var toolName = metadataAttr?.ToolName ?? "tool_name";
       globalToolRegistry[toolName] = (typeof(YourTool), toolMethod, toolName, 
           descriptionAttr?.Description ?? "Description");
   }
   ```
4. Register service in `Server/DependencyInjection.cs`:
   ```csharp
   services.AddScoped<YourTool>();
   ```

### MCP Resource Development

MCP Resources return HTML widgets. To add a new resource:

1. Create a resource class in `Server/Catalog/McpResources/` (or appropriate folder)
2. Add `[OpenAiResourceMetadata]` attribute
3. Return `ReadResourceResult` with `TextResourceContents`
4. Register in `Program.cs` similar to tools

### Frontend Widget Development

1. Create React component in `src/Frontend/react-app/src/components/widgets/`
2. Create entry point in `src/Frontend/react-app/src/widgets/`
3. Build frontend: `make build-frontend`
4. Widget HTML is served via MCP Resource

### Code Structure

Each feature follows Vertical Slice Architecture:

```
ProductRequests/
├── Domain/
│   ├── ProductRequest.cs          # Entity
│   └── IProductRequestRepository.cs # Interface
├── Application/
│   ├── Commands/
│   │   ├── CreateProductRequestCommand.cs
│   │   └── CreateProductRequestCommandHandler.cs
│   └── Queries/
│       ├── GetRequestsBySessionIdQuery.cs
│       └── GetRequestsBySessionIdQueryHandler.cs
├── Infrastructure/
│   └── Persistence/
│       └── Repositories/
│           └── ProductRequestRepository.cs
└── Server/
    ├── McpTools/
    │   ├── CreateRequestTool.cs
    │   ├── ListRequestsTool.cs
    │   └── OpenMyRequestsTool.cs
    ├── McpResources/
    │   └── MyRequestsHtmlResource.cs
    └── Endpoints/
        └── RequestsEndpoints.cs
```

### Key Patterns

#### CQRS with MediatR
```csharp
// Command
public record CreateProductRequestCommand(
    Guid ProductId,
    string VtexProductId,
    string ProductName,
    string ProductImage,
    decimal ProductPrice,
    string UserEmail,
    string UserName,
    decimal SuggestedPrice,
    string? SessionId = null
) : IRequest<Guid>;

// Handler
public class CreateProductRequestCommandHandler 
    : IRequestHandler<CreateProductRequestCommand, Guid>
{
    // Implementation
}
```

#### MCP Tool with OpenAI Metadata
```csharp
[OpenAiToolMetadata(
    ToolName = "create_request",
    OutputTemplate = "ui://widget/my-requests.html",
    WidgetAccessible = true,
    ResultCanProduceWidget = true,
    Visibility = "public",
    InvokingMessage = "Creando solicitud...",
    InvokedMessage = "Solicitud creada.")]
public async Task<CallToolResult> CreateRequest(...)
{
    // Returns CallToolResult with structuredContent and _meta
}
```

#### MCP Resource with HTML Widget
```csharp
[OpenAiResourceMetadata(
    Uri = "ui://widget/my-requests.html",
    Title = "HTML widget view of user's product discount requests",
    MimeType = "text/html+skybridge",
    InvokingMessage = "Cargando solicitudes...",
    InvokedMessage = "Solicitudes cargadas.")]
public ReadResourceResult MyRequests(CancellationToken cancellationToken = default)
{
    // Returns ReadResourceResult with HTML content
}
```

#### React Widget with useWidgetProps
```typescript
export const MyRequestsView: React.FC<MyRequestsViewProps> = ({ onBack }) => {
  // Read data from toolOutput using useWidgetProps
  const widgetProps = useWidgetProps<MyRequestsWidgetProps>(() => ({}));
  
  // Resolve requests from structuredContent
  const resolvedRequests = useMemo(() => {
    const structuredContent = widgetProps && 'structuredContent' in widgetProps
      ? (widgetProps as MyRequestsWidgetProps & { structuredContent?: MyRequestsWidgetProps }).structuredContent
      : widgetProps;
    return structuredContent?.requests ?? [];
  }, [widgetProps]);
  
  // Render UI
}
```

## 🧪 Testing

### MCP Tools Testing

```bash
# List all tools
make test-tools

# Verify _meta metadata
make test-meta
```

### Manual Testing

1. **Start the server**: `make aspire` or `make dev-http`
2. **Test MCP endpoint**: Use `curl` or MCP client
   ```bash
   curl -X POST http://localhost:4444/mcp \
     -H "Content-Type: application/json" \
     -d '{"jsonrpc": "2.0", "id": 1, "method": "tools/list", "params": {}}'
   ```
3. **Open widget**: `make open-widget` (opens catalog widget in browser)

## 📊 MCP Protocol Details

### HTTP Transport

The MCP server uses HTTP transport with Server-Sent Events (SSE):

- **Endpoint**: `/mcp`
- **Protocol**: JSON-RPC 2.0 over HTTP
- **Response Format**: SSE (`event: message\ndata: {...}`)

### Tool Metadata (_meta)

All MCP Tools include `_meta` at the root level with:

```json
{
  "_meta": {
    "securitySchemes": [{"type": "noauth"}],
    "openai/outputTemplate": "ui://widget/catalog.html",
    "openai/widgetAccessible": true,
    "openai/resultCanProduceWidget": true,
    "openai/visibility": "public",
    "openai/toolInvocation/invoking": "Ejecutando...",
    "openai/toolInvocation/invoked": "Completado.",
    "openai/widgetSessionId": "session-id-here"
  }
}
```

### Resource Metadata (_meta)

All MCP Resources include `_meta` in the `Meta` property:

```json
{
  "contents": [{
    "uri": "ui://widget/catalog.html",
    "mimeType": "text/html+skybridge",
    "_meta": {
      "openai/outputTemplate": "ui://widget/catalog.html",
      "openai/widgetAccessible": true,
      "openai/resultCanProduceWidget": true,
      "openai/toolInvocation/invoking": "Cargando...",
      "openai/toolInvocation/invoked": "Recurso cargado."
    },
    "text": "<html>...</html>"
  }]
}
```

## 🔐 Configuration

### appsettings.json

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=AgenticEcommerce;Username=postgres;Password=postgres"
  },
  "RabbitMQ": {
    "HostName": "localhost",
    "Port": 5672,
    "UserName": "guest",
    "Password": "guest"
  },
  "VTEX": {
    "ApiKey": "your-api-key",
    "ApiToken": "your-api-token",
    "AccountName": "your-account-name"
  }
}
```

### VTEX Integration

To use VTEX repository:

1. Configure VTEX credentials in `appsettings.json`
2. Pass `shopKey` parameter to all catalog queries/tools
3. Use `get_available_sellers` tool to get valid `shopKey` values

### CORS Configuration

CORS is configured to allow:
- `https://chat.openai.com` (ChatGPT UI)
- `http://localhost:5173` (Vite dev server)
- All origins (for ngrok development)

## 🛠️ Makefile Commands

```bash
make help              # Show all available commands
make build             # Build frontend and backend
make build-frontend    # Build React frontend only
make build-backend     # Build .NET backend only
make install           # Install npm and NuGet dependencies
make clean             # Clean build artifacts
make aspire            # Run all services with Aspire
make up                # Alias for aspire
make dev-http           # Run HTTP server only
make migration-add      # Create a new EF migration
make migration-up       # Apply pending migrations
make migration-down     # Revert last migration
make test-tools         # List all MCP Tools
make test-meta          # Verify _meta in tools/list
make open-widget        # Open catalog widget in browser
```

## 🚧 Roadmap

- [x] **MCP Tools**: Catalog listing, categories, brands, sellers
- [x] **MCP Tools**: Product request creation, listing, updating, deletion
- [x] **MCP Resources**: HTML widgets for catalog and requests
- [x] **React Frontend**: Catalog widget with filters and discount requests
- [x] **React Frontend**: My Requests widget with status management
- [x] **VTEX Integration**: Product repository for VTEX e-commerce platform
- [x] **Session Management**: Widget sessionId tracking
- [x] **OpenAI Metadata**: _meta injection for tools and resources
- [x] **Manual Tool/Resource Registration**: Full control over MCP registration
- [x] **PostgreSQL Persistence**: Entity Framework Core with migrations
- [x] **RabbitMQ Messaging**: Event-driven architecture
- [ ] **Admin Dashboard**: Review and manage product requests
- [ ] **Payment Integration**: Process payments for accepted requests
- [ ] **Redis Caching**: Product catalog caching
- [ ] **Authentication**: User authentication and authorization
- [ ] **Comprehensive Testing**: Unit and integration tests
- [ ] **CI/CD Pipeline**: Automated build and deployment
- [ ] **Monitoring**: Health checks and observability

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add some amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

## 📄 License

[Specify your license here]

## 👥 Authors

[Your name/team]

## 🙏 Acknowledgments

- **Model Context Protocol** team for the MCP specification and SDK
- **OpenAI** for Apps SDK UI and ChatGPT integration
- **.NET Aspire** team for orchestration framework
- **VTEX** for e-commerce platform API
- Reference repository: [rhvivancoeffio/mcp-ecommerce](https://github.com/rhvivancoeffio/mcp-ecommerce)
- All open-source contributors whose libraries make this project possible

## 📚 Additional Resources

- [Model Context Protocol Specification](https://modelcontextprotocol.io/)
- [OpenAI Apps SDK Documentation](https://platform.openai.com/docs/guides/apps-sdk)
- [.NET Aspire Documentation](https://learn.microsoft.com/en-us/dotnet/aspire/)
- [VTEX API Documentation](https://developers.vtex.com/docs)
