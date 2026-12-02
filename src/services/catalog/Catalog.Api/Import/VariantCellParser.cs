using System.Globalization;
using System.Text.RegularExpressions;

namespace Catalog.Api.Import;

/// <summary>Tek varyantın ham özeti: kombinasyon değeri (ör. "S"), stok işareti, satıcı SKU, fiyat?.</summary>
public sealed record VariantSpec(string Value, bool InStock, string SellerSku, decimal? Price);

/// <summary>032: Varyantlar hücresi parser'ı — `{değer}{✓|✗}[{satıcıSku}]@{fiyat}; …` (D4).
/// SAF; bozuk parça satırı düşürmez: atlanır + sayılır (worker özet log'una). Aynı kombinasyon
/// değerinin ikincisi de atlanır (ilk kazanır — ProductVariant dup'u domain'de zaten RED, erken ele).</summary>
public static partial class VariantCellParser
{
    [GeneratedRegex(@"^(?<value>.+?)(?<stock>[✓✗])\[(?<sku>[^\]]*)\](?:@(?<price>[\d.]+))?$")]
    private static partial Regex Piece();

    public static (IReadOnlyList<VariantSpec> Specs, int Broken) Parse(string? cell)
    {
        if (string.IsNullOrWhiteSpace(cell))
            return (Array.Empty<VariantSpec>(), 0);

        var specs = new List<VariantSpec>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var broken = 0;
        foreach (var piece in cell.Split("; ", StringSplitOptions.RemoveEmptyEntries))
        {
            var m = Piece().Match(piece.Trim());
            if (!m.Success || m.Groups["value"].Value.Trim().Length == 0)
            {
                broken++;
                continue;
            }
            var value = m.Groups["value"].Value.Trim();
            if (!seen.Add(value))
            {
                broken++; // aynı kombinasyon iki kez — ilk kazanır
                continue;
            }
            decimal? price = m.Groups["price"].Success &&
                decimal.TryParse(m.Groups["price"].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var p)
                ? p : null;
            specs.Add(new VariantSpec(value, m.Groups["stock"].Value == "✓", m.Groups["sku"].Value.Trim(), price));
        }
        return (specs, broken);
    }
}
