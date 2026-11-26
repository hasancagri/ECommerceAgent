using System.Globalization;
using System.Text.RegularExpressions;

namespace Catalog.Api.Search;

// 018 (İlke VI): SearchRequest → ParadeDB @@@ clause + SQL predicate'leri saf kurar (DB'siz test edilir).
// 030 GENERİK: taksonomi kolonları → Facets sözlüğü (data->'Facets'->'<key>'->'$values'); Publisher/
// Author ad→id çözümü KALKTI (Author/Publisher aggregate'leri öldü) — adlar facet METİN eşleşmesine
// (BM25 token) çevrilir; ExcludePublisher negatif jsonb filtre. 021 dersi KORUNUR: facet filtreleri
// `@@@` DIŞI jsonb (`?|`) — çok-kelimeli sözlük değerinde token çarpışması false-positive üretir.
public static class SearchPredicateBuilder
{
    // Marten/Newtonsoft List<T>'i `{"$type":...,"$values":[...]}` olarak saklar — liste alanının gerçek
    // dizisine inmek için `$values` alt-yolu. BM25 (`data.Facets.<key>.$values`) + jsonb (`->'$values'`).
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
            group.AddRange(safeTextKeys.Select(k => $"data.Facets.{k}.{JsonValues}:{t}"));
            clauses.Add("(" + string.Join(" OR ", group) + ")");
        }

        // 2. Publisher/Author — ad token'ları facet değer dizisinde BM25 term eşleşmesi (030: id çözümü
        // öldü; token eşleşme çok-kelimeli adlarda kısmi aramayı korur — "İş Kültür" → "İş Bankası Kültür...").
        AddFacetTextClause(clauses, "publisher", request.Publisher);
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

        // ExcludePublisher — publisher facet'inde TAM kanonik değer dışlama (NOT ?|).
        if (!string.IsNullOrWhiteSpace(request.ExcludePublisher))
            sqlFilters.Add(new SqlFilter($"data->'Facets'->'publisher'->'{JsonValues}'", "?|",
                new[] { request.ExcludePublisher.Trim() }, Negate: true));

        // 030: generik facet filtreleri — her key bir `?|` (alan içi OR); alanlar arası AND.
        if (request.Facets is not null)
            foreach (var (key, values) in request.Facets)
            {
                if (!SafeKey.IsMatch(key) || values is not { Count: > 0 }) continue;
                sqlFilters.Add(new SqlFilter($"data->'Facets'->'{key}'->'{JsonValues}'", "?|", values.ToArray()));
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
            clauses.Add($"data.Facets.{key}.{JsonValues}:{t}");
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
