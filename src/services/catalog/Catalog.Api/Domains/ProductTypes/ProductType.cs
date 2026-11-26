using Catalog.Api.Constants;
using Common;
using Common.Domains;
using Common.Results;

namespace Catalog.Api.Domains.ProductTypes;

/// <summary>Bir attribute'un keşif/ticaret rolü (030). Kimlik (gtin/model) · Varyant (SKU/fiyat/stok
/// değiştirir — Faz 2) · Facet (keşif sinyali, UI'da gösterilmez) · Açıklama (embedding metni).</summary>
public enum AttributeRole { Identity, Variant, Facet, Descriptive }

/// <summary>Bir ProductType şemasındaki tek attribute tanımı (Amazon PTD alanı; 030 lab portu).
/// Kapalı değer sözlüğü taşıyabilir (boşsa serbest metin) + takma-ad haritası + çoklu-değer bayrağı.
/// Kanonikleştirme keşfin kalbi: ses/LLM "siyah" der, şema "Siyah"a snap'ler → filtre tutarlı kalır.</summary>
public class AttributeDefinition
{
    private List<string> _allowedValues = new();
    private Dictionary<string, string> _aliases = new(StringComparer.OrdinalIgnoreCase);

    public string Key { get; private set; } = default!;
    public AttributeRole Role { get; private set; }
    public bool Required { get; private set; }
    public bool AllowsMultiple { get; private set; }
    public IReadOnlyList<string> AllowedValues => _allowedValues;
    public IReadOnlyDictionary<string, string> Aliases => _aliases;
    public bool IsClosedVocab => _allowedValues.Count > 0;

    private AttributeDefinition() { }

    public static ResultDomain<AttributeDefinition> Create(
        string key, AttributeRole role, bool required,
        IEnumerable<string>? allowedValues = null, bool allowsMultiple = false)
    {
        if (string.IsNullOrWhiteSpace(key))
            return ResultDomain<AttributeDefinition>.Error(new MessageItem { Code = CatalogResourceConstants.ATTRIBUTE_KEY_REQUIRED });
        var def = new AttributeDefinition { Key = key.Trim(), Role = role, Required = required, AllowsMultiple = allowsMultiple };
        if (allowedValues is not null)
            def._allowedValues.AddRange(allowedValues.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()));
        return ResultDomain<AttributeDefinition>.Ok(def);
    }

    /// <summary>Takma-ad ekler ("antrasit"→"Siyah"). Kanonik hedef sözlükte yoksa Error; tek katman.</summary>
    public ResultDomain AddAlias(string alias, string canonical)
    {
        if (string.IsNullOrWhiteSpace(alias))
            return ResultDomain.Error(new MessageItem { Code = CatalogResourceConstants.ATTRIBUTE_KEY_REQUIRED });
        var target = _allowedValues.FirstOrDefault(v => string.Equals(v, canonical?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (target is null)
            return ResultDomain.Error(new MessageItem { Code = CatalogResourceConstants.ALIAS_TARGET_NOT_IN_VOCABULARY });
        _aliases[alias.Trim()] = target;
        return ResultDomain.Ok();
    }

    /// <summary>Ham değeri kanonik forma snap'ler. Sıra: kapalı sözlük birebir (CI) → alias (CI) →
    /// serbest (sözlüksüz) trim. Geçersizse null.</summary>
    public string? Canonicalize(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        var t = raw.Trim();
        if (!IsClosedVocab)
            return t;
        var direct = _allowedValues.FirstOrDefault(v => string.Equals(v, t, StringComparison.OrdinalIgnoreCase));
        if (direct is not null)
            return direct;
        return _aliases.TryGetValue(t, out var viaAlias) ? viaAlias : null;
    }
}

/// <summary>Ürün tipi = attribute şeması (Amazon Product Type Definition; 030 lab portu). BOOK/SHOES/…
/// Kullanıcıya GÖSTERİLMEZ — LLM'in ses/metinden yapısal çıkarım rehberi + kanonikleştirici; Product
/// facet değerleri bu şemaya snap'lenir. Tohum: BookTypeSeeder (idempotent, açılışta).</summary>
public class ProductType : AggregateRoot
{
    private List<AttributeDefinition> _attributes = new();

    public string Name { get; private set; } = default!;
    public IReadOnlyList<AttributeDefinition> Attributes => _attributes;

    private ProductType() { }

    // JasperFxIgnore: tek parametreli statik Create, Marten event-sourcing evolver konvansiyonuyla
    // çakışır (Author.cs'teki bilinen tuzak); bu domain fabrikasıdır, projection değil.
    /// <summary>Tip oluşturur. Ad boş → Error.</summary>
    [JasperFx.Core.JasperFxIgnore]
    public static ResultDomain<ProductType> Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain<ProductType>.Error(new MessageItem { Code = CatalogResourceConstants.PRODUCT_TYPE_NAME_REQUIRED });
        return ResultDomain<ProductType>.Ok(new ProductType { Name = name.Trim() });
    }

    /// <summary>Şemaya attribute ekler. Aynı Key (case-insensitive) varsa Error.</summary>
    public ResultDomain AddAttribute(AttributeDefinition definition)
    {
        if (_attributes.Any(a => string.Equals(a.Key, definition.Key, StringComparison.OrdinalIgnoreCase)))
            return ResultDomain.Error(new MessageItem { Code = CatalogResourceConstants.ATTRIBUTE_DEFINITION_DUPLICATE });
        _attributes.Add(definition);
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }

    /// <summary>Key'e göre tanımı bulur (case-insensitive); yoksa null.</summary>
    public AttributeDefinition? Find(string key) =>
        _attributes.FirstOrDefault(a => string.Equals(a.Key, key?.Trim(), StringComparison.OrdinalIgnoreCase));
}
