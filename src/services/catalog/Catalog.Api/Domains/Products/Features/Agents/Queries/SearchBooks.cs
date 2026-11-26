using System.ComponentModel;
using Catalog.Api.Search;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;

namespace Catalog.Api.Domains.Products.Features.Agents.Queries;

// 018 US1: anonim ürün arama — TEK birleşik yol. 030 GENERİK: taksonomi metin-lift'i (ExtractFromText)
// KALKTI — facet değerleri BM25 metin grubunda zaten taranır ("mizahi" mood değerine metinden ulaşır);
// yazar/yayınevi facet metnine çevrilir (ad→id çözümü öldü). TOOL İMZASI KORUNUR (FR-009): kitap-özel
// parametreler (binding/minPageCount/maxPageCount) kabul edilir ama NO-OP (ScoutAgent kırılmaz).
public static class SearchBooks
{
    public record Query(string? Search, int Page, int PageSize, string? Publisher = null,
        string? ExcludePublisher = null, string? Author = null,
        decimal? MinPrice = null, decimal? MaxPrice = null, string? Sort = null,
        bool OnlySalable = false, bool OnlyDiscounted = false, bool OnlyInStock = false);

    // 030: PageCount düştü (kitap-DNA); Genre/Moods facet'ten dolar (BOOK'ta dolu, diğer tiplerde boş).
    public record BookItem(Guid Id, string Title, string Authors, decimal? Price, bool IsSalable, string? CoverUrl,
        string? Publisher, string? Isbn, string Genre, IReadOnlyList<string> Moods, bool InStock,
        decimal? DiscountRate);

    public class Response
    {
        public IReadOnlyList<BookItem> Items { get; set; } = [];
        public long Total { get; set; }
        public int Page { get; set; }
    }

    public class SearchBooksHandler(ProductSearchQueries queries)
    {
        public async Task<FeatureObjectResultModel<Response>> Handle(Query query, CancellationToken ct)
        {
            var page = query.Page < 1 ? 1 : query.Page;
            var size = query.PageSize is < 1 or > 20 ? 10 : query.PageSize;

            var request = new SearchRequest(
                Text: query.Search,
                Publisher: query.Publisher,
                ExcludePublisher: query.ExcludePublisher,
                Author: query.Author,
                PriceMin: query.MinPrice,
                PriceMax: query.MaxPrice,
                OnlySalable: query.OnlySalable,
                OnlyDiscounted: query.OnlyDiscounted,
                OnlyInStock: query.OnlyInStock,
                Sort: ParseSort(query.Sort),
                Page: page,
                PageSize: size);

            var result = await queries.SearchAsync(request, ct);
            var items = result.Items.Select(AgentBookItemMapper.From).ToList();
            return FeatureObjectResultModel<Response>.Ok(new Response { Items = items, Total = result.Total, Page = page });
        }

        // Serbest sort metni → SortOption (REST ucuyla aynı sözlük; bilinçli tekrar — agent slice izole).
        private static SortOption? ParseSort(string? sort) => sort?.Trim().ToLowerInvariant() switch
        {
            "price_asc" => SortOption.PriceAsc,
            "price_desc" => SortOption.PriceDesc,
            "newest" => SortOption.Newest,
            "popular" => SortOption.Popular,
            _ => null,
        };
    }

    // 030: ürün → agent kartı eşlemesi — yazar/yayınevi/tür/ton facet'ten (ad-lookup sorguları öldü).
    // Dört agent slice'ı paylaşır (aynı dosyada statik yardımcı; Genre boşsa "").
    internal static class AgentBookItemMapper
    {
        public static BookItem From(Product p) => new(
            p.Id,
            p.Name,
            string.Join(", ", p.GetFacetValues("author")),
            p.Price?.Amount,
            p.IsSalable,
            p.ImageUrl,
            p.GetFacetValues("publisher").FirstOrDefault(),
            p.Gtin,               // 015: kart SEO-link'i /kitap/{slug}-{isbn} kurar
            p.GetFacetValues("genre").FirstOrDefault() ?? string.Empty,
            p.GetFacetValues("mood"),
            p.InStock,
            p.DiscountRate);
    }

    [McpServerToolType]
    public static class Tool
    {
        [McpServerTool(Name = "search_books")]
        [Description("Katalogda ürün arar. `query`'ye kullanıcının isteğini OLDUĞU GİBİ yaz — ürün/kitap adı, " +
                     "yazar VE tür/ruh-hali/konu kelimeleri. Sistem bu kelimeleri facet metninde de arar. " +
                     "Sayfalı liste döner.")]
        public static async Task<Response> SearchBooks(
            IMessageBus bus, ICurrentUser currentUser, IHttpContextAccessor http,
            [Description("Kullanıcının isteği OLDUĞU GİBİ: ürün adı/yazar + tür/ruh-hali/konu kelimeleri")] string? query = null,
            [Description("Sayfa numarası (1'den başlar)")] int page = 1,
            [Description("Sayfa boyutu (en fazla 20)")] int pageSize = 10,
            [Description("YALNIZ bu yayınevinden/markadan; kısmi ad eşleşir")] string? publisher = null,
            [Description("Bu yayınevini HARİÇ tut (tam ad)")] string? excludePublisher = null,
            [Description("YAZARLIK filtresi: 'X'in kitapları' → yazar adı buraya; 'X hakkında' query'ye")] string? author = null,
            [Description("(Kullanım dışı — eski cilt filtresi; yok sayılır)")] string? binding = null,
            [Description("En düşük fiyat (TL)")] decimal? minPrice = null,
            [Description("En yüksek fiyat (TL)")] decimal? maxPrice = null,
            [Description("Sıralama: 'price_asc', 'price_desc', 'newest', 'popular'")] string? sort = null,
            [Description("true → yalnız satışa uygun ürünler (fiyatlı + stokta)")] bool onlySalable = false,
            [Description("true → yalnız indirimdekiler")] bool onlyDiscounted = false,
            [Description("(Kullanım dışı — eski sayfa filtresi; yok sayılır)")] int? minPageCount = null,
            [Description("(Kullanım dışı — eski sayfa filtresi; yok sayılır)")] int? maxPageCount = null,
            [Description("true → yalnız stokta olanlar")] bool onlyInStock = false,
            CancellationToken cancellationToken = default)
        {
            var result = await bus.InvokeAsync<FeatureObjectResultModel<Response>>(
                new Query(query, page, pageSize, publisher, excludePublisher, author, minPrice, maxPrice, sort,
                    onlySalable, onlyDiscounted, onlyInStock), cancellationToken);

            // 014 US4: login + dolu-sorguda UserSearched yayınla (fanout → Personalization 013). Arama
            // sonucunu ETKİLEMEZ — ayrık + hata-yutar. Anonim (Id boş) ya da boş sorgu → yayınlanmaz.
            currentUser.Load(http.HttpContext!.User);
            if (currentUser.Id != Guid.Empty && !string.IsNullOrWhiteSpace(query))
            {
                try
                {
                    await bus.PublishAsync(new IntegrationEvents.UserSearched(
                        currentUser.Id, query.Trim(), "keyword", (int)(result.Data?.Total ?? 0), DateTimeOffset.UtcNow));
                }
                catch { /* yayın arama sonucunu etkilemez */ }
            }

            return result.Data ?? new Response { Page = page };
        }
    }
}
