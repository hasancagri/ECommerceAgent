namespace Catalog.Api.Search;

// 018: birleşik arama niyeti — tüm müşteri aramaları bu tek DTO'ya dolar. 030: GENERİK — kitap-özel
// alanlar (PageMin/Max, Binding) ve sabit taksonomi listeleri KALKTI; yerine şema-kanonik facet sözlüğü
// (key → değerler; alan içi OR, alanlar arası AND). Publisher/Author parametre ADLARI korunur (yüzey
// sözleşmesi) — içeride facet metin eşleşmesine çevrilir. Davranış yok (saf veri).
public sealed record SearchRequest(
    string? Text = null,
    string? Publisher = null,
    string? ExcludePublisher = null,
    string? Author = null,
    decimal? PriceMin = null,
    decimal? PriceMax = null,
    bool OnlySalable = false,
    bool OnlyDiscounted = false,
    // 030: generik facet filtreleri — key şemadan (ör. genre/mood/theme), değerler kanonik.
    // Sözlük-dışı key/değer SchemaFacetValidation'da reddedilir.
    IReadOnlyDictionary<string, IReadOnlyList<string>>? Facets = null,
    bool OnlyInStock = false,
    // 030: kategori-düğümü üyeliği (ağaç; gezinme yüzeyi yok — iç/LLM filtresi).
    Guid? CategoryId = null,
    SortOption? Sort = null,
    int Page = 1,
    int PageSize = SearchParameters.DefaultLimit);

// Açık sıralama seçenekleri (verilirse alaka sırasını ezer — bkz. SearchModeResolver / FR-004).
public enum SortOption
{
    PriceAsc,
    PriceDesc,
    Newest,
    Popular,
}
