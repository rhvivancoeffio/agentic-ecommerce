using System.Text.RegularExpressions;

namespace Server.Helpers;

public static class StaticFileHelper
{
    private static readonly string WwwrootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
    
    /// <summary>
    /// Gets the path to a widget JS file by name (e.g., "catalog" -> "/widgets/catalog-[hash].js")
    /// </summary>
    public static string GetWidgetJsPath(string widgetName)
    {
        var widgetsDir = Path.Combine(WwwrootPath, "widgets");
        if (!Directory.Exists(widgetsDir))
        {
            return $"/widgets/{widgetName}.js";
        }

        // Find the widget JS file with hash (hash can contain letters, numbers, underscores, and hyphens)
        var pattern = $"{widgetName}-[a-zA-Z0-9_-]+\\.js$";
        var files = Directory.GetFiles(widgetsDir, "*.js");
        
        foreach (var file in files)
        {
            var fileName = Path.GetFileName(file);
            if (Regex.IsMatch(fileName, pattern, RegexOptions.IgnoreCase))
            {
                return $"/widgets/{fileName}";
            }
        }

        // Fallback if not found
        return $"/widgets/{widgetName}.js";
    }

    /// <summary>
    /// Gets the path to an asset CSS file by name (e.g., "catalog" -> "/assets/catalog-[hash].css")
    /// </summary>
    public static string GetAssetCssPath(string assetName)
    {
        var assetsDir = Path.Combine(WwwrootPath, "assets");
        if (!Directory.Exists(assetsDir))
        {
            return $"/assets/{assetName}.css";
        }

        // Find the CSS file with hash (hash can contain letters, numbers, underscores, and hyphens)
        var pattern = $"{assetName}-[a-zA-Z0-9_-]+\\.css$";
        var files = Directory.GetFiles(assetsDir, "*.css");
        
        foreach (var file in files)
        {
            var fileName = Path.GetFileName(file);
            if (Regex.IsMatch(fileName, pattern, RegexOptions.IgnoreCase))
            {
                return $"/assets/{fileName}";
            }
        }

        // Fallback if not found
        return $"/assets/{assetName}.css";
    }
}
