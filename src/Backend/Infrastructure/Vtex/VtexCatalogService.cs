using System.Text.Json;
using Application.Common.Interfaces;
using Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Vtex;

public class VtexCatalogService : IVtexCatalogService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<VtexCatalogService> _logger;
    private readonly VtexOptions _options;

    public VtexCatalogService(HttpClient httpClient, ILogger<VtexCatalogService> logger, VtexOptions options)
    {
        _httpClient = httpClient;
        _logger = logger;
        _options = options;
    }

    private string BuildBaseUrl(string shopKey)
    {
        if (string.IsNullOrWhiteSpace(shopKey))
        {
            throw new ArgumentException("ShopKey is required for VTEX repository", nameof(shopKey));
        }
        
        return $"https://{shopKey}.vtexcommercestable.com.br/api/catalog_system/pub/products/search";
    }

    public async Task<List<Product>> SearchProductsAsync(string shopKey, string? category, string? searchTerm, int page, int pageSize, CancellationToken cancellationToken)
    {
        try
        {
            var baseUrl = BuildBaseUrl(shopKey);
            var queryParams = new List<string>();
            
            // Add search term filter
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                queryParams.Add($"ft={Uri.EscapeDataString(searchTerm)}");
            }
            
            // Add category filter if provided
            if (!string.IsNullOrWhiteSpace(category))
            {
                queryParams.Add($"fq=C:/{Uri.EscapeDataString(category)}/");
            }
            
            // Add pagination
            var from = (page - 1) * pageSize;
            var to = from + pageSize - 1;
            queryParams.Add($"_from={from}");
            queryParams.Add($"_to={to}");
            
            // Add ordering
            queryParams.Add("O=OrderByPriceDESC");
            
            var url = $"{baseUrl}?{string.Join("&", queryParams)}";
            
            _logger.LogInformation("[VtexCatalogService] Searching products with term: {SearchTerm}, category: {Category}, page: {Page}, pageSize: {PageSize} for shopKey: {ShopKey}", 
                searchTerm ?? "all", category ?? "all", page, pageSize, shopKey);
            
            return await FetchProductsFromVtex(url, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[VtexCatalogService] Error searching products from VTEX");
            return new List<Product>();
        }
    }
    
    private async Task<List<Product>> FetchProductsFromVtex(string url, CancellationToken cancellationToken)
    {
        try
        {
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
            if (!string.IsNullOrEmpty(_options.ApiKey))
            {
                _httpClient.DefaultRequestHeaders.Add("X-VTEX-API-AppKey", _options.ApiKey);
            }
            if (!string.IsNullOrEmpty(_options.ApiToken))
            {
                _httpClient.DefaultRequestHeaders.Add("X-VTEX-API-AppToken", _options.ApiToken);
            }

            var request = new HttpRequestMessage(HttpMethod.Get, url);
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var vtexProducts = JsonSerializer.Deserialize<List<VtexProductDto>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new List<VtexProductDto>();

            if (vtexProducts == null || !vtexProducts.Any())
            {
                _logger.LogWarning("[VtexCatalogService] No products found from VTEX");
                return new List<Product>();
            }

            var products = vtexProducts.Select(MapToProduct).Where(p => p != null).Cast<Product>().ToList();
            _logger.LogInformation("[VtexCatalogService] Mapped {Count} products from VTEX", products.Count);
            
            return products;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "[VtexCatalogService] HTTP error fetching products from VTEX: {Url}", url);
            return new List<Product>();
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "[VtexCatalogService] JSON deserialization error");
            return new List<Product>();
        }
    }

    public async Task<Product?> GetProductByIdAsync(string vtexProductId, CancellationToken cancellationToken)
    {
        // Note: This method requires shopKey but the interface doesn't have it
        // For now, we'll need to search by productId across all sellers or modify the interface
        // This is a limitation that should be addressed in the interface design
        _logger.LogWarning("[VtexCatalogService] GetProductByIdAsync called but requires shopKey. This method needs to be updated.");
        return null;
    }

    public async Task<IEnumerable<string>> GetCategoriesAsync(string shopKey, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(shopKey))
            {
                throw new ArgumentException("ShopKey is required", nameof(shopKey));
            }
            
            var url = $"https://{shopKey}.vtexcommercestable.com.br/api/catalog_system/pub/category/tree/1000"; // Get top 1000 categories
            
            _logger.LogInformation("[VtexCatalogService] Getting categories for shopKey: {ShopKey}", shopKey);
            
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
            
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var categories = JsonSerializer.Deserialize<List<VtexCategoryDto>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new List<VtexCategoryDto>();

            return categories.Select(c => c.Name ?? string.Empty).Where(n => !string.IsNullOrEmpty(n)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[VtexCatalogService] Error getting categories from VTEX for shopKey: {ShopKey}", shopKey);
            return new List<string>();
        }
    }

    public async Task<IEnumerable<string>> GetBrandsAsync(string shopKey, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(shopKey))
            {
                throw new ArgumentException("ShopKey is required", nameof(shopKey));
            }
            
            var url = $"https://{shopKey}.vtexcommercestable.com.br/api/catalog_system/pub/brand/list";
            
            _logger.LogInformation("[VtexCatalogService] Getting brands for shopKey: {ShopKey}", shopKey);
            
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
            
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var brands = JsonSerializer.Deserialize<List<VtexBrandDto>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new List<VtexBrandDto>();

            return brands.Select(b => b.Name ?? string.Empty).Where(n => !string.IsNullOrEmpty(n)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[VtexCatalogService] Error getting brands from VTEX for shopKey: {ShopKey}", shopKey);
            return new List<string>();
        }
    }

    private Product? MapToProduct(VtexProductDto vtexProduct)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(vtexProduct.ProductId))
            {
                return null;
            }

            // Buscar el mejor item y seller con oferta comercial válida
            // Priorizar sellers con precio > 0 y stock > 0
            VtexItemDto? bestItem = null;
            VtexCommertialOfferDto? bestOffer = null;
            
            if (vtexProduct.Items != null && vtexProduct.Items.Any())
            {
                // Primera pasada: buscar ofertas con precio > 0 y stock > 0 (ideal)
                foreach (var item in vtexProduct.Items)
                {
                    if (item.Sellers != null)
                    {
                        foreach (var itemSeller in item.Sellers)
                        {
                            var itemOffer = itemSeller.CommertialOffer;
                            if (itemOffer != null && itemOffer.Price > 0 && itemOffer.AvailableQuantity > 0)
                            {
                                if (bestOffer == null || 
                                    itemOffer.Price > bestOffer.Price || 
                                    (itemOffer.Price == bestOffer.Price && itemOffer.AvailableQuantity > bestOffer.AvailableQuantity))
                                {
                                    bestItem = item;
                                    bestOffer = itemOffer;
                                }
                            }
                        }
                    }
                }
                
                // Segunda pasada: si no encontramos oferta ideal, buscar cualquier oferta con precio > 0
                if (bestOffer == null)
                {
                    foreach (var item in vtexProduct.Items)
                    {
                        if (item.Sellers != null)
                        {
                            foreach (var itemSeller in item.Sellers)
                            {
                                var itemOffer = itemSeller.CommertialOffer;
                                if (itemOffer != null && itemOffer.Price > 0)
                                {
                                    if (bestOffer == null || itemOffer.Price > bestOffer.Price)
                                    {
                                        bestItem = item;
                                        bestOffer = itemOffer;
                                    }
                                }
                            }
                        }
                    }
                }
                
                // Tercera pasada: si aún no encontramos nada, buscar cualquier oferta con stock > 0
                if (bestOffer == null)
                {
                    foreach (var item in vtexProduct.Items)
                    {
                        if (item.Sellers != null)
                        {
                            foreach (var itemSeller in item.Sellers)
                            {
                                var itemOffer = itemSeller.CommertialOffer;
                                if (itemOffer != null && itemOffer.AvailableQuantity > 0)
                                {
                                    if (bestOffer == null || itemOffer.AvailableQuantity > bestOffer.AvailableQuantity)
                                    {
                                        bestItem = item;
                                        bestOffer = itemOffer;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            
            var offer = bestOffer;
            
            // Si no hay oferta válida (precio > 0 o stock > 0), retornar null para filtrar el producto
            if (offer == null || (offer.Price <= 0 && offer.AvailableQuantity <= 0))
            {
                _logger.LogWarning("[VtexCatalogService] Product {ProductId} has no valid commercial offer", vtexProduct.ProductId);
                return null;
            }

            // Obtener SKU del mejor item o del productReference
            var sku = bestItem?.ItemId ?? vtexProduct.ProductReference ?? string.Empty;

            // Obtener imágenes: primero del mejor item, luego de otros items, luego de producto
            var imageUrls = new List<string>();
            if (bestItem?.Images != null && bestItem.Images.Any())
            {
                imageUrls.AddRange(bestItem.Images
                    .Where(img => !string.IsNullOrWhiteSpace(img.ImageUrl))
                    .Select(img => img.ImageUrl!)
                    .Distinct());
            }
            else if (vtexProduct.Items != null)
            {
                // Si el mejor item no tiene imágenes, buscar en otros items
                foreach (var item in vtexProduct.Items)
                {
                    if (item.Images != null && item.Images.Any())
                    {
                        imageUrls.AddRange(item.Images
                            .Where(img => !string.IsNullOrWhiteSpace(img.ImageUrl))
                            .Select(img => img.ImageUrl!)
                            .Distinct());
                        break; // Tomar imágenes del primer item que las tenga
                    }
                }
            }
            
            // Si aún no hay imágenes, usar las del producto
            if (!imageUrls.Any() && vtexProduct.Images != null && vtexProduct.Images.Any())
            {
                imageUrls.AddRange(vtexProduct.Images
                    .Where(img => !string.IsNullOrWhiteSpace(img.ImageUrl))
                    .Select(img => img.ImageUrl!)
                    .Distinct());
            }

            // Obtener primera imagen para ImageUrl (backward compatibility)
            var firstImageUrl = imageUrls.FirstOrDefault() ?? string.Empty;

            // Intentar parsear ProductId como Guid, si falla generar uno nuevo
            Guid productId;
            if (!Guid.TryParse(vtexProduct.ProductId, out productId))
            {
                // Generar Guid determinístico desde el ProductId string
                productId = GuidUtility.Create(vtexProduct.ProductId);
            }

            var product = new Product
            {
                Id = productId,
                VtexProductId = vtexProduct.ProductId ?? string.Empty,
                Name = vtexProduct.ProductName ?? string.Empty,
                Description = vtexProduct.Description ?? string.Empty,
                Price = offer?.Price ?? 0m,
                SKU = sku,
                Category = vtexProduct.CategoryName ?? vtexProduct.CategoryId ?? string.Empty,
                Brand = vtexProduct.Brand ?? string.Empty,
                Images = imageUrls,
                Link = vtexProduct.Link ?? string.Empty,
                Stock = offer?.AvailableQuantity ?? null,
                Features = new List<string>(),
                Attributes = new Dictionary<string, object>()
            };

            // Agregar referencias como atributos del mejor item
            if (bestItem?.ReferenceId != null)
            {
                foreach (var refId in bestItem.ReferenceId)
                {
                    if (!string.IsNullOrWhiteSpace(refId.Key) && !string.IsNullOrWhiteSpace(refId.Value))
                    {
                        product.Attributes![refId.Key] = refId.Value;
                    }
                }
            }

            return product;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[VtexCatalogService] Error mapping VTEX product: {ProductId}", vtexProduct.ProductId);
            return null;
        }
    }

    // Helper class para generar GUIDs determinísticos desde strings
    private static class GuidUtility
    {
        public static Guid Create(string value)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(value);
            var hash = System.Security.Cryptography.MD5.HashData(bytes);
            return new Guid(hash);
        }
    }
}

public class VtexOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
    public string? ApiToken { get; set; }
}

public class VtexProductDto
{
    public string? ProductId { get; set; }
    public string? ProductName { get; set; }
    public string? Description { get; set; }
    public string? Brand { get; set; }
    public string? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? ProductReference { get; set; }
    public string? Link { get; set; }
    public List<VtexItemDto>? Items { get; set; }
    public List<VtexImageDto>? Images { get; set; }
}

public class VtexItemDto
{
    public string? ItemId { get; set; }
    public List<VtexImageDto>? Images { get; set; }
    public List<VtexSellerDto>? Sellers { get; set; }
    public List<VtexReferenceIdDto>? ReferenceId { get; set; }
}

public class VtexReferenceIdDto
{
    public string? Key { get; set; }
    public string? Value { get; set; }
}

public class VtexImageDto
{
    public string? ImageUrl { get; set; }
}

public class VtexSellerDto
{
    public VtexCommertialOfferDto? CommertialOffer { get; set; }
}

public class VtexCommertialOfferDto
{
    public decimal Price { get; set; }
    public int? AvailableQuantity { get; set; }
}

public class VtexCategoryDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Url { get; set; }
}

public class VtexBrandDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? ImageUrl { get; set; }
}
