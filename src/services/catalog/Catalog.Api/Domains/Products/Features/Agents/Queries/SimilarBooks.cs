using System.ComponentModel;
using Catalog.Api.Search;
using ModelContextProtocol.Server;

namespace Catalog.Api.Domains.Products.Features.Agents.Queries;

// 027 Dilim-3 (V2 — vektör): "şuna benzer kitap" — query-only MCP tool (yalnız ScoutAgent). Çapa kitabın
// embedding'ine kNN (anlam; 021 etiket-BM25 örtüşmesi + boost SÖKÜLDÜ) + hard filtre (dil, seviye uyum
// grubu, kendi WorkKey baskıları hariç) + WorkKey tekilleştirme (eser başına 1) + stok-önce sıralama.
// SQL yürütümü SimilarBooksQueries'te (saf vektör, eşik yok). Agent slice — [McpServerToolType] aynı dosyada.
public static class SimilarBooks
{
    public record Query(Guid ProductId, int Count);

    // 030: PageCount düştü (kitap-DNA); yazar/yayınevi/tür/ton facet'ten dolar.
    public record BookItem(Guid Id, string Title, string Authors, decimal? Price, bool IsSalable,
        bool InStock, string? CoverUrl, string? Publisher, string? Isbn, string Genre, IReadOnlyList<string> Moods,
        decimal? DiscountRate);   // kart gösterimi (indirimli = Price*(1-rate))

    public class Response
    {
        public IReadOnlyList<BookItem> Items { get; set; } = [];
        public long Total { get; set; }
    }

    public class SimilarBooksHandler(SimilarBooksQueries queries, SimilarBooksOptions options, IQuerySession session)
    {
        public async Task<FeatureObjectResultModel<Response>> Handle(Query query, CancellationToken ct)
        {
            var target = await session.LoadAsync<Product>(query.ProductId, ct);
            if (target is null)
                return FeatureObjectResultModel<Response>.NotFound();

            var count = options.ClampCount(query.Count);
            var similar = await queries.FindSimilarAsync(target, count, ct);
            if (similar.Count == 0)
                return FeatureObjectResultModel<Response>.Ok(new Response());

            var items = similar.Select(p => new BookItem(
                p.Id, p.Name,
                string.Join(", ", p.GetFacetValues("author")),
                p.Price?.Amount, p.IsSalable, p.InStock, p.ImageUrl,
                p.GetFacetValues("publisher").FirstOrDefault(), p.Gtin,
                p.GetFacetValues("genre").FirstOrDefault() ?? string.Empty,
                p.GetFacetValues("mood"), p.DiscountRate)).ToList();

            return FeatureObjectResultModel<Response>.Ok(new Response { Items = items, Total = items.Count });
        }
    }

    [McpServerToolType]
    public static class Tool
    {
        [McpServerTool(Name = "similar_books")]
        [Description("Verilen bir kitaba (productId) ANLAMCA BENZER kitapları döner (içerik/tema/ton " +
                     "yakınlığı — ortak etiket şart değil). Aynı eserin diğer baskıları GELMEZ, her eser " +
                     "bir kez, stokta olanlar önce. Önce search_books ile kitabı bulup productId'sini al. Anonim.")]
        public static async Task<Response> SimilarBooks(
            IMessageBus bus,
            [Description("Benzerleri istenen kitabın productId'si (GUID; search_books sonucundan)")] Guid productId,
            [Description("Kaç benzer kitap (varsayılan 5, en çok 20)")] int count = 5,
            CancellationToken cancellationToken = default)
        {
            var result = await bus.InvokeAsync<FeatureObjectResultModel<Response>>(
                new Query(productId, count), cancellationToken);
            return result.Data ?? new Response();
        }
    }
}
