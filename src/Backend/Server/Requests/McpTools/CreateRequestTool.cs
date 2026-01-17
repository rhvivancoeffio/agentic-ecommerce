using System.ComponentModel;
using MediatR;
using Application.ProductRequests.Commands;
using System.Text.Json;
using System.Text.Json.Nodes;
using Server.MCP.Attributes;
using Server.MCP.Models;

namespace Server.Requests.McpTools;

public sealed class CreateRequestTool
{
    private readonly IMediator _mediator;
    private readonly ILogger<CreateRequestTool> _logger;

    public CreateRequestTool(IMediator mediator, ILogger<CreateRequestTool> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new product discount request.
    /// Creates a request with the provided product ID, user information, session ID, and suggested price.
    /// Returns the created request ID.
    /// </summary>
    [OpenAiToolMetadata(
        ToolName = "create_request",
        WidgetAccessible = false,
        ResultCanProduceWidget = false,
        Visibility = "public",
        InvokingMessage = "Creando solicitud...",
        InvokedMessage = "Solicitud creada.")]
    [Description("Creates a new product discount request with the provided details. Returns the created request ID and sessionId for session persistence.")]
    public async Task<CallToolResult> CreateRequest(
        [Description("Product ID (Guid, REQUIRED). The unique identifier of the product for which the discount is requested.")] Guid productId,
        [Description("VTEX Product ID (string, REQUIRED). The VTEX product identifier.")] string vtexProductId,
        [Description("Product name (string, REQUIRED). The name of the product.")] string productName,
        [Description("Product image URL (string, REQUIRED). The main image URL of the product.")] string productImage,
        [Description("Product price (decimal, REQUIRED). The current price of the product.")] decimal productPrice,
        [Description("User email (string, REQUIRED). The email address of the user making the request.")] string userEmail,
        [Description("User name (string, REQUIRED). The full name of the user making the request.")] string userName,
        [Description("Suggested price (decimal, REQUIRED). The price the user is willing to pay for the product. Must be greater than 0 and less than the product's current price.")] decimal suggestedPrice,
        [Description("Session ID (string, optional). The ChatGPT widget session ID associated with this request. Leave blank or null to create a new session. Use the sessionId returned from create_request or list_requests to maintain the same session.")] string? sessionId = null,
        CancellationToken cancellationToken = default)
    {
        // Log received parameters
        _logger.LogInformation("[CreateRequestTool] Received request with:");
        _logger.LogInformation("  productId: {ProductId} (Type: {ProductIdType})", productId, productId.GetType().Name);
        _logger.LogInformation("  vtexProductId: {VtexProductId}", vtexProductId);
        _logger.LogInformation("  productName: {ProductName}", productName);
        _logger.LogInformation("  productImage: {ProductImage}", productImage);
        _logger.LogInformation("  productPrice: {ProductPrice}", productPrice);
        _logger.LogInformation("  userEmail: {UserEmail}", userEmail);
        _logger.LogInformation("  userName: {UserName}", userName);
        _logger.LogInformation("  suggestedPrice: {SuggestedPrice}", suggestedPrice);
        _logger.LogInformation("  sessionId: {SessionId}", sessionId ?? "null");

        // Generate a new sessionId if not provided (similar to cartId in AddToCartTool)
        var finalSessionId = sessionId ?? Guid.NewGuid().ToString();
        _logger.LogInformation("  finalSessionId: {FinalSessionId}", finalSessionId);

        var command = new CreateProductRequestCommand(
            productId,
            vtexProductId,
            productName,
            productImage,
            productPrice,
            userEmail,
            userName,
            finalSessionId,
            suggestedPrice
        );

        _logger.LogInformation("[CreateRequestTool] Sending command to mediator...");
        var requestId = await _mediator.Send(command, cancellationToken);
        _logger.LogInformation("[CreateRequestTool] Request created with ID: {RequestId}", requestId);

        var structuredContent = new JsonObject
        {
            ["requestId"] = requestId.ToString(),
            ["productId"] = productId.ToString(),
            ["userEmail"] = userEmail,
            ["userName"] = userName,
            ["sessionId"] = finalSessionId,
            ["suggestedPrice"] = suggestedPrice,
            ["status"] = "Pending"
        };

        var securitySchemes = new JsonArray
        {
            new JsonObject { ["type"] = "noauth" }
        };

        var meta = new JsonObject
        {
            ["securitySchemes"] = securitySchemes,
            ["openai/visibility"] = "public",
            ["openai/toolInvocation/invoking"] = "Creando solicitud...",
            ["openai/toolInvocation/invoked"] = "Solicitud creada.",
            ["openai/widgetSessionId"] = finalSessionId
        };

        return new CallToolResult
        {
            Content = [
                new TextContent {
                    Text = $"Solicitud creada exitosamente con ID: {requestId}"
                }
            ],
            StructuredContent = structuredContent,
            Meta = meta.ToDictionary(kvp => kvp.Key, kvp => kvp.Value as object ?? new object())
        };
    }
}
