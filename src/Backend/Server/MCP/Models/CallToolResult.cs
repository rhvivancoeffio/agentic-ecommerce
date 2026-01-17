namespace Server.MCP.Models;

public class CallToolResult
{
    public List<TextContent> Content { get; set; } = new();
    public object? StructuredContent { get; set; }
    public Dictionary<string, object> Meta { get; set; } = new();
}

public class TextContent
{
    public string Type { get; set; } = "text";
    public string Text { get; set; } = string.Empty;
}
