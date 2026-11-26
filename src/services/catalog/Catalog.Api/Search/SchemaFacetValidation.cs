using Catalog.Api.Domains.ProductTypes;

namespace Catalog.Api.Search;

// 030 (TaxonomyFacetValidator'ın şema-temelli halefi): arama facet'leri tip şemalarına karşı doğrulanır
// + KANONİKLEŞTİRİLİR (takma-ad eşle; "mizahı"→sözlük değeri). Sözlük-dışı değer sessizce "hiç tutmaz"
// yerine anlaşılır hatayla reddedilir (021 FR-014 dersi). SAF birim — tip listesi parametre (DB'siz test).
public static class SchemaFacetValidation
{
    public sealed record FacetValidationResult(
        IReadOnlyDictionary<string, IReadOnlyList<string>> Canonical,
        string? InvalidKey,
        string? InvalidValue)
    {
        public bool IsValid => InvalidKey is null && InvalidValue is null;
    }

    /// <summary>İstek facet'lerini verilen tip şemalarına karşı doğrular + kanonikleştirir.
    /// Key hiçbir şemada Facet-rollü değilse InvalidKey; değer kanonikleşemiyorsa InvalidValue.
    /// Boş/null giriş geçerli (facet uygulanmamış).</summary>
    public static FacetValidationResult Validate(
        IReadOnlyList<Domains.ProductTypes.ProductType> types,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? facets)
    {
        var canonical = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        if (facets is null || facets.Count == 0)
            return new FacetValidationResult(canonical, null, null);

        foreach (var (key, values) in facets)
        {
            if (values is not { Count: > 0 }) continue;

            var def = types
                .Select(t => t.Find(key))
                .FirstOrDefault(d => d is not null && d.Role == AttributeRole.Facet);
            if (def is null)
                return new FacetValidationResult(canonical, key, null);

            var canon = new List<string>();
            foreach (var raw in values)
            {
                var c = def.Canonicalize(raw);
                if (c is null)
                    return new FacetValidationResult(canonical, key, raw);
                if (!canon.Contains(c, StringComparer.OrdinalIgnoreCase))
                    canon.Add(c);
            }
            canonical[def.Key] = canon;
        }
        return new FacetValidationResult(canonical, null, null);
    }
}
