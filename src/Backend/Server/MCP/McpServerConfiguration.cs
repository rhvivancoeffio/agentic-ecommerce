using System.Reflection;
using Server.MCP.Attributes;
using Server.Catalog.McpTools;
using Server.Catalog.McpResources;

namespace Server.MCP;

public class McpToolRegistry
{
    public Dictionary<string, (Type Type, MethodInfo Method, string Name, string Description)> Tools { get; } = new();
    public Dictionary<string, (Type Type, MethodInfo Method, string Uri, string Title)> Resources { get; } = new();
}

public static class McpServerConfiguration
{
    public static McpToolRegistry RegisterMcpTools(IServiceProvider serviceProvider)
    {
        var registry = new McpToolRegistry();

        // Register CatalogListTool
        var catalogListToolType = typeof(CatalogListTool);
        var catalogListMethod = catalogListToolType.GetMethod(nameof(CatalogListTool.CatalogList));
        if (catalogListMethod != null)
        {
            var metadata = catalogListToolType.GetCustomAttribute<OpenAiToolMetadataAttribute>();
            var toolName = metadata?.ToolName ?? "catalog_list";
            var description = "Lista productos del catálogo desde VTEX";
            registry.Tools[toolName] = (catalogListToolType, catalogListMethod, toolName, description);
        }

        // Register CatalogHtmlResource
        var catalogHtmlResourceType = typeof(CatalogHtmlResource);
        var catalogResourceMethod = catalogHtmlResourceType.GetMethod(nameof(CatalogHtmlResource.Catalog));
        if (catalogResourceMethod != null)
        {
            var metadata = catalogHtmlResourceType.GetCustomAttribute<OpenAiResourceMetadataAttribute>();
            var uri = metadata?.Uri ?? "ui://widget/catalog.html";
            var title = metadata?.Title ?? "HTML widget view of the product catalog";
            registry.Resources[uri] = (catalogHtmlResourceType, catalogResourceMethod, uri, title);
        }

        return registry;
    }
}
