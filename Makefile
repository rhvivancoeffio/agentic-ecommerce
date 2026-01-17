.PHONY: help build-frontend build-backend clean install dev dev-http dev-mcp test run-static-server test-tools test-meta open-widget aspire up down migration-add migration-up migration-down

# Variables
FRONTEND_DIR = src/Frontend/react-app
BACKEND_DIR = src/Backend
SERVER_PROJECT = $(BACKEND_DIR)/Server/Server.csproj
APPHOST_PROJECT = aspire/AppHost/AppHost.csproj
STATIC_PORT = 4444

# Default target
help:
	@echo "MCP Ecommerce - Makefile Commands"
	@echo ""
	@echo "Build Commands:"
	@echo "  make build-frontend    - Compilar frontend React a Server/wwwroot/"
	@echo "  make build-backend      - Compilar backend .NET"
	@echo "  make build              - Compilar frontend y backend"
	@echo ""
	@echo "Development Commands:"
	@echo "  make aspire            - Levantar todos los servicios con Aspire (PostgreSQL, RabbitMQ, Server, Worker)"
	@echo "  make up                - Alias de 'make aspire'"
	@echo "  make dev-http           - Ejecutar servidor HTTP (static files) en puerto $(STATIC_PORT)"
	@echo "  make dev-mcp            - Ejecutar servidor MCP (stdio transport)"
	@echo ""
	@echo "Setup Commands:"
	@echo "  make install            - Instalar dependencias (npm y dotnet restore)"
	@echo "  make clean              - Limpiar archivos compilados"
	@echo ""
	@echo "Database Commands:"
	@echo "  make migration-add      - Crear una nueva migración de Entity Framework"
	@echo "  make migration-up       - Aplicar migraciones pendientes"
	@echo "  make migration-down     - Revertir la última migración"
	@echo ""
	@echo "Testing:"
	@echo "  make test               - Ejecutar tests (cuando estén implementados)"
	@echo "  make test-tools          - Listar todos los MCP Tools disponibles"
	@echo "  make test-meta           - Verificar que _meta está presente en tools/list"
	@echo "  make open-widget [URL]   - Abrir Catalog Widget HTML en el navegador"
	@echo "                             URL opcional (ej: make open-widget http://localhost:52000)"
	@echo ""

# Build frontend React
build-frontend:
	@echo "📦 Compilando frontend React..."
	cd $(FRONTEND_DIR) && npm run build
	@echo "📋 Verificando archivos copiados..."
	@echo "   - index.html: $$(test -f $(BACKEND_DIR)/Server/wwwroot/index.html && echo '✅' || echo '❌')"
	@echo "   - assets/: $$(test -d $(BACKEND_DIR)/Server/wwwroot/assets && echo '✅' || echo '❌')"
	@if [ -d "$(FRONTEND_DIR)/public/widgets" ]; then \
		echo "📁 Copiando carpeta widgets desde public/..."; \
		cp -r $(FRONTEND_DIR)/public/widgets $(BACKEND_DIR)/Server/wwwroot/ 2>/dev/null || true; \
	fi
	@echo "✅ Frontend compilado en Server/wwwroot/"

# Build backend .NET
build-backend:
	@echo "🔨 Compilando backend .NET..."
	dotnet build $(SERVER_PROJECT)
	@echo "✅ Backend compilado"

# Build everything
build: build-frontend build-backend
	@echo "✅ Todo compilado"

# Install dependencies
install:
	@echo "📥 Instalando dependencias..."
	cd $(FRONTEND_DIR) && npm install
	dotnet restore
	@echo "✅ Dependencias instaladas"

# Run server (HTTP + MCP)
run:
	@echo "🚀 Iniciando servidor (HTTP + MCP)..."
	@echo "   - HTTP: http://localhost:$(STATIC_PORT)"
	@echo "   - MCP: http://localhost:$(STATIC_PORT)/mcp"
	dotnet run --project $(SERVER_PROJECT)

# Alias for dev (HTTP + MCP server)
dev: run

# Alias for dev (HTTP)
dev-http: dev

# Alias for dev (MCP también funciona)
dev-mcp: dev

# Clean compiled files
clean:
	@echo "🧹 Limpiando archivos compilados..."
	cd $(FRONTEND_DIR) && rm -rf node_modules dist
	cd $(BACKEND_DIR) && find . -type d -name "bin" -exec rm -rf {} + 2>/dev/null || true
	cd $(BACKEND_DIR) && find . -type d -name "obj" -exec rm -rf {} + 2>/dev/null || true
	rm -rf $(BACKEND_DIR)/Server/wwwroot 2>/dev/null || true
	@echo "✅ Limpieza completada"

# Test (placeholder for future tests)
test:
	@echo "🧪 Ejecutando tests..."
	@echo "⚠️  Tests aún no implementados"

# Test MCP Tools (list tools)
test-tools:
	@echo "🧪 Probando MCP Tools..."
	@echo "   Asegúrate de que el servidor esté corriendo (make run)"
	@SERVER_URL="http://localhost:$(STATIC_PORT)" && \
	MCP_ENDPOINT="$$SERVER_URL/mcp" && \
	echo "Obteniendo tools/list..." && \
	curl -s -X POST "$$MCP_ENDPOINT" \
		-H "Content-Type: application/json" \
		-d '{"jsonrpc": "2.0", "id": 1, "method": "tools/list", "params": {}}' | jq '.'

# Test that _meta is present in tools/list response
test-meta:
	@echo "🔍 Verificando que _meta está presente en tools/list..."
	@echo "   Asegúrate de que el servidor esté corriendo (make run)"
	@SERVER_URL="http://localhost:$(STATIC_PORT)" && \
	MCP_ENDPOINT="$$SERVER_URL/mcp" && \
	echo "Obteniendo tools/list..." && \
	RESPONSE=$$(curl -s -X POST "$$MCP_ENDPOINT" \
		-H "Content-Type: application/json" \
		-d '{"jsonrpc": "2.0", "id": 1, "method": "tools/list", "params": {}}') && \
	echo "$$RESPONSE" | jq '.' && \
	HAS_META=$$(echo "$$RESPONSE" | jq -r '.result.tools[]? | select(._meta != null) | .name' 2>/dev/null | wc -l | tr -d ' ') && \
	TOTAL_TOOLS=$$(echo "$$RESPONSE" | jq -r '.result.tools[]?.name' 2>/dev/null | wc -l | tr -d ' ') && \
	if [ "$$HAS_META" -eq "$$TOTAL_TOOLS" ] && [ "$$TOTAL_TOOLS" -gt "0" ]; then \
		echo "✅ Todos los tools ($$TOTAL_TOOLS) tienen _meta"; \
	else \
		echo "❌ Error: Solo $$HAS_META tools tienen _meta (esperado: $$TOTAL_TOOLS)"; \
		exit 1; \
	fi

# Open widget HTML in browser
# Usage: make open-widget [URL=http://localhost:52000]
open-widget:
	@echo "🌐 Abriendo Catalog Widget en el navegador..."
	@echo "   Asegúrate de que el servidor esté corriendo (make run o make aspire)"
	@if [ -n "$(URL)" ]; then \
		echo "   Usando URL proporcionada: $(URL)"; \
		bash scripts/open-catalog-widget.sh "$(URL)"; \
	else \
		echo "   Usando URL por defecto: http://localhost:$(STATIC_PORT)"; \
		echo "   (Puedes pasar una URL personalizada: make open-widget URL=http://localhost:52000)"; \
		bash scripts/open-catalog-widget.sh "http://localhost:$(STATIC_PORT)"; \
	fi

# Watch frontend (development)
watch-frontend:
	@echo "👀 Modo watch para frontend..."
	cd $(FRONTEND_DIR) && npm run dev

# Run Aspire AppHost (orchestrates all services)
aspire:
	@echo "🚀 Iniciando Aspire AppHost..."
	@echo "   Esto levantará:"
	@echo "   - PostgreSQL Database"
	@echo "   - RabbitMQ"
	@echo "   - Server (MCP + API)"
	@echo "   - Worker (Background Jobs)"
	@echo ""
	dotnet run --project $(APPHOST_PROJECT)

# Alias for aspire
up: aspire

# Quick start: build and run HTTP server
start: build-frontend dev-http

# Quick start with Aspire: build and run all services
start-aspire: build aspire

# Database Migration Commands
INFRASTRUCTURE_PROJECT = $(BACKEND_DIR)/Infrastructure/Infrastructure.csproj
STARTUP_PROJECT = $(SERVER_PROJECT)

# Create a new migration
migration-add:
	@echo "📝 Creando nueva migración..."
	@read -p "Nombre de la migración: " name; \
	dotnet ef migrations add $$name \
		--project $(INFRASTRUCTURE_PROJECT) \
		--startup-project $(STARTUP_PROJECT) \
		--context Infrastructure.Persistence.ApplicationDbContext
	@echo "✅ Migración creada"

# Apply pending migrations
migration-up:
	@echo "⬆️  Aplicando migraciones pendientes..."
	dotnet ef database update \
		--project $(INFRASTRUCTURE_PROJECT) \
		--startup-project $(STARTUP_PROJECT) \
		--context Infrastructure.Persistence.ApplicationDbContext
	@echo "✅ Migraciones aplicadas"

# Revert last migration
migration-down:
	@echo "⬇️  Revirtiendo última migración..."
	@read -p "¿Estás seguro de que quieres revertir la última migración? (s/N): " confirm; \
	if [ "$$confirm" = "s" ] || [ "$$confirm" = "S" ]; then \
		dotnet ef database update 0 \
			--project $(INFRASTRUCTURE_PROJECT) \
			--startup-project $(STARTUP_PROJECT) \
			--context Infrastructure.Persistence.ApplicationDbContext; \
		echo "✅ Migración revertida"; \
	else \
		echo "❌ Operación cancelada"; \
	fi
