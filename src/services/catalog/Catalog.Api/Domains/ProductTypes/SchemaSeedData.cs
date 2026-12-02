using System.Text.Json;
using Catalog.Api.Constants;

namespace Catalog.Api.Domains.ProductTypes;

/// <summary>032: product-type-schemas.json (insan-onaylı sözlük artefaktı) → ProductType map'i.
/// SAF — IO/DB yok; JSON string alır, domain fabrikalarını çağırır. Bozuk artefakt SESSİZCE geçmez:
/// her hata InvalidOperationException (seeder fail-fast, açılış durur). Biçim: specs/032 contracts.</summary>
public static class SchemaSeedData
{
    public sealed record AttributeSeed(
        string Key, string SourceKey, string Role, bool Closed, bool AllowsMultiple,
        List<string> Values, Dictionary<string, string> Aliases);

    public sealed record TypeSeed(string Name, string Sector, List<AttributeSeed> Attributes)
    {
        /// <summary>Worker'ın Özellikler-key eşlemesi (ham key → kanonik key). Variant ekseni
        /// Özellikler'den gelmez (Varyantlar kolonu) → haritaya girmez.</summary>
        public IReadOnlyDictionary<string, string> SourceKeyToCanonical =>
            Attributes.Where(a => !string.Equals(a.Role, nameof(AttributeRole.Variant), StringComparison.Ordinal))
                .ToDictionary(a => a.SourceKey, a => a.Key, StringComparer.OrdinalIgnoreCase);
    }

    public sealed record SchemaSeed(string Version, List<TypeSeed> Types);

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Artefakt JSON'unu çözer. Şekil bozuksa fırlatır.</summary>
    public static SchemaSeed Parse(string json)
    {
        var seed = JsonSerializer.Deserialize<SchemaSeed>(json, JsonOptions);
        if (seed is null || seed.Types is null || seed.Types.Count == 0)
            throw new InvalidOperationException("Şema artefaktı boş/çözülemedi (product-type-schemas.json).");
        return seed;
    }

    /// <summary>Tek tip tohumunu ProductType aggregate'ine kurar. Her domain Result hatası ve
    /// kontrat ihlali (bilinmeyen rol, tip başına >1 Variant ekseni) fırlatır.</summary>
    public static ProductType BuildType(TypeSeed seed)
    {
        var created = ProductType.Create(seed.Name);
        if (!created.IsSuccess)
            throw new InvalidOperationException($"Tip kurulamadı '{seed.Name}': {FirstCode(created.Messages)}");
        var type = created.Data!;

        var variantCount = 0;
        foreach (var attr in seed.Attributes)
        {
            if (!Enum.TryParse<AttributeRole>(attr.Role, ignoreCase: false, out var role))
                throw new InvalidOperationException($"Bilinmeyen rol '{attr.Role}' ({seed.Name}.{attr.Key}).");
            if (role == AttributeRole.Variant && ++variantCount > 1)
                throw new InvalidOperationException($"Tip başına en fazla 1 Variant ekseni ({seed.Name}).");
            if (attr.Closed && attr.Values.Count == 0)
                throw new InvalidOperationException($"Kapalı sözlük boş olamaz ({seed.Name}.{attr.Key}).");

            var defCreated = AttributeDefinition.Create(
                attr.Key, role, required: false, attr.Closed ? attr.Values : null, attr.AllowsMultiple);
            if (!defCreated.IsSuccess)
                throw new InvalidOperationException($"Attribute kurulamadı ({seed.Name}.{attr.Key}): {FirstCode(defCreated.Messages)}");
            var def = defCreated.Data!;

            foreach (var (alias, canonical) in attr.Aliases)
            {
                var aliasAdded = def.AddAlias(alias, canonical);
                if (!aliasAdded.IsSuccess)
                    throw new InvalidOperationException(
                        $"Alias kurulamadı ({seed.Name}.{attr.Key}: '{alias}'→'{canonical}'): {FirstCode(aliasAdded.Messages)}");
            }

            var added = type.AddAttribute(def);
            if (!added.IsSuccess)
                throw new InvalidOperationException($"Attribute eklenemedi ({seed.Name}.{attr.Key}): {FirstCode(added.Messages)}");
        }

        return type;
    }

    private static string FirstCode(IEnumerable<Common.MessageItem>? messages) =>
        messages?.FirstOrDefault()?.Code ?? CatalogResourceConstants.PRODUCT_TYPE_NAME_REQUIRED;
}
