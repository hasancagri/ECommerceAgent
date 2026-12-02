using System.Globalization;

namespace Catalog.Api.Import;

/// <summary>032: xlsx satırının saf modeli (data-model.md tablosu). Hücreler header-adıyla gelir
/// (pozisyon değil — boş-hücre kayma tuzağı worker'da hücre-referanslı okumayla çözülür).
/// Ad boş → null (satır atlanır + sayılır). Rastgelelik DIŞARIDAN (Random parametre) — saf/test edilir.</summary>
public sealed record ImportRow(
    string Sector,
    string Gtin,
    bool HasSyntheticGtin,
    string Name,
    string? Description,
    string? Brand,
    decimal? Price,
    IReadOnlyDictionary<string, string> RawFacets,
    string? CategoryText,
    bool IsGrouped,
    string? VariantsCell,
    bool InStockFlag,
    int? RealStockCount,
    decimal? Rating,
    int? FavoriteCount,
    int? PurchaseCount,
    string? CoverUrl)
{
    public static ImportRow? Create(IReadOnlyDictionary<string, string?> cells)
    {
        var name = Get(cells, "Ad");
        if (name is null)
            return null;

        var sector = Get(cells, "Sektör") ?? "";
        var brand = Get(cells, "Marka");
        var gtin = Get(cells, "Gtin");
        var variantCount = ParseInt(Get(cells, "VaryantSayısı")) ?? 1;
        var isGrouped = variantCount > 1;

        var facets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in (Get(cells, "Özellikler") ?? "").Split("; ", StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = pair.IndexOf('=');
            if (eq <= 0 || eq == pair.Length - 1)
                continue;
            var key = pair[..eq].Trim();
            var value = pair[(eq + 1)..].Trim();
            if (key.Length > 0 && value.Length > 0)
                facets[key] = value;
        }

        // kitapta tur (YaprakKategori) anlamlı; Trendyol YaprakKategori URL-slug → temiz ad kullanılır
        var category = sector == "kitap" ? Get(cells, "YaprakKategori") : Get(cells, "TrendyolKategori");

        return new ImportRow(
            Sector: sector,
            Gtin: gtin ?? SyntheticGtin.Create(name, brand),
            HasSyntheticGtin: gtin is null,
            Name: name,
            Description: Get(cells, "Açıklama"),
            Brand: brand,
            Price: ParsePrice(Get(cells, "Fiyat")),
            RawFacets: facets,
            CategoryText: category,
            IsGrouped: isGrouped,
            VariantsCell: isGrouped ? Get(cells, "Varyantlar") : null,
            InStockFlag: !string.Equals(Get(cells, "Stokta"), "Hayır", StringComparison.OrdinalIgnoreCase),
            RealStockCount: ParseInt(Get(cells, "StokMiktarı")),
            Rating: ParseDecimal(Get(cells, "Puan")),
            FavoriteCount: ParseInt(Get(cells, "FavoriSayısı")),
            PurchaseCount: ParseInt(Get(cells, "SatınAlmaAdedi")),
            CoverUrl: Get(cells, "GörselUrl"));
    }

    /// <summary>032 seed tablosu: gerçek adet > Hayır→0 > Evet→%10 stoksuz / %90 rastgele 20-50 >
    /// Grouped→0 (satılabilirlik varyanttan; hayalet stok açılmaz). Kullanıcı kararı: karışımda
    /// stoksuz ürün olsun (Trendyol %99.8 Evet — bayrak tek başına karışım vermez).</summary>
    public int ComputeInitialStock(Random random)
    {
        if (IsGrouped)
            return 0;
        if (RealStockCount is > 0)
            return RealStockCount.Value;
        if (!InStockFlag)
            return 0;
        return random.Next(10) == 0 ? 0 : random.Next(20, 51);
    }

    private static string? Get(IReadOnlyDictionary<string, string?> cells, string key) =>
        cells.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;

    private static decimal? ParsePrice(string? raw)
    {
        var parsed = ParseDecimal(raw);
        return parsed is > 0 ? parsed : null;
    }

    private static decimal? ParseDecimal(string? raw) =>
        decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : null;

    private static int? ParseInt(string? raw) =>
        int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i
        : ParseDecimal(raw) is { } d ? (int)d : null;
}
