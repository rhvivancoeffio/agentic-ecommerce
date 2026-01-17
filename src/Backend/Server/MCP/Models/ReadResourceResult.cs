namespace Server.MCP.Models;

public class ReadResourceResult
{
    public List<TextResourceContents> Contents { get; set; } = new();
}

public class TextResourceContents
{
    public string Uri { get; set; } = string.Empty;
    public string MimeType { get; set; } = "text/html+skybridge";
    public string Text { get; set; } = string.Empty;
    public Dictionary<string, object> Meta { get; set; } = new();
}
