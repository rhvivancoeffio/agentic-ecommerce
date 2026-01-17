using System.ComponentModel;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Server.Helpers;
using Server.MCP.Attributes;
using Server.MCP.Models;

namespace Server.Requests.McpResources;

// Note: Resources are registered manually in Program.cs - no [McpServerResourceType] needed
public sealed class MyRequestsHtmlResource
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public MyRequestsHtmlResource(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    // Note: Resources are registered manually in Program.cs - no [McpServerResource] needed
    [OpenAiResourceMetadata(
        Uri = "ui://widget/my-requests.html",
        Title = "HTML widget view of user's product discount requests",
        MimeType = "text/html+skybridge",
        InvokingMessage = "Cargando solicitudes...",
        InvokedMessage = "Solicitudes cargadas.")]
    public Server.MCP.Models.ReadResourceResult MyRequests(CancellationToken cancellationToken = default)
    {
        // Obtener la URL base del servidor desde HttpContext
        var httpContext = _httpContextAccessor.HttpContext;
        var baseUrl = httpContext != null 
            ? $"https://{httpContext.Request.Host}"
            : "https://localhost:4444";

        // Encontrar los archivos compilados con hash
        var productRequestsJs = StaticFileHelper.GetWidgetJsPath("product-requests");
        var productRequestsCss = StaticFileHelper.GetAssetCssPath("product-requests");
        var indexCss = StaticFileHelper.GetAssetCssPath("index");

        // Construir URLs absolutas
        var productRequestsJsUrl = $"{baseUrl}{productRequestsJs}";
        var productRequestsCssUrl = $"{baseUrl}{productRequestsCss}";
        var indexCssUrl = $"{baseUrl}{indexCss}";
        
        // Construir los links CSS
        var cssLinksHtml = $"<link rel=\"stylesheet\" href=\"{productRequestsCssUrl}\"><link rel=\"stylesheet\" href=\"{indexCssUrl}\">";

        var htmlContent = $"<!DOCTYPE html><html lang=\"en\" data-theme=\"light\"><head><meta charset=\"UTF-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\"><title>My Requests Widget</title>{cssLinksHtml}</head><body><div id=\"root\"></div><script type=\"module\" src=\"{productRequestsJsUrl}\"></script></body></html>";

        // Crear metadata para OpenAI
        var meta = new Dictionary<string, object>
        {
            ["openai/outputTemplate"] = "ui://widget/my-requests.html",
            ["openai/widgetAccessible"] = true,
            ["openai/resultCanProduceWidget"] = true,
            ["openai/toolInvocation/invoking"] = "Cargando solicitudes...",
            ["openai/toolInvocation/invoked"] = "Solicitudes cargadas."
        };

        // Retornar ReadResourceResult con TextResourceContents (modelo personalizado)
        return new Server.MCP.Models.ReadResourceResult
        {
            Contents = new List<Server.MCP.Models.TextResourceContents>
            {
                new Server.MCP.Models.TextResourceContents
                {
                    Uri = "ui://widget/my-requests.html",
                    MimeType = "text/html+skybridge",
                    Text = htmlContent,
                    Meta = meta
                }
            }
        };
    }
}
