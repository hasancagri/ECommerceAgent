using System.Globalization;
using System.Text;
using Catalog.Api.Domains.ProductTypes;

namespace Catalog.Api.Search;

// 018: ParadeDB ham-SQL birleşik arama yürütücüsü (BM25 `@@@` + `paradedb.score`/fast-field sort).
// TEK yol (SearchAsync): metin/filtre/sort/browse tek SQL'de; sıralı productId → künye Marten'le
// çözülür. 030 GENERİK: Publisher/Author ad→id çözümü KALKTI (aggregate'ler öldü — adlar predicate'te
// facet metnine çevrilir); metin aramasının facet key'leri tip şemalarından okunur (şema-güdümlü).
public sealed class ProductSearchQueries(NpgsqlDataSource dataSource, IQuerySession session)
    : IScopedDependency
{
    private const string ProductTable = $"{SchemaConstants.CatalogSchemaName}.mt_doc_product";

    public async Task<SearchPage> SearchAsync(SearchRequest request, CancellationToken ct)
    {
        // 1. Metin aramasının tarayacağı facet key'leri — tüm tip şemalarının Facet-rollü attribute'ları
        // (Faz 1'de tek tip BOOK; küçük belge seti, sorgu ucuz).
        var textFacetKeys = await FacetTextKeysAsync(ct);

        // 2. Predicate + mod.
        var predicate = SearchPredicateBuilder.Build(request, textFacetKeys);
        var hasText = Bm25Terms.Extract(request.Text).Count > 0
                      || !string.IsNullOrWhiteSpace(request.Publisher)
                      || !string.IsNullOrWhiteSpace(request.Author);
        var mode = SearchModeResolver.Resolve(hasText, request.Sort);

        // 3. WHERE + dinamik param'lar. Clause varsa `@@@ $1`, yoksa `paradedb.all()`; SQL predicate'ler AND.
        var args = new List<object>();
        var where = new StringBuilder();
        if (predicate.PdbClause is { } clause)
        {
            args.Add(clause);
            where.Append($"id @@@ ${args.Count}");
        }
        else where.Append("id @@@ paradedb.all()");
        // 021: `(${n})` sarması — `= ANY (…)` ve `?| (…)` parantez ister. 030: Negate → NOT (…) sarması.
        foreach (var f in predicate.SqlFilters)
        {
            args.Add(f.Value);
            var cond = $"{f.Column} {f.Op} (${args.Count})";
            where.Append(f.Negate ? $" AND NOT ({cond})" : $" AND {cond}");
        }

        // 4. Total (süzülmüş; sayfalama/sıralama öncesi).
        var total = await ScalarLongAsync(
            $"SELECT count(*) FROM {ProductTable} WHERE {where}", ct, args.ToArray());
        if (total == 0) return SearchPage.Empty;

        // 5. Sayfa id'leri — mod ORDER BY + LIMIT/OFFSET.
        var limit = SearchParameters.NormalizeLimit(request.PageSize);
        var offset = (Math.Max(request.Page, 1) - 1) * limit;
        var pageArgs = new List<object>(args) { limit, offset };
        var pageSql = $"SELECT id FROM {ProductTable} WHERE {where} " +
                      $"ORDER BY {OrderByClause(mode, request.Sort)} " +
                      $"LIMIT ${pageArgs.Count - 1} OFFSET ${pageArgs.Count}";
        var ids = await ReadIdsAsync(pageSql, ct, pageArgs.ToArray());

        // 6. Sıralı künye (Marten; DB sırası otoriter).
        var products = await ResolveOrderedAsync(ids, ct);
        return new SearchPage(products, total);
    }

    // Metin aramasına giren facet key'leri: tüm tiplerin Facet-rollü attribute'ları (distinct).
    private async Task<IReadOnlyList<string>> FacetTextKeysAsync(CancellationToken ct)
    {
        var types = await session.Query<Domains.ProductTypes.ProductType>().ToListAsync(ct);
        return types
            .SelectMany(t => t.Attributes)
            .Where(a => a.Role == AttributeRole.Facet)
            .Select(a => a.Key)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    // Mod → ORDER BY. Relevance = BM25 skoru; FieldSort/DefaultBrowse = jsonb fast-field.
    // 030: Newest artık CreatedTime (PublishedOn kitap-DNA'sıyla öldü).
    private static string OrderByClause(SearchMode mode, SortOption? sort) => mode switch
    {
        SearchMode.Relevance => "paradedb.score(id) DESC",
        SearchMode.FieldSort => sort switch
        {
            SortOption.PriceAsc => "(data->'Price'->>'Amount')::numeric ASC NULLS LAST",
            SortOption.PriceDesc => "(data->'Price'->>'Amount')::numeric DESC NULLS LAST",
            SortOption.Newest => "(data->>'CreatedTime')::timestamptz DESC NULLS LAST",
            _ => "(data->>'PurchaseCount')::int DESC NULLS LAST", // Popular
        },
        _ => "(data->>'PurchaseCount')::int DESC NULLS LAST", // DefaultBrowse = popülerlik
    };

    private async Task<long> ScalarLongAsync(string sql, CancellationToken ct, params object[] args)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var arg in args)
            cmd.Parameters.Add(new NpgsqlParameter { Value = arg });
        var result = await cmd.ExecuteScalarAsync(ct);
        return result is long l ? l : Convert.ToInt64(result, CultureInfo.InvariantCulture);
    }

    private async Task<IReadOnlyList<Guid>> ReadIdsAsync(string sql, CancellationToken ct, params object[] args)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var arg in args)
            cmd.Parameters.Add(new NpgsqlParameter { Value = arg });

        var ids = new List<Guid>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            ids.Add(reader.GetGuid(0));
        return ids;
    }

    // Sıralı productId → ürün künyesi (aynı BC, Marten). Arama SIRASI KORUNUR (DB sırası otoriter).
    public async Task<List<Product>> ResolveOrderedAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var byId = (await session.Query<Product>().Where(p => ids.Contains(p.Id)).ToListAsync(ct))
            .ToDictionary(p => p.Id);
        return ids.Where(byId.ContainsKey).Select(id => byId[id]).ToList();
    }
}

// 018 T011: birleşik arama sonucu — sayfa künyeleri (sıralı) + süzülmüş toplam (sayfalama öncesi).
public sealed record SearchPage(IReadOnlyList<Product> Items, long Total)
{
    public static readonly SearchPage Empty = new([], 0);
}
