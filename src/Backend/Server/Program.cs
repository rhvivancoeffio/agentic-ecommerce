using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.HttpOverrides;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.AspNetCore;
using Application;
using Infrastructure;
using Server;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Reflection;
using System.Collections.Concurrent;
using Server.Catalog.McpTools;
using Server.Catalog.McpResources;
using Server.Catalog.Endpoints;
using Server.Requests.Endpoints;
using Server.Requests.McpTools;
using Server.Requests.McpResources;
using Server.MCP.Attributes;
using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using Infrastructure.Persistence.Seeds;
using Domain.Entities;

var builder = WebApplication.CreateBuilder(args);

// Configure all logs to go to stderr (stdout is used for the MCP protocol messages).
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

// Add Application and Infrastructure layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Add HttpContextAccessor for MCP handlers
builder.Services.AddHttpContextAccessor();


// Add Server Presentation layer (MCP Tools and Resources)
builder.Services.AddServerPresentation();

// Track initialized sessions to avoid duplicate tool/resource registration
var initializedSessions = new ConcurrentDictionary<string, bool>();

// Global registries for MCP tools and resources (shared across all sessions)
// These are used to store the MethodInfo and Type for tools/resources
// The actual instances are created per request within a scope
var globalToolRegistry = new ConcurrentDictionary<string, (Type Type, MethodInfo Method, string Name, string Description)>(StringComparer.OrdinalIgnoreCase);
var globalResourceRegistry = new ConcurrentDictionary<string, (Type Type, MethodInfo Method, string Uri, string? Title, string MimeType)>(StringComparer.OrdinalIgnoreCase);

// Initialize tool registry once at startup
var catalogToolMethod = typeof(CatalogListTool).GetMethod(nameof(CatalogListTool.CatalogList));
if (catalogToolMethod != null)
{
    var metadataAttr = catalogToolMethod.GetCustomAttribute<OpenAiToolMetadataAttribute>();
    var descriptionAttr = catalogToolMethod.GetCustomAttribute<DescriptionAttribute>();
    var toolName = metadataAttr?.ToolName ?? "catalog_list";
    globalToolRegistry[toolName] = (typeof(CatalogListTool), catalogToolMethod, toolName, 
        descriptionAttr?.Description ?? "Lista productos del catálogo desde VTEX");
}

// Register GetAvailableSellersTool
var getAvailableSellersToolMethod = typeof(GetAvailableSellersTool).GetMethod(nameof(GetAvailableSellersTool.GetAvailableSellers));
if (getAvailableSellersToolMethod != null)
{
    var metadataAttr = getAvailableSellersToolMethod.GetCustomAttribute<OpenAiToolMetadataAttribute>();
    var descriptionAttr = getAvailableSellersToolMethod.GetCustomAttribute<DescriptionAttribute>();
    var toolName = metadataAttr?.ToolName ?? "get_available_sellers";
    globalToolRegistry[toolName] = (typeof(GetAvailableSellersTool), getAvailableSellersToolMethod, toolName, 
        descriptionAttr?.Description ?? "Retrieves a list of all available sellers (shops) in the system");
}

// Register GetAvailableCategoriesTool
var getAvailableCategoriesToolMethod = typeof(GetAvailableCategoriesTool).GetMethod(nameof(GetAvailableCategoriesTool.GetAvailableCategories));
if (getAvailableCategoriesToolMethod != null)
{
    var metadataAttr = getAvailableCategoriesToolMethod.GetCustomAttribute<OpenAiToolMetadataAttribute>();
    var descriptionAttr = getAvailableCategoriesToolMethod.GetCustomAttribute<DescriptionAttribute>();
    var toolName = metadataAttr?.ToolName ?? "get_available_categories";
    globalToolRegistry[toolName] = (typeof(GetAvailableCategoriesTool), getAvailableCategoriesToolMethod, toolName, 
        descriptionAttr?.Description ?? "Retrieves a list of all available categories for a specific seller");
}

// Register GetAvailableBrandsTool
var getAvailableBrandsToolMethod = typeof(GetAvailableBrandsTool).GetMethod(nameof(GetAvailableBrandsTool.GetAvailableBrands));
if (getAvailableBrandsToolMethod != null)
{
    var metadataAttr = getAvailableBrandsToolMethod.GetCustomAttribute<OpenAiToolMetadataAttribute>();
    var descriptionAttr = getAvailableBrandsToolMethod.GetCustomAttribute<DescriptionAttribute>();
    var toolName = metadataAttr?.ToolName ?? "get_available_brands";
    globalToolRegistry[toolName] = (typeof(GetAvailableBrandsTool), getAvailableBrandsToolMethod, toolName, 
        descriptionAttr?.Description ?? "Retrieves a list of all available brands for a specific seller");
}

// Register Product Requests tools
var listRequestsToolMethod = typeof(ListRequestsTool).GetMethod(nameof(ListRequestsTool.ListRequests));
if (listRequestsToolMethod != null)
{
    var metadataAttr = listRequestsToolMethod.GetCustomAttribute<OpenAiToolMetadataAttribute>();
    var descriptionAttr = listRequestsToolMethod.GetCustomAttribute<DescriptionAttribute>();
    var toolName = metadataAttr?.ToolName ?? "list_requests";
    globalToolRegistry[toolName] = (typeof(ListRequestsTool), listRequestsToolMethod, toolName, 
        descriptionAttr?.Description ?? "Lists all product discount requests for a given session ID");
}

var createRequestToolMethod = typeof(CreateRequestTool).GetMethod(nameof(CreateRequestTool.CreateRequest));
if (createRequestToolMethod != null)
{
    var metadataAttr = createRequestToolMethod.GetCustomAttribute<OpenAiToolMetadataAttribute>();
    var descriptionAttr = createRequestToolMethod.GetCustomAttribute<DescriptionAttribute>();
    var toolName = metadataAttr?.ToolName ?? "create_request";
    globalToolRegistry[toolName] = (typeof(CreateRequestTool), createRequestToolMethod, toolName, 
        descriptionAttr?.Description ?? "Creates a new product discount request");
}

var updateRequestToolMethod = typeof(UpdateRequestTool).GetMethod(nameof(UpdateRequestTool.UpdateRequest));
if (updateRequestToolMethod != null)
{
    var metadataAttr = updateRequestToolMethod.GetCustomAttribute<OpenAiToolMetadataAttribute>();
    var descriptionAttr = updateRequestToolMethod.GetCustomAttribute<DescriptionAttribute>();
    var toolName = metadataAttr?.ToolName ?? "update_request";
    globalToolRegistry[toolName] = (typeof(UpdateRequestTool), updateRequestToolMethod, toolName, 
        descriptionAttr?.Description ?? "Updates the suggested price of a product discount request");
}

var deleteRequestToolMethod = typeof(DeleteRequestTool).GetMethod(nameof(DeleteRequestTool.DeleteRequest));
if (deleteRequestToolMethod != null)
{
    var metadataAttr = deleteRequestToolMethod.GetCustomAttribute<OpenAiToolMetadataAttribute>();
    var descriptionAttr = deleteRequestToolMethod.GetCustomAttribute<DescriptionAttribute>();
    var toolName = metadataAttr?.ToolName ?? "delete_request";
    globalToolRegistry[toolName] = (typeof(DeleteRequestTool), deleteRequestToolMethod, toolName, 
        descriptionAttr?.Description ?? "Deletes a product discount request by its unique identifier");
}

// Register OpenMyRequestsTool
var openMyRequestsToolMethod = typeof(OpenMyRequestsTool).GetMethod(nameof(OpenMyRequestsTool.OpenMyRequests));
if (openMyRequestsToolMethod != null)
{
    var metadataAttr = openMyRequestsToolMethod.GetCustomAttribute<OpenAiToolMetadataAttribute>();
    var descriptionAttr = openMyRequestsToolMethod.GetCustomAttribute<DescriptionAttribute>();
    var toolName = metadataAttr?.ToolName ?? "open_my_requests";
    globalToolRegistry[toolName] = (typeof(OpenMyRequestsTool), openMyRequestsToolMethod, toolName, 
        descriptionAttr?.Description ?? "Opens a widget view showing all product discount requests for the current session");
}

// Initialize resource registry once at startup
var catalogResourceMethod = typeof(CatalogHtmlResource).GetMethod(nameof(CatalogHtmlResource.Catalog));
if (catalogResourceMethod != null)
{
    var metadataAttr = catalogResourceMethod.GetCustomAttribute<OpenAiResourceMetadataAttribute>();
    var uri = metadataAttr?.Uri ?? "ui://widget/catalog.html";
    var title = metadataAttr?.Title ?? "HTML widget view of the product catalog";
    var mimeType = metadataAttr?.MimeType ?? "text/html+skybridge";
    globalResourceRegistry[uri] = (typeof(CatalogHtmlResource), catalogResourceMethod, uri, title, mimeType);
}

// Register MyRequestsHtmlResource
var myRequestsResourceMethod = typeof(MyRequestsHtmlResource).GetMethod(nameof(MyRequestsHtmlResource.MyRequests));
if (myRequestsResourceMethod != null)
{
    var metadataAttr = myRequestsResourceMethod.GetCustomAttribute<OpenAiResourceMetadataAttribute>();
    var uri = metadataAttr?.Uri ?? "ui://widget/my-requests.html";
    var title = metadataAttr?.Title ?? "HTML widget view of user's product discount requests";
    var mimeType = metadataAttr?.MimeType ?? "text/html+skybridge";
    globalResourceRegistry[uri] = (typeof(MyRequestsHtmlResource), myRequestsResourceMethod, uri, title, mimeType);
}

// Configure MCP Server with custom ListToolsHandler to add metadata
builder.Services.AddMcpServer()
    .WithHttpTransport(options =>
    {
        // Configure custom handlers to add _meta
        options.ConfigureSessionOptions = async (httpContext, mcpOptions, cancellationToken) =>
        {
            // Get IServiceScopeFactory to create scopes in handlers
            var serviceScopeFactory = httpContext.RequestServices.GetRequiredService<IServiceScopeFactory>();
            
            // Generate a unique session ID from connection info
            var sessionId = $"{httpContext.Connection.Id}_{httpContext.Connection.RemoteIpAddress}";
            
            mcpOptions.Handlers ??= new();
            
            // Helper function to build InputSchema from method parameters
            JsonObject BuildInputSchema(MethodInfo method)
            {
                var schema = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject(),
                    ["required"] = new JsonArray()
                };
                
                var properties = schema["properties"] as JsonObject;
                var required = schema["required"] as JsonArray;
                
                foreach (var param in method.GetParameters())
                {
                    // Skip CancellationToken parameters
                    if (param.ParameterType == typeof(CancellationToken))
                        continue;
                    
                    var paramSchema = new JsonObject();
                    var descriptionAttr = param.GetCustomAttribute<DescriptionAttribute>();
                    
                    var paramType = param.ParameterType;
                    var underlyingType = Nullable.GetUnderlyingType(paramType);
                    var actualType = underlyingType ?? paramType;
                    
                    // Handle arrays
                    if (actualType.IsArray)
                    {
                        paramSchema["type"] = "array";
                        var elementType = actualType.GetElementType();
                        
                        // Handle Guid[] arrays
                        if (elementType == typeof(Guid))
                        {
                            paramSchema["items"] = new JsonObject { ["type"] = "string" };
                        }
                        // Handle arrays of complex types (like CartItemInput[])
                        else if (elementType != null && elementType != typeof(string) && elementType != typeof(int) && elementType != typeof(decimal))
                        {
                            paramSchema["items"] = BuildObjectSchema(elementType);
                        }
                        else
                        {
                            // Fallback for other array types
                            paramSchema["items"] = new JsonObject { ["type"] = "string" };
                        }
                    }
                    // Handle basic types
                    else if (actualType == typeof(string))
                    {
                        paramSchema["type"] = "string";
                    }
                    else if (actualType == typeof(int))
                    {
                        paramSchema["type"] = "integer";
                    }
                    else if (actualType == typeof(decimal))
                    {
                        paramSchema["type"] = "number";
                    }
                    else if (actualType == typeof(bool))
                    {
                        paramSchema["type"] = "boolean";
                    }
                    else if (actualType == typeof(Guid))
                    {
                        paramSchema["type"] = "string";
                    }
                    // Handle complex types (records, classes)
                    else if (actualType.IsClass || (actualType.IsValueType && !actualType.IsPrimitive))
                    {
                        paramSchema = BuildObjectSchema(actualType);
                    }
                    else
                    {
                        paramSchema["type"] = "string"; // Default fallback
                    }
                    
                    if (descriptionAttr != null && !string.IsNullOrEmpty(descriptionAttr.Description))
                    {
                        paramSchema["description"] = descriptionAttr.Description;
                    }
                    
                    properties![param.Name!] = paramSchema;
                    
                    // Add to required if not nullable and no default value
                    if (underlyingType != null || param.HasDefaultValue)
                    {
                        // Nullable or has default value - not required
                    }
                    else
                    {
                        required!.Add(param.Name!);
                    }
                }
                
                return schema;
            }
            
            // Helper function to build schema for complex objects (records, classes)
            JsonObject BuildObjectSchema(Type objectType)
            {
                var objectSchema = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject(),
                    ["required"] = new JsonArray()
                };
                
                var props = objectSchema["properties"] as JsonObject;
                var req = objectSchema["required"] as JsonArray;
                
                // Get properties from the type (works for records and classes)
                var properties = objectType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
                
                foreach (var prop in properties)
                {
                    var propSchema = new JsonObject();
                    var propType = prop.PropertyType;
                    var underlyingPropType = Nullable.GetUnderlyingType(propType);
                    var actualPropType = underlyingPropType ?? propType;
                    
                    // Map property types to JSON schema types
                    if (actualPropType == typeof(string))
                    {
                        propSchema["type"] = "string";
                    }
                    else if (actualPropType == typeof(int))
                    {
                        propSchema["type"] = "integer";
                    }
                    else if (actualPropType == typeof(decimal))
                    {
                        propSchema["type"] = "number";
                    }
                    else if (actualPropType == typeof(bool))
                    {
                        propSchema["type"] = "boolean";
                    }
                    else if (actualPropType == typeof(Guid))
                    {
                        propSchema["type"] = "string";
                    }
                    else if (actualPropType == typeof(Dictionary<string, string>))
                    {
                        propSchema["type"] = "object";
                        propSchema["additionalProperties"] = new JsonObject { ["type"] = "string" };
                    }
                    else
                    {
                        propSchema["type"] = "string"; // Fallback
                    }
                    
                    props![prop.Name!] = propSchema;
                    
                    // Add to required if not nullable
                    if (underlyingPropType == null)
                    {
                        // For records, constructor parameters without defaults are required
                        // For classes, non-nullable properties are required
                        if (actualPropType.IsValueType && actualPropType != typeof(bool))
                        {
                            req!.Add(prop.Name!);
                        }
                        else if (!actualPropType.IsValueType)
                        {
                            // For reference types, check if they have default values
                            try
                            {
                                var instance = Activator.CreateInstance(objectType);
                                var defaultValue = prop.GetValue(instance);
                                if (defaultValue == null)
                                {
                                    req!.Add(prop.Name!);
                                }
                            }
                            catch
                            {
                                // If we can't create instance, assume required for non-nullable reference types
                                req!.Add(prop.Name!);
                            }
                        }
                    }
                }
                
                return objectSchema;
            }
            
            // Helper function to build Tool object manually
            Tool BuildTool(string name, string description, MethodInfo method, JsonObject? metadata = null)
            {
                var inputSchema = BuildInputSchema(method);
                
                // Convert JsonObject to JsonElement for InputSchema
                var inputSchemaJson = inputSchema.ToJsonString();
                var inputSchemaElement = JsonSerializer.Deserialize<JsonElement>(inputSchemaJson);
                
                var tool = new Tool
                {
                    Name = name,
                    Description = description,
                    InputSchema = inputSchemaElement
                };
                
                // Add _meta if provided
                if (metadata != null)
                {
                    // Serialize tool to JSON, add _meta, and deserialize back
                    var toolJson = JsonSerializer.Serialize(tool);
                    var toolNode = JsonNode.Parse(toolJson) as JsonObject;
                    if (toolNode != null)
                    {
                        toolNode["_meta"] = metadata;
                        var modifiedTool = JsonSerializer.Deserialize<Tool>(
                            toolNode.ToJsonString(), 
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        if (modifiedTool != null)
                        {
                            return modifiedTool;
                        }
                    }
                }
                
                return tool;
            }
            
            // Configure ListToolsHandler to build tools manually from registry
            mcpOptions.Handlers.ListToolsHandler = async (request, ct) =>
            {
                // Create a new scope using IServiceScopeFactory (HttpContext may be disposed)
                using var scope = serviceScopeFactory.CreateScope();
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
                
                // Use global registry
                var registry = globalToolRegistry;
                
                var toolList = new List<Tool>();
                
                logger.LogInformation("[ListToolsHandler] Processing {Count} tools from registry", registry.Count);
                
                foreach (var (toolName, (toolType, method, name, desc)) in registry)
                {
                    // Get metadata for this tool
                    var metadataAttr = method.GetCustomAttribute<OpenAiToolMetadataAttribute>();
                    JsonObject? metadata = null;

                    if (metadataAttr != null)
                    {
                        metadata = new JsonObject
                        {
                            ["securitySchemes"] = JsonNode.Parse(JsonSerializer.Serialize(new[] { new { type = "noauth" } })),
                            ["openai/outputTemplate"] = metadataAttr.OutputTemplate ?? "",
                            ["openai/widgetAccessible"] = metadataAttr.WidgetAccessible,
                            ["openai/resultCanProduceWidget"] = metadataAttr.ResultCanProduceWidget,
                            ["openai/visibility"] = metadataAttr.Visibility ?? "public",
                            ["openai/toolInvocation/invoking"] = metadataAttr.InvokingMessage ?? "",
                            ["openai/toolInvocation/invoked"] = metadataAttr.InvokedMessage ?? ""
                        };
                    }
                    
                    // Build tool manually
                    var tool = BuildTool(name, desc, method, metadata);
                    toolList.Add(tool);
                    
                    logger.LogInformation("[ListToolsHandler] Added tool '{ToolName}' {WithMeta}", toolName, metadata != null ? "with _meta" : "without _meta");
                }
                
                logger.LogInformation("[ListToolsHandler] Returning {Count} unique tools", toolList.Count);
                return new ListToolsResult { Tools = toolList };
            };
            
            // Configure CallToolHandler to execute tools manually
            mcpOptions.Handlers.CallToolHandler = async (request, ct) =>
            {
                // Create a new scope using IServiceScopeFactory (HttpContext may be disposed)
                using var scope = serviceScopeFactory.CreateScope();
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
                
                if (request.Params?.Name == null)
                {
                    throw new InvalidOperationException("Missing tool name");
                }
                
                var toolName = request.Params.Name;
                
                // Use global registry
                var registry = globalToolRegistry;
                
                if (!registry.TryGetValue(toolName, out var toolInfo))
                {
                    throw new InvalidOperationException($"Unknown tool: '{toolName}'");
                }
                
                var (toolType, method, _, _) = toolInfo;
                
                // Create a new instance of the tool from DI (within the handler's scope)
                var instance = scope.ServiceProvider.GetRequiredService(toolType);
                
                // Get arguments from request
                var args = request.Params.Arguments ?? new Dictionary<string, JsonElement>();
                
                // Build parameter array for method invocation
                var parameters = method.GetParameters();
                var paramValues = new object?[parameters.Length];
                
                for (int i = 0; i < parameters.Length; i++)
                {
                    var param = parameters[i];
                    
                    // Handle special parameters
                    if (param.ParameterType == typeof(CancellationToken))
                    {
                        paramValues[i] = ct;
                        continue;
                    }
                    
                    // Get value from arguments
                    if (args.TryGetValue(param.Name!, out var argValue))
                    {
                        var paramType = param.ParameterType;
                        var underlyingType = Nullable.GetUnderlyingType(paramType);
                        var actualType = underlyingType ?? paramType;
                        
                        // Convert JsonElement to parameter type
                        if (argValue.ValueKind == JsonValueKind.Null)
                        {
                            paramValues[i] = param.ParameterType.IsValueType && Nullable.GetUnderlyingType(param.ParameterType) == null
                                ? Activator.CreateInstance(param.ParameterType)
                                : null;
                        }
                        else if (actualType == typeof(string))
                        {
                            paramValues[i] = argValue.GetString();
                        }
                        else if (actualType == typeof(int))
                        {
                            paramValues[i] = argValue.GetInt32();
                        }
                        else if (actualType == typeof(decimal))
                        {
                            paramValues[i] = argValue.GetDecimal();
                        }
                        else if (actualType == typeof(bool))
                        {
                            paramValues[i] = argValue.GetBoolean();
                        }
                        else if (actualType == typeof(Guid))
                        {
                            // Handle Guid conversion from string
                            var guidString = argValue.GetString();
                            if (!string.IsNullOrEmpty(guidString) && Guid.TryParse(guidString, out var guid))
                            {
                                paramValues[i] = guid;
                            }
                            else
                            {
                                logger.LogWarning("[CallToolHandler] Invalid Guid format for parameter '{ParamName}': {Value}", param.Name, guidString);
                                throw new ArgumentException($"Invalid Guid format for parameter '{param.Name}': {guidString}");
                            }
                        }
                        else if (actualType == typeof(Guid[]))
                        {
                            var guidStrings = argValue.EnumerateArray().Select(e => e.GetString()).Where(s => !string.IsNullOrEmpty(s)).ToArray();
                            paramValues[i] = guidStrings.Select(Guid.Parse).ToArray();
                        }
                        else
                        {
                            // For objects, arrays, and other types, deserialize directly
                            paramValues[i] = JsonSerializer.Deserialize(argValue, param.ParameterType);
                        }
                    }
                    else if (param.HasDefaultValue)
                    {
                        paramValues[i] = param.DefaultValue;
                    }
                    else if (param.ParameterType.IsValueType && Nullable.GetUnderlyingType(param.ParameterType) == null)
                    {
                        paramValues[i] = Activator.CreateInstance(param.ParameterType);
                    }
                    else
                    {
                        paramValues[i] = null;
                    }
                }
                
                // Log parameter values for debugging
                logger.LogInformation("[CallToolHandler] Executing tool '{ToolName}' with parameters:", toolName);
                for (int i = 0; i < parameters.Length; i++)
                {
                    var param = parameters[i];
                    if (param.ParameterType != typeof(CancellationToken))
                    {
                        logger.LogInformation("  {ParamName} ({ParamType}): {Value}", 
                            param.Name, 
                            param.ParameterType.Name, 
                            paramValues[i]?.ToString() ?? "null");
                    }
                }
                
                // Invoke method
                var result = method.Invoke(instance, paramValues);
                
                // Handle async methods and convert custom CallToolResult to SDK CallToolResult
                Server.MCP.Models.CallToolResult? customResult = null;
                
                if (result is Task<Server.MCP.Models.CallToolResult> taskResult)
                {
                    customResult = await taskResult;
                }
                else if (result is Server.MCP.Models.CallToolResult directResult)
                {
                    customResult = directResult;
                }
                else
                {
                    throw new InvalidOperationException($"Tool '{toolName}' returned unexpected result type");
                }
                
                // Convert custom CallToolResult to SDK CallToolResult
                var contentList = new List<ContentBlock>();
                foreach (var c in customResult.Content)
                {
                    contentList.Add(new TextContentBlock { Text = c.Text });
                }
                
                // Build the base result
                var sdkResult = new CallToolResult
                {
                    Content = contentList,
                    IsError = false
                };
                
                // Serialize the SDK result to JSON and add structuredContent and _meta at root
                var resultJson = JsonSerializer.Serialize(sdkResult);
                var resultNode = JsonNode.Parse(resultJson) as JsonObject;
                
                if (resultNode != null)
                {
                    // Add structuredContent at root if present
                    if (customResult.StructuredContent != null)
                    {
                        if (customResult.StructuredContent is JsonObject jsonObject)
                        {
                            resultNode["structuredContent"] = jsonObject;
                        }
                        else
                        {
                            resultNode["structuredContent"] = JsonSerializer.SerializeToNode(customResult.StructuredContent);
                        }
                    }
                    
                    // Add _meta at root if present
                    if (customResult.Meta.Count > 0)
                    {
                        resultNode["_meta"] = JsonSerializer.SerializeToNode(customResult.Meta);
                    }
                    
                    // Deserialize back to CallToolResult
                    var finalResult = JsonSerializer.Deserialize<CallToolResult>(
                        resultNode.ToJsonString(), 
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    
                    if (finalResult != null)
                    {
                        return finalResult;
                    }
                }
                
                return sdkResult;
            };
            
            // Helper function to build Resource object manually
            Resource BuildResource(string uri, string? title, string mimeType, JsonObject? metadata = null)
            {
                var resource = new Resource
                {
                    Uri = uri,
                    Name = title ?? uri.Split('/').Last(),
                    MimeType = mimeType,
                    Description = title ?? string.Empty
                };
                
                // Add _meta if provided
                if (metadata != null)
                {
                    // Serialize resource to JSON, add _meta, and deserialize back
                    var resourceJson = JsonSerializer.Serialize(resource);
                    var resourceNode = JsonNode.Parse(resourceJson) as JsonObject;
                    if (resourceNode != null)
                    {
                        resourceNode["_meta"] = metadata;
                        var modifiedResource = JsonSerializer.Deserialize<Resource>(
                            resourceNode.ToJsonString(), 
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        if (modifiedResource != null)
                        {
                            return modifiedResource;
                        }
                    }
                }
                
                return resource;
            }
            
            // Configure ListResourcesHandler to build resources manually from registry
            mcpOptions.Handlers.ListResourcesHandler = async (request, ct) =>
            {
                // Create a new scope using IServiceScopeFactory (HttpContext may be disposed)
                using var scope = serviceScopeFactory.CreateScope();
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
                
                // Use global registry
                var registry = globalResourceRegistry;
                
                var resourceList = new List<Resource>();
                
                logger.LogInformation("[ListResourcesHandler] Processing {Count} resources from registry", registry.Count);
                
                foreach (var (uri, (resourceType, method, resourceUri, title, mimeType)) in registry)
                {
                    // Get metadata from attribute
                    var metadataAttr = method.GetCustomAttribute<OpenAiResourceMetadataAttribute>();
                    JsonObject? metadata = null;
                    
                    if (metadataAttr != null)
                    {
                        metadata = new JsonObject
                        {
                            ["openai/outputTemplate"] = metadataAttr.Uri ?? "",
                            ["openai/toolInvocation/invoking"] = metadataAttr.InvokingMessage ?? "",
                            ["openai/toolInvocation/invoked"] = metadataAttr.InvokedMessage ?? ""
                        };
                    }
                    
                    // Build resource manually
                    var resource = BuildResource(resourceUri, title, mimeType, metadata);
                    resourceList.Add(resource);
                    
                    logger.LogInformation("[ListResourcesHandler] Added resource '{ResourceUri}' {WithMeta}", resourceUri, metadata != null ? "with _meta" : "without _meta");
                }
                
                logger.LogInformation("[ListResourcesHandler] Returning {Count} unique resources", resourceList.Count);
                return new ListResourcesResult { Resources = resourceList };
            };
            
            // Configure ReadResourceHandler to execute resources manually
            mcpOptions.Handlers.ReadResourceHandler = async (request, ct) =>
            {
                // Create a new scope using IServiceScopeFactory (HttpContext may be disposed)
                using var scope = serviceScopeFactory.CreateScope();
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
                
                if (request.Params?.Uri == null)
                {
                    throw new InvalidOperationException("Missing resource URI");
                }
                
                var resourceUri = request.Params.Uri;
                
                // Use global registry
                var registry = globalResourceRegistry;
                
                if (!registry.TryGetValue(resourceUri, out var resourceInfo))
                {
                    throw new InvalidOperationException($"Unknown resource: '{resourceUri}'");
                }
                
                var (resourceType, method, _, _, _) = resourceInfo;
                
                // Create a new instance of the resource from DI (within the handler's scope)
                var instance = scope.ServiceProvider.GetRequiredService(resourceType);
                
                // Build parameter array for method invocation
                var parameters = method.GetParameters();
                var paramValues = new object?[parameters.Length];
                
                for (int i = 0; i < parameters.Length; i++)
                {
                    var param = parameters[i];
                    
                    // Handle special parameters
                    if (param.ParameterType == typeof(CancellationToken))
                    {
                        paramValues[i] = ct;
                        continue;
                    }
                    
                    // Resources typically don't have other parameters, but handle defaults
                    if (param.HasDefaultValue)
                    {
                        paramValues[i] = param.DefaultValue;
                    }
                    else if (param.ParameterType.IsValueType && Nullable.GetUnderlyingType(param.ParameterType) == null)
                    {
                        paramValues[i] = Activator.CreateInstance(param.ParameterType);
                    }
                    else
                    {
                        paramValues[i] = null;
                    }
                }
                
                // Invoke method
                logger.LogInformation("[ReadResourceHandler] Executing resource '{ResourceUri}'", resourceUri);
                var result = method.Invoke(instance, paramValues);
                
                // Handle async methods and convert custom ReadResourceResult to SDK ReadResourceResult
                Server.MCP.Models.ReadResourceResult? customResult = null;
                
                if (result is Task<Server.MCP.Models.ReadResourceResult> taskResult)
                {
                    customResult = await taskResult;
                }
                else if (result is Server.MCP.Models.ReadResourceResult directResult)
                {
                    customResult = directResult;
                }
                else
                {
                    throw new InvalidOperationException($"Resource '{resourceUri}' returned unexpected result type");
                }
                
                // Convert custom ReadResourceResult to SDK ReadResourceResult
                var contentsList = new List<ResourceContents>();
                foreach (var c in customResult.Contents)
                {
                    var resourceContent = new TextResourceContents
                    {
                        Uri = c.Uri,
                        MimeType = c.MimeType,
                        Text = c.Text
                    };
                    
                    // Add _meta if present
                    if (c.Meta.Count > 0)
                    {
                        var contentJson = JsonSerializer.Serialize(resourceContent);
                        var contentNode = JsonNode.Parse(contentJson) as JsonObject;
                        if (contentNode != null)
                        {
                            contentNode["_meta"] = JsonSerializer.SerializeToNode(c.Meta);
                            var deserialized = JsonSerializer.Deserialize<TextResourceContents>(contentNode.ToJsonString());
                            if (deserialized != null)
                            {
                                resourceContent = deserialized;
                            }
                        }
                    }
                    
                    contentsList.Add(resourceContent);
                }
                
                return new ReadResourceResult { Contents = contentsList };
            };
        };
    });

// Add CORS for ChatGPT UI and ngrok
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowChatGPT", policy =>
    {
        policy.WithOrigins("https://chat.openai.com", "http://localhost:5173")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
    
    // Allow all origins for ngrok (development only)
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Health Checks
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrEmpty(connectionString))
{
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<Infrastructure.Persistence.ApplicationDbContext>();
}
else
{
    builder.Services.AddHealthChecks();
}

var app = builder.Build();

// Use forwarded headers middleware
app.UseForwardedHeaders();

// Enable CORS
app.UseCors("AllowAll");

app.UseRouting();

// Serve static files from wwwroot
app.UseStaticFiles();

// Map Minimal API endpoints
app.MapCatalogEndpoints();
app.MapRequestsEndpoints();

// Map Controllers (for API endpoints if needed)
app.MapControllers();

// Health Check endpoints
app.MapHealthChecks("/health");

// Mount MCP Server on HTTP endpoint
app.MapMcp("/mcp");

// Default route to serve index.html (fallback for SPA)
app.MapFallbackToFile("index.html");

// Wait for database to be ready and apply migrations
await ApplyMigrationsWithRetryAsync(app);

await app.RunAsync();

// Helper function to wait for database and apply migrations
static async Task WaitForDatabaseReadyAsync(WebApplication app)
{
    const int maxRetries = 30;
    const int delayMs = 2000;
    
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    var healthCheckService = app.Services.GetRequiredService<HealthCheckService>();
    
    logger.LogInformation("Waiting for database to be ready...");
    
    for (int attempt = 1; attempt <= maxRetries; attempt++)
    {
        try
        {
            var healthReport = await healthCheckService.CheckHealthAsync();
            if (healthReport.Status == HealthStatus.Healthy)
            {
                logger.LogInformation("Database is ready.");
                return;
            }
            
            logger.LogWarning("Database not ready yet (attempt {Attempt}/{MaxRetries}). Status: {Status}. Retrying in {DelayMs}ms...", 
                attempt, maxRetries, healthReport.Status, delayMs);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Health check failed (attempt {Attempt}/{MaxRetries}). Retrying in {DelayMs}ms...", attempt, maxRetries, delayMs);
        }
        
        if (attempt < maxRetries)
        {
            await Task.Delay(delayMs);
        }
    }
    
    throw new InvalidOperationException($"Database did not become ready after {maxRetries} attempts.");
}

static async Task ApplyMigrationsWithRetryAsync(WebApplication app)
{
    const int maxRetries = 10;
    const int delayMs = 2000;
    
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    
    // Wait for database to be ready first
    await WaitForDatabaseReadyAsync(app);
    
    for (int attempt = 1; attempt <= maxRetries; attempt++)
    {
        try
        {
            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
                logger.LogInformation("Attempting to apply migrations (attempt {Attempt}/{MaxRetries})...", attempt, maxRetries);
                
                // Check if migrations history table exists first
                var canConnect = await dbContext.Database.CanConnectAsync();
                if (!canConnect)
                {
                    logger.LogWarning("Cannot connect to database. Retrying in {DelayMs}ms...", delayMs);
                    await Task.Delay(delayMs);
                    continue;
                }
                
                await dbContext.Database.MigrateAsync();
                logger.LogInformation("Migrations applied successfully.");
                
                // Seed sellers data
                await SeedSellersAsync(dbContext, logger);
                
                return;
            }
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("ConnectionString"))
        {
            logger.LogWarning(ex, "Connection string not available. Skipping migrations. This is expected if running without Aspire.");
            return;
        }
        catch (NpgsqlException ex) when (attempt < maxRetries)
        {
            // Ignore "relation does not exist" errors for __EFMigrationsHistory table on first run
            if (ex.Message.Contains("does not exist") || ex.Message.Contains("42P01"))
            {
                logger.LogInformation("Migration history table does not exist yet. This is normal for first run. EF Core will create it automatically.");
                // Continue to next attempt - MigrateAsync will create the table
            }
            else
            {
                logger.LogWarning(ex, "Database connection failed (attempt {Attempt}/{MaxRetries}). Retrying in {DelayMs}ms...", attempt, maxRetries, delayMs);
            }
            await Task.Delay(delayMs);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to apply migrations after {Attempt} attempts.", attempt);
            if (attempt == maxRetries)
            {
                throw;
            }
            await Task.Delay(delayMs);
        }
    }
}

// Helper function to seed sellers data
static async Task SeedSellersAsync(Infrastructure.Persistence.ApplicationDbContext dbContext, ILogger logger)
{
    try
    {
        // Check if sellers already exist
        var existingSellersCount = await dbContext.Sellers.CountAsync();
        if (existingSellersCount > 0)
        {
            logger.LogInformation("Sellers already seeded ({Count} sellers found). Skipping seed.", existingSellersCount);
            return;
        }

        var sellers = SellerSeedData.GetSellers();
        await dbContext.Sellers.AddRangeAsync(sellers);
        await dbContext.SaveChangesAsync();
        
        logger.LogInformation("Successfully seeded {Count} sellers.", sellers.Count);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error seeding sellers data.");
        // Don't throw - seed failures shouldn't prevent app startup
    }
}
