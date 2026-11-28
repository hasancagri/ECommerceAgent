using System.Security.Cryptography;
using System.Text;

namespace Catalog.Api.Search;

// 030 (025'in generiği; İlke VI test-first): ürünün embed girdisi. SAF — yan etki yok. Yalnız ANLAM
// taşıyan alanlar: tip adı + ürün adı + şema-kanonik facet'ler + açıklama. Fiyat/stok/indirim (değişken)
// ve Gtin/Sku (kimlik — yapısal filtre işi) GİRMEZ. Hafif etiketleme modele yapı verir.
public static class EmbeddingText
{
    public static string Build(
        string? name, string? typeName,
        IReadOnlyDictionary<string, List<string>> facets, string? description,
        IReadOnlyDictionary<string, List<string>>? variantOptions = null)
    {
        var lines = new List<string>();

        var t = typeName?.Trim();
        if (!string.IsNullOrEmpty(t))
            lines.Add($"Tip: {t}");

        lines.Add($"Ad: {name?.Trim()}");

        // Facet'ler key=value listesi — ekleniş sırası korunur (deterministik; hash kararlılığı).
        var facetParts = facets
            .Where(kv => kv.Value is { Count: > 0 })
            .SelectMany(kv => kv.Value.Select(v => $"{kv.Key}={v}"))
            .ToList();
        if (facetParts.Count > 0)
            lines.Add("Özellikler: " + string.Join(", ", facetParts));

        // 031: varyant seçenek birleşimi — attribute-başına tekil değerler (çağıran tekilleştirir),
        // ekleniş sırası korunur (deterministik; hash kararlılığı).
        if (variantOptions is { Count: > 0 })
            lines.Add("Seçenekler: " + string.Join(" · ",
                variantOptions.Where(g => g.Value is { Count: > 0 })
                    .Select(g => $"{g.Key}: {string.Join(", ", g.Value)}")));

        var desc = description?.Trim();
        if (!string.IsNullOrEmpty(desc))
            lines.Add($"Açıklama: {desc}");

        return string.Join("\n", lines);
    }

    // Embed girdisinin kimliği — değişmediyse yeniden-embed atlanır (maliyet + idempotent). SHA256 hex.
    public static string Hash(string text)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexStringLower(bytes);
    }
}
