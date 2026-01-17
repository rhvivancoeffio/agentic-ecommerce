namespace Server.MCP.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class OpenAiResourceMetadataAttribute : Attribute
{
    public string Uri { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string MimeType { get; set; } = "text/html+skybridge";
    public string? InvokingMessage { get; set; }
    public string? InvokedMessage { get; set; }
}
