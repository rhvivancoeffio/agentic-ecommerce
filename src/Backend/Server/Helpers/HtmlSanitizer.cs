using System.Text.RegularExpressions;

namespace Server.Helpers;

public static class HtmlSanitizer
{
    /// <summary>
    /// Removes HTML tags from a string, leaving only plain text.
    /// </summary>
    public static string StripHtml(string? html)
    {
        if (string.IsNullOrEmpty(html))
            return string.Empty;

        // Remove HTML tags
        var withoutTags = Regex.Replace(html, "<.*?>", string.Empty);
        
        // Decode HTML entities
        withoutTags = System.Net.WebUtility.HtmlDecode(withoutTags);
        
        // Clean up whitespace
        withoutTags = Regex.Replace(withoutTags, @"\s+", " ");
        
        return withoutTags.Trim();
    }
}
