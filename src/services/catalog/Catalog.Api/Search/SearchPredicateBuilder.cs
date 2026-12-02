using System.Globalization;
using System.Text.RegularExpressions;

namespace Catalog.Api.Search;

// 018 (İlke VI): SearchRequest → ParadeDB @@@ clause + SQL predicate'leri saf kurar (DB'siz test edilir).
// 030 GENERİK: taksonomi kolonları → Facets sözlüğü; Publisher/Author ad→id çözümü KALKTI (aggregate'ler
// öldü) — adlar facet METİN eşleşmesine (BM25 token) çevrilir; ExcludePublisher negatif jsonb filtre.
// 021 dersi KORUNUR: facet filtreleri `@@@` DIŞI jsonb (`?|`) — çok-kelimeli sözlük değerinde token
// çarpışması false-positive üretir.
public static class SearchPredicateBuilder
{
    // Newtonsoft TUHAFLIĞI (032'de canlıda ölçüldü): PROPERTY-düzeyi List<T> `{"$type":...,"$values":[...]}`
    // sarmalı alır (CategoryIds böyle) ama Dictionary<string,List<string>> İÇİNDEKİ listeler DÜZ jsonb
    // dizidir (Facets böyle: "genre":["roman"]). Facet yolları $values'SIZ; CategoryIds $values'LI kalır.
    public const string JsonValues = "$values";

    // Facet key'i SQL yoluna İNTERPOLE edilir → yalnız güvenli karakter (şema key'leri zaten böyle;
    // savunma katmanı — dışarıdan gelen key injection taşıyamaz).
    private static readonly Regex SafeKey = new("^[A-Za-z0-9_-]+$", RegexOptions.Compiled);

    /// <summary>Predicate kurar. `textFacetKeys` = metin aramasının tarayacağı facet key'leri
    /// (şemadan; "mizahi" yazan kullanıcı mood değeri mizahi ürünlere facet metni üzerinden ulaşır).</summary>
    public static SearchPredicate Build(SearchRequest request, IReadOnlyList<string>? textFacetKeys = null)
    {
        var clauses = new List<string>();
        var safeTextKeys = (textFacetKeys ?? []).Where(k => SafeKey.IsMatch(k)).ToList();

        // 1. Text — her terim bir OR-grubu (Name/Description + facet değerleri).
        foreach (var t in Bm25Terms.Extract(request.Text))
        {
            var group = new List<string> { $"data.Name:{t}", $"data.Description:{t}" };
            group.AddRange(safeTextKeys.Select(k => $"data.Facets.{k}:{t}"));
            clauses.Add("(" + string.Join(" OR ", group) + ")");
        }

        // 2. Publisher/Author — ad token'ları facet değer dizisinde BM25 term eşleşmesi (030: id çözümü
        // öldü; token eşleşme çok-kelimeli adlarda kısmi aramayı korur — "İş Kültür" → "İş Bankası Kültür...").
        // 032: publisher parametresi GENERİK `marka` facet'ine bakar (kitapta marka = yayınevi; tüm
        // tiplerde ortak key) — eski BOOK `publisher` key'i artefaktta yok.
        AddFacetTextClause(clauses, "marka", request.Publisher);
        AddFacetTextClause(clauses, "author", request.Author);

        // 3. Price range — kapalı [min TO max] / açık >= / <=. Invariant '.' ondalık (010).
        AddRange(clauses, "data.Price.Amount", Num(request.PriceMin), Num(request.PriceMax));

        // 4. Salable / Discounted — pozitif term'ler.
        if (request.OnlySalable)
            clauses.Add("data.IsSalable:true");
        if (request.OnlyDiscounted)
            clauses.Add("data.DiscountRate:>0");

        var pdbClause = clauses.Count > 0 ? string.Join(" AND ", clauses) : null;

        // @@@ DIŞI SQL predicate'ler (parametreli). Executor `{Column} {Op} (${n})` kurar (Negate → NOT).
        var sqlFilters = new List<SqlFilter>();

        // ExcludePublisher — marka facet'inde TAM kanonik değer dışlama (NOT ?|; 032: publisher→marka).
        if (!string.IsNullOrWhiteSpace(request.ExcludePublisher))
            sqlFilters.Add(new SqlFilter("data->'Facets'->'marka'", "?|",
                new[] { request.ExcludePublisher.Trim() }, Negate: true));

        // 030: generik facet filtreleri — her key bir `?|` (alan içi OR); alanlar arası AND.
        if (request.Facets is not null)
            foreach (var (key, values) in request.Facets)
            {
                if (!SafeKey.IsMatch(key) || values is not { Count: > 0 }) continue;
                sqlFilters.Add(new SqlFilter($"data->'Facets'->'{key}'", "?|", values.ToArray()));
            }

        // 030: kategori-düğümü üyeliği (CategoryIds liste alanı).
        if (request.CategoryId is { } catId && catId != Guid.Empty)
            sqlFilters.Add(new SqlFilter($"data->'CategoryIds'->'{JsonValues}'", "?|",
                new[] { catId.ToString() }));

        // OnlyInStock — Product.InStock HESAPLANAN (saklanmaz); stok kopyası StockCount>0 süzgeci.
        if (request.OnlyInStock)
            sqlFilters.Add(new SqlFilter("(data->>'StockCount')::int", ">", 0));

        return new SearchPredicate(pdbClause, sqlFilters);
    }

    // Ad token'ları → facet değer dizisi BM25 term'leri (hepsi AND — tüm token'lar değerde geçmeli).
    private static void AddFacetTextClause(List<string> clauses, string key, string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        foreach (var t in Bm25Terms.Extract(name))
            clauses.Add($"data.Facets.{key}:{t}");
    }

    private static void AddRange(List<string> clauses, string field, string? min, string? max)
    {
        if (min is not null && max is not null) clauses.Add($"{field}:[{min} TO {max}]");
        else if (min is not null) clauses.Add($"{field}:>={min}");
        else if (max is not null) clauses.Add($"{field}:<={max}");
    }

    private static string? Num(decimal? v) => v?.ToString(CultureInfo.InvariantCulture);
}

// Birleşik arama predicate'i: @@@ clause (pozitif, null=all()) + @@@ dışı SQL predicate'ler.
public sealed record SearchPredicate(string? PdbClause, IReadOnlyList<SqlFilter> SqlFilters);

// @@@ dışı SQL koşulu. Executor `{Column} {Op} (${n})` kurar; Negate → `NOT (...)` sarması
// (jsonb `?|` dışlaması için — string query'de NOT bozuk, 018 dersi).
public sealed record SqlFilter(string Column, string Op, object Value, bool Negate = false);
