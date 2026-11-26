namespace Catalog.Api.Domains.Products.Features.Queries;

// 018: tek ürün detayı (Gtin veya Id) — REST-only anahtar lookup. 030 GENERİK: yazar/yayınevi artık
// facet'ten dolar (Author/Publisher aggregate'leri öldü); kitap-özel alanlar (sayfa/dil/cilt/çevirmen/
// yayın tarihi) cevaptan DÜŞTÜ; generik Facets sözlüğü eklendi (React detay sonraki dilimde hizalanır).
public static class GetBook
{
    public record Query(string? Isbn, Guid? Id);

    public class Response
    {
        public Guid Id { get; set; }
        public string Isbn { get; set; } = default!;
        public string Title { get; set; } = default!;
        public string Authors { get; set; } = default!;
        public string? Publisher { get; set; }
        public decimal? Price { get; set; }
        public decimal? DiscountRate { get; set; } // etkin oran (0-1); liste fiyatı ezilmez (003)
        public int StockCount { get; set; }
        public bool IsSalable { get; set; }
        public int? Rating { get; set; } // 0-5 snapshot
        public int RatingCount { get; set; }
        public int PurchaseCount { get; set; }
        public string? CoverUrl { get; set; }
        public string Description { get; set; } = default!;
        // 030: şema-kanonik facet görünümü (key → değerler) — generik künye.
        public IReadOnlyDictionary<string, List<string>> Facets { get; set; } =
            new Dictionary<string, List<string>>();
    }

    public class GetBookHandler(IQuerySession session)
    {
        public async Task<FeatureObjectResultModel<Response>> Handle(Query query, CancellationToken ct)
        {
            Product? product = null;
            if (query.Id is { } id && id != Guid.Empty)
                product = await session.LoadAsync<Product>(id, ct);
            else if (!string.IsNullOrWhiteSpace(query.Isbn))
            {
                var isbn = query.Isbn.Trim();
                product = await session.Query<Product>().FirstOrDefaultAsync(p => p.Gtin == isbn, ct);
            }

            if (product is null)
                return FeatureObjectResultModel<Response>.NotFound();

            return FeatureObjectResultModel<Response>.Ok(new Response
            {
                Id = product.Id,
                Isbn = product.Gtin,
                Title = product.Name,
                Authors = string.Join(", ", product.GetFacetValues("author")),
                Publisher = product.GetFacetValues("publisher").FirstOrDefault(),
                Price = product.Price?.Amount,
                DiscountRate = product.DiscountRate,
                StockCount = product.StockCount,
                IsSalable = product.IsSalable,
                Rating = product.Rating,
                RatingCount = product.RatingCount,
                PurchaseCount = product.PurchaseCount,
                CoverUrl = product.ImageUrl,
                Description = product.Description,
                Facets = product.Facets,
            });
        }
    }
}
