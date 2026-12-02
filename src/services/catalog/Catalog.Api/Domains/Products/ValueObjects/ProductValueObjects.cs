namespace Catalog.Api.Domains.Products.ValueObjects;

// Product aggregate'inin value object'leri — aggregate başına TEK dosya (VO başına ayrı dosya açılmaz).
// 095: ProductDimensions + SeoMetadata + ProductCategoryAssignment SÖKÜLDÜ (fiziki/nop ekseni +
// çoklu-kategori modeli kalktı — PDF-only sade künye).

/// <summary>
/// Para değeri (tutar + para birimi). Değeriyle tanımlı value object — kimliği yok.
/// Fiyat çıplak decimal yerine birim taşıyan VO'ya sarılır (invariant: tutar >= 0).
/// Dış kontratlara (ProductChangedEvent) yalnız Amount sızar.
/// </summary>
public record Money
{
    public decimal Amount { get; private init; }
    public string Currency { get; private init; } = "TRY";

    private Money() { }

    /// <summary>Tutar negatifse null döner (guard çağıranda). Aksi halde Money üretir.</summary>
    public static Money? Create(decimal amount, string currency = "TRY")
    {
        if (amount < 0)
            return null;
        return new Money { Amount = amount, Currency = currency };
    }

    public static Money Zero(string currency = "TRY") => new() { Amount = 0, Currency = currency };
}

// 021: BookTag (009 etiket VO) SÖKÜLDÜ. 030: taksonomi de söküldü — keşif ekseni şema-kanonik
// facet sözlüğüne (Product.Facets: key→values; ProductType şemasına snap) devredildi.

// --- 031: varyant bacağı VO'ları (CatalogDomainLab portu) ---

/// <summary>Stok tutma birimi kodu. Boş/whitespace reddedilir; trim'lenir.</summary>
public record Sku
{
    public string Value { get; private init; } = default!;

    private Sku() { }

    public static Sku? Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        return new Sku { Value = value.Trim() };
    }
}

/// <summary>Generik barkod VO'su (GTIN/EAN/ISBN) — YALNIZ ProductVariant taşır; Product'ta Gtin
/// düz string alan olarak kalır (030 kimlik + unique-index düzeni değişmez). Boş reddedilir; trim.</summary>
public record GtinValue
{
    public string Value { get; private init; } = default!;

    private GtinValue() { }

    public static GtinValue? Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        return new GtinValue { Value = value.Trim() };
    }
}

public enum WeightUnit { Gram, Kilogram }

public enum LengthUnit { Millimeter, Centimeter, Meter }

/// <summary>Fiziki ölçü (ağırlık + en/boy/yükseklik + birimler). Birim ayrı aggregate değil,
/// VO içinde enum. Herhangi bir değer negatifse Error.</summary>
public record Dimensions
{
    public decimal Weight { get; private init; }
    public WeightUnit WeightUnit { get; private init; }
    public decimal Width { get; private init; }
    public decimal Height { get; private init; }
    public decimal Length { get; private init; }
    public LengthUnit LengthUnit { get; private init; }

    private Dimensions() { }

    public static ResultDomain<Dimensions> Create(
        decimal weight, WeightUnit weightUnit,
        decimal width, decimal height, decimal length, LengthUnit lengthUnit)
    {
        if (weight < 0 || width < 0 || height < 0 || length < 0)
            return ResultDomain<Dimensions>.Error(new MessageItem
            { Property = nameof(Weight), Code = CatalogResourceConstants.DIMENSION_NEGATIVE });
        return ResultDomain<Dimensions>.Ok(new Dimensions
        {
            Weight = weight, WeightUnit = weightUnit,
            Width = width, Height = height, Length = length, LengthUnit = lengthUnit
        });
    }
}

/// <summary>Bir varyantı tanımlayan boyut-değer çiftleri (ör. binding=Karton + language=Türkçe).
/// KANONİK — fabrika ProductType şemasına karşı doğrular ("16 gb" vs "16GB" filtreyi delmesin):
/// key şemada Variant-rollü olmalı; değer kapalı sözlük/alias'tan kanonikleşir.</summary>
public record VariantCombination
{
    private readonly List<(string Key, string Value)> _pairs = new();
    public IReadOnlyList<(string Key, string Value)> Pairs => _pairs;

    private VariantCombination() { }

    public static ResultDomain<VariantCombination> Create(
        ProductTypes.ProductType type, IEnumerable<(string Key, string Raw)> pairs)
    {
        var list = pairs.ToList();
        if (list.Count == 0)
            return ResultDomain<VariantCombination>.Error(new MessageItem
            { Property = nameof(Pairs), Code = CatalogResourceConstants.VARIANT_COMBINATION_EMPTY });
        if (list.Select(p => p.Key.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != list.Count)
            return ResultDomain<VariantCombination>.Error(new MessageItem
            { Property = nameof(Pairs), Code = CatalogResourceConstants.VARIANT_COMBINATION_DUPLICATE });

        var vc = new VariantCombination();
        foreach (var (key, raw) in list)
        {
            var def = type.Find(key);
            if (def is null || def.Role != ProductTypes.AttributeRole.Variant)
                return ResultDomain<VariantCombination>.Error(new MessageItem
                { Property = key, Code = CatalogResourceConstants.VARIANT_ATTRIBUTE_NOT_IN_SCHEMA });
            var canonical = def.Canonicalize(raw);
            if (canonical is null)
                return ResultDomain<VariantCombination>.Error(new MessageItem
                { Property = key, Code = CatalogResourceConstants.VARIANT_VALUE_NOT_ALLOWED });
            vc._pairs.Add((def.Key, canonical));
        }
        return ResultDomain<VariantCombination>.Ok(vc);
    }
}
