namespace Catalog.Api.Domains.Products;

// 011: arama yüzeyi. Müşteri uçları ANONİM (keşif login istemez) — gateway /api/catalog/**. Arama uçları
// SONUÇ YOKSA 200 + boş liste döner. 030 GENERİK: taksonomi parametre ADLARI korunur (genre/mood/
// audienceLevel/theme — React kırılmaz) ama içeride şema-kanonik facet sözlüğüne dolar; kitap-özel
// parametreler (binding/minPageCount/maxPageCount) KALKTI.
public static class ProductEndpointExtension
{

    // Query string sort → SortOption (null = alaka/popülerlik). React + MCP aynı sözlüğü kullanır.
    private static SortOption? ParseSort(string? sort) => sort?.Trim().ToLowerInvariant() switch
    {
        "price_asc" => SortOption.PriceAsc,
        "price_desc" => SortOption.PriceDesc,
        "newest" => SortOption.Newest,
        "popular" => SortOption.Popular,
        _ => null,
    };

    public static void MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var search = app.MapGroup("/api/catalog/products").WithTags("CatalogSearch");

        // GET /api/catalog/products/search — TEK birleşik yol (018). 030: facet'ler şemaya karşı
        // doğrulanıp kanonikleşir; sözlük-dışı 400 (sessizce boş değil).
        search.MapGet("/search", async (
            [FromQuery] string? q,
            [FromQuery] string? publisher,
            [FromQuery] string? excludePublisher,
            [FromQuery] string? author,
            [FromQuery] decimal? minPrice,
            [FromQuery] decimal? maxPrice,
            [FromQuery] string[]? genre,
            [FromQuery] string[]? mood,
            [FromQuery] string[]? audienceLevel,
            [FromQuery] string[]? theme,
            [FromQuery] bool? onlySalable,
            [FromQuery] bool? onlyDiscounted,
            [FromQuery] bool? onlyInStock,
            [FromQuery] Guid? categoryId,
            [FromQuery] string? sort,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            IMessageBus bus,
            IQuerySession session,
            CancellationToken ct) =>
        {
            // Eski taksonomi parametre adları → şema facet key'leri (BOOK tohumuyla aynı sözleşme).
            var requested = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
            void Add(string key, string[]? values)
            {
                if (values is { Length: > 0 }) requested[key] = values;
            }
            Add("genre", genre);
            Add("mood", mood);
            Add("audience", audienceLevel);
            Add("theme", theme);

            IReadOnlyDictionary<string, IReadOnlyList<string>>? facets = null;
            if (requested.Count > 0)
            {
                var types = await session.Query<ProductTypes.ProductType>().ToListAsync(ct);
                var validation = Search.SchemaFacetValidation.Validate(types, requested);
                if (!validation.IsValid)
                    return Results.BadRequest(new
                    {
                        error = CatalogResourceConstants.FACET_VALUE_NOT_ALLOWED,
                        key = validation.InvalidKey,
                        value = validation.InvalidValue,
                    });
                facets = validation.Canonical;
            }

            var request = new SearchRequest(
                Text: q,
                Publisher: publisher,
                ExcludePublisher: excludePublisher,
                Author: author,
                PriceMin: minPrice,
                PriceMax: maxPrice,
                OnlySalable: onlySalable ?? false,
                OnlyDiscounted: onlyDiscounted ?? false,
                Facets: facets,
                OnlyInStock: onlyInStock ?? false,
                CategoryId: categoryId,
                Sort: ParseSort(sort),
                Page: page is { } p && p > 0 ? p : 1,
                PageSize: SearchParameters.NormalizeLimit(pageSize));

            var result = await bus.InvokeAsync<FeatureObjectResultModel<SearchProducts.Response>>(
                new SearchProducts.Query(request), ct);
            return Results.Ok(result.Data ?? new SearchProducts.Response());
        });

        // 015: GET /api/catalog/products/{isbn} — tek ürün detayı (anonim; React detay sayfası çağırır).
        // Lookup Gtin (unique). Bulunamazsa 404.
        search.MapGet("/{isbn}", async (string isbn, IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<FeatureObjectResultModel<Features.Queries.GetBook.Response>>(
                new Features.Queries.GetBook.Query(isbn, null), ct);
            return result.IsSuccess ? Results.Ok(result.Data) : Results.NotFound();
        });
    }
}
