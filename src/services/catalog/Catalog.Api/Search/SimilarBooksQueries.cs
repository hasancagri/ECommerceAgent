using Catalog.Api.Domains.Products;

namespace Catalog.Api.Search;

// 027 Dilim-3 (V2 — vektör): "şuna benzer" = çapa ürünün embedding'ine kNN (`<=>` kosinüs). 030 GENERİK:
// kitap-özel hard filtreler (WorkKey baskı-dışlama + AudienceLevel uyum grubu + dil) KALKTI — tek-SKU
// dünyada baskılar ayrı üründür (tekilleştirme Faz 2 varyantla döner); dışlanan yalnız çapanın kendisi.
// Stok-önce → yakınlık → popülerlik sıralaması KORUNUR. Çapanın embedding'i yoksa sonuç boş (hata değil).
public sealed class SimilarBooksQueries(NpgsqlDataSource dataSource, IQuerySession session)
    : IScopedDependency
{
    private const string EmbeddingTable = $"{SchemaConstants.CatalogSchemaName}.product_embedding";
    private const string ProductTable = $"{SchemaConstants.CatalogSchemaName}.mt_doc_product";

    public async Task<List<Product>> FindSimilarAsync(Product target, int count, CancellationToken ct)
    {
        var args = new List<object>();
        var pTarget = Param(args, target.Id);

        var sql =
            $"WITH anchor AS (SELECT embedding FROM {EmbeddingTable} WHERE product_id = {pTarget}), " +
            "scored AS (SELECT p.id, (e.embedding <=> a.embedding) AS dist, " +
            "(p.data->>'StockCount')::int AS stock, COALESCE((p.data->>'PurchaseCount')::int,0) AS purchases " +
            $"FROM {EmbeddingTable} e JOIN {ProductTable} p ON p.id = e.product_id CROSS JOIN anchor a " +
            $"WHERE p.id <> {pTarget}) " +
            $"SELECT id FROM scored ORDER BY (stock > 0) DESC, dist ASC, purchases DESC LIMIT {Param(args, count)}";

        var ids = await ReadIdsAsync(sql, ct, args.ToArray());
        if (ids.Count == 0) return [];

        var byId = (await session.Query<Product>().Where(p => ids.Contains(p.Id)).ToListAsync(ct))
            .ToDictionary(p => p.Id);
        return ids.Where(byId.ContainsKey).Select(id => byId[id]).ToList();
    }

    private static string Param(List<object> args, object value)
    {
        args.Add(value);
        return $"${args.Count}";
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
}
