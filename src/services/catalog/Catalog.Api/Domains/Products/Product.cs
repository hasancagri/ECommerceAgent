using Catalog.Api.Domains.ProductTypes;

namespace Catalog.Api.Domains.Products;

// 031: ürün türü — Simple = tek satılabilir birim (kendi fiyat/stok); Grouped = varyant kabuğu
// (fiyat/stok/Gtin varyantlarda; satılabilirlik SalableVariantCount'tan). Default 0 = Simple →
// eski belgeler migration'sız okunur.
public enum ProductKind { Simple, Grouped }

/// <summary>
/// Ürün — Catalog BC'nin kök aggregate'i. 030: GENERİK keşif modeli (CatalogDomainLab portu) —
/// kitap-DNA'sı KOPARILDI (sayfa/dil/cilt/çevirmen/okuma-sayaçları/BookTaxonomy/WorkKey/yazar/yayınevi);
/// yerine tip şeması bağlama (ProductTypeId — Amazon PTD) + şema-kanonik facet değerleri (Facets) +
/// Brand + çoklu-kategori geldi. 001 davranışları sürer: fiyatsız doğum (satış-dışı), SetPrice >0 guard,
/// silme-yok. IsSalable = fiyat>0 ∧ stok>0 (yazar-bacağı 030'da düştü). Koleksiyonlar private,
/// mutasyon yalnız davranış metotlarından.
/// </summary>
public class Product : AggregateRoot
{
    public string Name { get; private set; } = default!;
    // Generik barkod (GTIN/EAN/ISBN...) — unique-index (MartenExtensions). ISBN-anlamı yok.
    public string Gtin { get; private set; } = default!;
    public string Description { get; private set; } = string.Empty;

    // 001: null = fiyatsız (satış-dışı doğum); değer varsa Amount > 0 (Create/SetPrice guard'ları).
    public Money? Price { get; private set; }

    // 002: StockChanged-fed adet KOPYASI — otorite Stock BC (tek yazar), buradaki değer türetilmiş.
    public int StockCount { get; private set; }

    // 003: ProductDiscountChanged-fed ETKİN ORAN kopyası — otorite Discount BC; null = indirim yok.
    public decimal? DiscountRate { get; private set; }

    public string? ImageUrl { get; private set; }

    // 030: tip şeması bağlama (Amazon PTD) — facet değerleri bu şemaya kanonikleşir.
    public Guid? ProductTypeId { get; private set; }
    // 030: generik marka (Publisher'ın halefi); opsiyonel.
    public Guid? BrandId { get; private set; }

    // 030: şema-kanonik facet değerleri (keşif sinyali — UI'da filtre dropdown'ı YOK, LLM/arama okur).
    // Depolama key→values sözlüğü: jsonb sorgu yolu data->'Facets'->'<key>' DÜZ dizi (dict-içi liste $values sarmaSIZ; eski Moods
    // deseninin birebir generiği — ?|/BM25 yolları aynı kalır). Mutasyon YALNIZ SetFacetValue'dan.
    public Dictionary<string, List<string>> Facets { get; private set; } = new();

    // 030: çoklu-kategori (ağaç düğümlerine üyelik; gezinme yüzeyi yok).
    private readonly List<Guid> _categoryIds = new();
    public IReadOnlyList<Guid> CategoryIds => _categoryIds;

    // 031: varyant bacağı — tür + Grouped'un denormalize satılabilir-varyant sayacı (Simple'da 0 kalır).
    public ProductKind Kind { get; private set; }
    public int SalableVariantCount { get; private set; }

    // 031: zenginleştirme — opsiyonel stok kodu + fiziki ölçü.
    public Sku? Sku { get; private set; }
    public Dimensions? Dimensions { get; private set; }

    // 031: serbest etiketler + ürün ilişkileri (kendine-ilişki yasak; çift no-op).
    private readonly List<string> _tags = new();
    public IReadOnlyList<string> Tags => _tags;
    private readonly List<Guid> _relatedProductIds = new();
    public IReadOnlyList<Guid> RelatedProductIds => _relatedProductIds;
    private readonly List<Guid> _crossSellProductIds = new();
    public IReadOnlyList<Guid> CrossSellProductIds => _crossSellProductIds;

    // 001: generik popülerlik — dış kaynak anlık görüntüsü; satışa-uygunluğa girmez.
    // (030: okuma-sayaçları — ToRead/Reading/Read/Favorite — kitap-DNA ile düştü.)
    public int? Rating { get; private set; } // 0-5; null = hiç puanlanmamış
    public int RatingCount { get; private set; }
    public int PurchaseCount { get; private set; }

    /// <summary>Satışa-uygunluk — TEK tanım (031 iki-bacaklı): Simple → fiyat>0 VE stok>0;
    /// Grouped → en az bir satılabilir varyant. Türetilmiş saf getter.</summary>
    public bool IsSalable => Kind == ProductKind.Simple
        ? Price is { Amount: > 0 } && StockCount > 0
        : SalableVariantCount > 0;

    /// <summary>Stokta mı (021) — türetilmiş saf getter; "stoktaki ürünler" sorgusunun TEK tanımı.</summary>
    public bool InStock => StockCount > 0;

    private Product()
    {
    }

    /// <summary>Yeni ürün oluşturur. Guard'lar: ad/Gtin boş olamaz; fiyat OPSİYONEL (001) —
    /// verilmezse fiyatsız (satışa kapalı) doğar, verilirse >0. Doğduğu an katalogda görünür.</summary>
    public static ResultDomain<Product> Create(string name, string gtin, Money? price, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain<Product>.Error(new MessageItem
            { Property = nameof(Name), Code = CatalogResourceConstants.PRODUCT_NAME_REQUIRED });
        if (string.IsNullOrWhiteSpace(gtin))
            return ResultDomain<Product>.Error(new MessageItem
            { Property = nameof(Gtin), Code = CatalogResourceConstants.PRODUCT_GTIN_REQUIRED });
        if (price is not null && price.Amount <= 0)
            return ResultDomain<Product>.Error(new MessageItem
            { Property = nameof(Price), Code = CatalogResourceConstants.PRODUCT_PRICE_REQUIRED });

        return ResultDomain<Product>.Ok(new Product
        {
            Name = name,
            Gtin = gtin.Trim(),
            Price = price,
            Description = description,
        });
    }

    /// <summary>Varyant ebeveyni oluşturur (031). Ad boş → Error. Gtin/fiyat/stok TAŞIMAZ — barkod ve
    /// fiyat/stok satılabilir birimde (varyantta) yaşar; satılabilirlik varyant sayacından türetilir.</summary>
    // JasperFxIgnore: tek-parametreli statik fabrika Marten evolver konvansiyonuna takılıyor (Brand.cs emsali).
    [JasperFx.Core.JasperFxIgnore]
    public static ResultDomain<Product> CreateGrouped(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain<Product>.Error(new MessageItem
            { Property = nameof(Name), Code = CatalogResourceConstants.PRODUCT_NAME_REQUIRED });
        return ResultDomain<Product>.Ok(new Product
        {
            Name = name.Trim(),
            Kind = ProductKind.Grouped,
            // null bilinçli: Gtin unique-index boş-string'de çakışır, Postgres NULL'ları saymaz
            // (MartenExtensions notu). Grouped barkod taşımaz — alan jsonb'de NULL kalır.
            Gtin = null!,
            Description = string.Empty,
        });
    }

    /// <summary>Açıklamayı günceller. Hep Ok.</summary>
    public ResultDomain SetDescription(string description)
    {
        Description = description;
        return ResultDomain.Ok();
    }

    /// <summary>Fiyatı atar/değiştirir (001). >0 olmalı; fiyatı "fiyatsız"a çeviren yol YOK.
    /// Grouped'ta red (031) — fiyat varyantlarda yaşar.</summary>
    public ResultDomain SetPrice(Money price)
    {
        if (Kind != ProductKind.Simple)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(Price), Code = CatalogResourceConstants.PRODUCT_PRICE_ON_GROUPED });
        if (price.Amount <= 0)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(Price), Code = CatalogResourceConstants.PRODUCT_PRICE_REQUIRED });
        Price = price;
        return ResultDomain.Ok();
    }

    /// <summary>Stok adet kopyasını yazar (002). Çağıranı YALNIZ StockChanged tüketicisi;
    /// otorite Stock BC. Negatif reddedilir; idempotent (mutlak değer). Grouped'ta red (031).</summary>
    public ResultDomain SetStockCount(int stockCount)
    {
        if (Kind != ProductKind.Simple)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(StockCount), Code = CatalogResourceConstants.PRODUCT_STOCK_ON_GROUPED });
        if (stockCount < 0)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(StockCount), Code = CatalogResourceConstants.VALUE_INVALID });
        StockCount = stockCount;
        return ResultDomain.Ok();
    }

    /// <summary>Gtin'i atar/değiştirir (031). Boş red; Grouped'ta red — barkod satılabilir birimde
    /// (varyantta) yaşar; kitapta her format ayrı ISBN taşır.</summary>
    public ResultDomain SetGtin(string gtin)
    {
        if (Kind == ProductKind.Grouped)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(Gtin), Code = CatalogResourceConstants.PRODUCT_GTIN_ON_GROUPED });
        if (string.IsNullOrWhiteSpace(gtin))
            return ResultDomain.Error(new MessageItem
            { Property = nameof(Gtin), Code = CatalogResourceConstants.PRODUCT_GTIN_REQUIRED });
        Gtin = gtin.Trim();
        return ResultDomain.Ok();
    }

    /// <summary>Grouped ürünün denormalize satılabilir-varyant sayacını yazar (031). Simple'da red;
    /// negatif red. Gerçek kablo (VariantStockChanged) sonraki dilim.</summary>
    public ResultDomain SetSalableVariantCount(int count)
    {
        if (Kind != ProductKind.Grouped)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(SalableVariantCount), Code = CatalogResourceConstants.PRODUCT_VARIANT_COUNT_ON_SIMPLE });
        if (count < 0)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(SalableVariantCount), Code = CatalogResourceConstants.VALUE_INVALID });
        SalableVariantCount = count;
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }

    /// <summary>Sayacı GERÇEK varyant satılabilirliğinden yeniden hesaplar (031 — serbest-set
    /// SetSalableVariantCount'un yalan riskine karşı dürüstlük yolu). Yalnız Grouped; yalnız bu
    /// ürünün (ProductId eşleşen) varyantları sayılır.</summary>
    public ResultDomain RecalculateSalableVariantCount(IEnumerable<ProductVariants.ProductVariant> variants)
    {
        if (Kind != ProductKind.Grouped)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(SalableVariantCount), Code = CatalogResourceConstants.PRODUCT_VARIANT_COUNT_ON_SIMPLE });
        SalableVariantCount = variants.Count(v => v.ProductId == Id && v.IsSalable);
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }

    /// <summary>Stok kodunu atar (031).</summary>
    public ResultDomain SetSku(Sku sku)
    {
        Sku = sku;
        return ResultDomain.Ok();
    }

    /// <summary>Fiziki ölçüyü atar (031).</summary>
    public ResultDomain SetDimensions(Dimensions dimensions)
    {
        Dimensions = dimensions;
        return ResultDomain.Ok();
    }

    /// <summary>Etiket ekler (031). Boş red; zaten varsa no-op (Ok).</summary>
    public ResultDomain AddTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            return ResultDomain.Error(new MessageItem
            { Property = nameof(Tags), Code = CatalogResourceConstants.TAG_REQUIRED });
        var t = tag.Trim();
        if (!_tags.Contains(t))
            _tags.Add(t);
        return ResultDomain.Ok();
    }

    /// <summary>İlişkili ürün ekler (031). Kendine-ilişki red; zaten varsa no-op (Ok).</summary>
    public ResultDomain AddRelated(Guid productId)
    {
        if (productId == Id)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(RelatedProductIds), Code = CatalogResourceConstants.SELF_RELATION });
        if (!_relatedProductIds.Contains(productId))
            _relatedProductIds.Add(productId);
        return ResultDomain.Ok();
    }

    /// <summary>Çapraz-satış ürünü ekler (031). Kendine-ilişki red; zaten varsa no-op (Ok).</summary>
    public ResultDomain AddCrossSell(Guid productId)
    {
        if (productId == Id)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(CrossSellProductIds), Code = CatalogResourceConstants.SELF_RELATION });
        if (!_crossSellProductIds.Contains(productId))
            _crossSellProductIds.Add(productId);
        return ResultDomain.Ok();
    }

    /// <summary>Etkin indirim oranı kopyasını yazar/temizler (003). Çağıranı YALNIZ
    /// ProductDiscountChanged tüketicisi; otorite Discount BC. Değer %1-%90.</summary>
    public ResultDomain SetDiscountRate(decimal? discountRate)
    {
        if (discountRate is <= 0 or > 0.90m)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(DiscountRate), Code = CatalogResourceConstants.VALUE_INVALID });
        DiscountRate = discountRate;
        return ResultDomain.Ok();
    }

    /// <summary>Kapak/görsel URL'ini atar/temizler (CoverIngested tüketicisi — 004).</summary>
    public ResultDomain SetImage(string? imageUrl)
    {
        ImageUrl = imageUrl;
        return ResultDomain.Ok();
    }

    /// <summary>Ürünü tip şemasına bağlar (030) — facet doğrulamasının ön şartı.</summary>
    public ResultDomain AssignType(ProductTypes.ProductType type)
    {
        ProductTypeId = type.Id;
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }

    /// <summary>Facet değeri atar (030) — tipin Facet-rollü şemasına kanonik snap ("koşu"→"Koşu";
    /// takma-ad eşlenir). Tip bağlanmamış/uyuşmuyor → Error; key şemada Facet değil → Error; değer
    /// kanonikleşemiyor → Error. Çoklu-değer attribute'ta kümeye eklenir (dup no-op, CI); tek-değerde
    /// son-değer-kazanır. Eski SetEnrichment'ın şema-temelli halefi.</summary>
    public ResultDomain SetFacetValue(ProductTypes.ProductType type, string key, string rawValue)
    {
        if (ProductTypeId is null || type.Id != ProductTypeId)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(ProductTypeId), Code = CatalogResourceConstants.PRODUCT_TYPE_NOT_ASSIGNED });
        var def = type.Find(key);
        if (def is null || def.Role != AttributeRole.Facet)
            return ResultDomain.Error(new MessageItem
            { Property = key, Code = CatalogResourceConstants.FACET_ATTRIBUTE_NOT_IN_SCHEMA });
        var canonical = def.Canonicalize(rawValue);
        if (canonical is null)
            return ResultDomain.Error(new MessageItem
            { Property = key, Code = CatalogResourceConstants.FACET_VALUE_NOT_ALLOWED });

        if (!Facets.TryGetValue(def.Key, out var values))
            Facets[def.Key] = values = new List<string>();
        if (def.AllowsMultiple)
        {
            if (!values.Any(v => string.Equals(v, canonical, StringComparison.OrdinalIgnoreCase)))
                values.Add(canonical);
        }
        else
        {
            values.Clear();
            values.Add(canonical);
        }
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }

    /// <summary>Bir facet key'inin değerlerini okur (yoksa boş liste). Görünüm/eşleme yardımcıları için.</summary>
    public IReadOnlyList<string> GetFacetValues(string key) =>
        Facets.TryGetValue(key, out var values) ? values : [];

    /// <summary>Markayı atar (030). Boş Id reddedilir.</summary>
    public ResultDomain SetBrand(Guid brandId)
    {
        if (brandId == Guid.Empty)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(BrandId), Code = CatalogResourceConstants.VALUE_EMPTY });
        BrandId = brandId;
        return ResultDomain.Ok();
    }

    /// <summary>Kategori üyeliği ekler (030). Zaten üyeyse no-op (Ok).</summary>
    public ResultDomain AddCategory(Guid categoryId)
    {
        if (!_categoryIds.Contains(categoryId))
            _categoryIds.Add(categoryId);
        return ResultDomain.Ok();
    }

    /// <summary>Kategori üyeliğini kaldırır (030). Üye değilse no-op (Ok).</summary>
    public ResultDomain RemoveCategory(Guid categoryId)
    {
        _categoryIds.Remove(categoryId);
        return ResultDomain.Ok();
    }

    /// <summary>Generik popülerlik sayaçlarını yazar (030'da sadeleşti: puan + puan-sayısı +
    /// satın-alma). Puan 0-5 (null = hiç yok); sayaçlar negatif olamaz. Satışa-uygunluğa girmez.</summary>
    public ResultDomain SetPopularity(int? rating, int ratingCount, int purchaseCount)
    {
        if (rating is < 0 or > 5)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(Rating), Code = CatalogResourceConstants.VALUE_INVALID });
        if (ratingCount < 0 || purchaseCount < 0)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(RatingCount), Code = CatalogResourceConstants.VALUE_INVALID });

        Rating = rating;
        RatingCount = ratingCount;
        PurchaseCount = purchaseCount;
        return ResultDomain.Ok();
    }

    /// <summary>Kompoze embedding metni (030; EC EmbeddingText.Build deseninin aggregate-içi hali).
    /// ANLAM girer: tip adı + ürün adı + facet'ler + açıklama. GİRMEZ: fiyat/stok/Gtin (kesin filtre
    /// işi). SAF — dış çağrı yok; embed boru hattı worker'da.</summary>
    public string BuildEmbeddingText(ProductTypes.ProductType? type)
    {
        return EmbeddingText.Build(Name, type?.Name, Facets, Description);
    }

    /// <summary>Varyantlı kompoze embedding metni (031): temel bölümlere ek "Seçenekler" satırı —
    /// yalnız bu ürünün varyantlarının kombinasyon değerleri, attribute-başına tekilleştirilmiş,
    /// ekleniş sırası korunur (deterministik). Fiyat/stok/Gtin/Sku GİRMEZ. SAF — dış çağrı yok.</summary>
    public string BuildEmbeddingText(ProductTypes.ProductType? type,
        IEnumerable<ProductVariants.ProductVariant> variants)
    {
        var optionGroups = new Dictionary<string, List<string>>();
        foreach (var pair in variants.Where(v => v.ProductId == Id).SelectMany(v => v.Combination.Pairs))
        {
            if (!optionGroups.TryGetValue(pair.Key, out var values))
                optionGroups[pair.Key] = values = new List<string>();
            if (!values.Contains(pair.Value))
                values.Add(pair.Value);
        }
        return EmbeddingText.Build(Name, type?.Name, Facets, Description, optionGroups);
    }
}
