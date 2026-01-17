#!/bin/bash

# Script para abrir el Catalog Widget HTML en el navegador
# Requiere que el servidor esté corriendo
#
# Uso:
#   ./open-catalog-widget.sh [SERVER_URL]
#
# Ejemplos:
#   ./open-catalog-widget.sh
#   ./open-catalog-widget.sh http://localhost:52000
#   ./open-catalog-widget.sh https://example.com

# Si se pasa un parámetro, usarlo como SERVER_URL
if [ -n "$1" ]; then
    SERVER_URL="$1"
elif [ -n "$SERVER_URL" ]; then
    # Si SERVER_URL está definido como variable de entorno, usarlo
    SERVER_URL="$SERVER_URL"
else
    # Valor por defecto
    SERVER_URL="http://localhost:52000"
fi

MCP_ENDPOINT="$SERVER_URL/mcp"
RESOURCE_URI="ui://widget/catalog.html"

echo "🌐 Obteniendo Catalog Widget desde MCP..."
echo "   Server URL: $SERVER_URL"
echo "   Endpoint: $MCP_ENDPOINT"
echo "   Resource: $RESOURCE_URI"
echo ""

# Inicializar conexión MCP (si es necesario)
echo "1️⃣  Inicializando conexión MCP..."
INIT_RESPONSE=$(curl -s -X POST "$MCP_ENDPOINT" \
    -H "Content-Type: application/json" \
    -d '{
        "jsonrpc": "2.0",
        "id": 1,
        "method": "initialize",
        "params": {
            "protocolVersion": "2024-11-05",
            "capabilities": {},
            "clientInfo": {
                "name": "open-widget-script",
                "version": "1.0.0"
            }
        }
    }')

if [ $? -ne 0 ]; then
    echo "❌ Error: No se pudo conectar al servidor MCP"
    echo "   Asegúrate de que el servidor esté corriendo: make run"
    exit 1
fi

# Leer el recurso
echo "2️⃣  Leyendo recurso '$RESOURCE_URI'..."
RESOURCE_RESPONSE=$(curl -s -X POST "$MCP_ENDPOINT" \
    -H "Content-Type: application/json" \
    -d "{
        \"jsonrpc\": \"2.0\",
        \"id\": 2,
        \"method\": \"resources/read\",
        \"params\": {
            \"uri\": \"$RESOURCE_URI\"
        }
    }")

if [ $? -ne 0 ]; then
    echo "❌ Error: No se pudo leer el recurso"
    exit 1
fi

# Extraer el HTML del contenido
# El formato de respuesta es SSE (Server-Sent Events), necesitamos extraer el JSON del evento "data:"
# Puede haber múltiples líneas "data:", así que tomamos la última que contiene el resultado completo
LAST_DATA_LINE=$(echo "$RESOURCE_RESPONSE" | grep "^data:" | tail -1 | sed 's/^data: //')

if [ -z "$LAST_DATA_LINE" ]; then
    echo "❌ Error: No se encontró ninguna línea 'data:' en la respuesta"
    echo ""
    echo "Respuesta recibida:"
    echo "$RESOURCE_RESPONSE" | head -30
    exit 1
fi

# Extraer el HTML del JSON
HTML_CONTENT=$(echo "$LAST_DATA_LINE" | jq -r '.result.contents[0].text' 2>/dev/null)

if [ -z "$HTML_CONTENT" ] || [ "$HTML_CONTENT" = "null" ]; then
    echo "❌ Error: No se pudo extraer el HTML del recurso"
    echo ""
    echo "Última línea data:"
    echo "$LAST_DATA_LINE" | jq '.' 2>/dev/null || echo "$LAST_DATA_LINE"
    echo ""
    echo "Respuesta completa (primeras 30 líneas):"
    echo "$RESOURCE_RESPONSE" | head -30
    exit 1
fi

# Crear archivo temporal
TEMP_FILE=$(mktemp /tmp/catalog-widget-XXXXXX.html)
echo "$HTML_CONTENT" > "$TEMP_FILE"

echo "✅ HTML obtenido y guardado en: $TEMP_FILE"
echo ""

# Determinar el comando para abrir el navegador según el sistema operativo
if [[ "$OSTYPE" == "darwin"* ]]; then
    # macOS
    echo "3️⃣  Abriendo en navegador (macOS)..."
    open "$TEMP_FILE"
elif [[ "$OSTYPE" == "linux-gnu"* ]]; then
    # Linux
    echo "3️⃣  Abriendo en navegador (Linux)..."
    if command -v xdg-open &> /dev/null; then
        xdg-open "$TEMP_FILE"
    elif command -v gnome-open &> /dev/null; then
        gnome-open "$TEMP_FILE"
    else
        echo "⚠️  No se encontró un comando para abrir el navegador"
        echo "   Abre manualmente: $TEMP_FILE"
        exit 1
    fi
elif [[ "$OSTYPE" == "msys" ]] || [[ "$OSTYPE" == "cygwin" ]]; then
    # Windows
    echo "3️⃣  Abriendo en navegador (Windows)..."
    start "$TEMP_FILE"
else
    echo "⚠️  Sistema operativo no reconocido: $OSTYPE"
    echo "   Abre manualmente: $TEMP_FILE"
    exit 1
fi

echo ""
echo "✅ Widget abierto en el navegador"
echo "   Archivo temporal: $TEMP_FILE"
echo "   (El archivo se mantendrá hasta que lo elimines manualmente)"
