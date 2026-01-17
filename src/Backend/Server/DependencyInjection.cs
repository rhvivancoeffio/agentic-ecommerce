using Microsoft.Extensions.DependencyInjection;
using Server.Catalog.McpTools;
using Server.Catalog.McpResources;
using Server.Requests.McpTools;
using Server.Requests.McpResources;

namespace Server;

public static class DependencyInjection
{
    public static IServiceCollection AddServerPresentation(this IServiceCollection services)
    {
        // Register Catalog MCP Tools
        services.AddScoped<CatalogListTool>();
        services.AddScoped<GetAvailableSellersTool>();
        services.AddScoped<GetAvailableCategoriesTool>();
        services.AddScoped<GetAvailableBrandsTool>();
        
        // Register Product Requests MCP Tools
        services.AddScoped<ListRequestsTool>();
        services.AddScoped<CreateRequestTool>();
        services.AddScoped<UpdateRequestTool>();
        services.AddScoped<DeleteRequestTool>();
        services.AddScoped<OpenMyRequestsTool>();
        
        // Register MCP Resources
        services.AddScoped<CatalogHtmlResource>();
        services.AddScoped<MyRequestsHtmlResource>();
        
        return services;
    }
}
