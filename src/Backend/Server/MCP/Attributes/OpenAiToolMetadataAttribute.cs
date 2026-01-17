namespace Server.MCP.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class OpenAiToolMetadataAttribute : Attribute
{
    public string ToolName { get; set; } = string.Empty;
    public string? OutputTemplate { get; set; }
    public bool WidgetAccessible { get; set; }
    public bool ResultCanProduceWidget { get; set; }
    public string Visibility { get; set; } = "public";
    public string? InvokingMessage { get; set; }
    public string? InvokedMessage { get; set; }
}
