namespace Catalog.Api.Domains.ProductVariants;

/// <summary>Satılabilir birim (031 — CatalogDomainLab portu). Grouped Product'ın bir varyantı:
/// kendi Sku/Gtin/fiyat/stok + şema-kanonik boyut-değer kombinasyonu (ör. binding=Karton).
/// Kitapta her format (ciltli/karton/e-kitap) ayrı ISBN taşır — barkod bu seviyede yaşar.
/// Stok yazarı ŞİMDİLİK Catalog (VariantStockChanged kablosu sonraki dilim).</summary>
public class ProductVariant : AggregateRoot
{
    public Guid ProductId { get; private set; }
    public Sku Sku { get; private set; } = default!;
    public GtinValue? Gtin { get; private set; }
    public Money? Price { get; private set; }
    public int StockCount { get; private set; }
    public VariantCombination Combination { get; private set; } = default!;

    /// <summary>Satılabilir = fiyat > 0 ∧ stok > 0. Türetilmiş saf getter.</summary>
    public bool IsSalable => Price is { Amount: > 0 } && StockCount > 0;

    private ProductVariant() { }

    /// <summary>Varyant oluşturur. Negatif stok red; fiyat verilmişse >0 (fiyatsız doğabilir —
    /// satış-dışı, 001 deseni).</summary>
    public static ResultDomain<ProductVariant> Create(
        Guid productId, Sku sku, VariantCombination combination, Money? price = null, int stockCount = 0,
        GtinValue? gtin = null)
    {
        if (stockCount < 0)
            return ResultDomain<ProductVariant>.Error(new MessageItem
            { Property = nameof(StockCount), Code = CatalogResourceConstants.VALUE_INVALID });
        if (price is { Amount: <= 0 })
            return ResultDomain<ProductVariant>.Error(new MessageItem
            { Property = nameof(Price), Code = CatalogResourceConstants.PRODUCT_PRICE_REQUIRED });
        return ResultDomain<ProductVariant>.Ok(new ProductVariant
        {
            ProductId = productId,
            Sku = sku,
            Gtin = gtin,
            Combination = combination,
            Price = price,
            StockCount = stockCount
        });
    }

    /// <summary>Varyantın barkodunu (GTIN/ISBN) atar.</summary>
    public ResultDomain SetGtin(GtinValue gtin)
    {
        Gtin = gtin;
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }

    /// <summary>Varyant fiyatını atar. Tutar <= 0 ise Error.</summary>
    public ResultDomain SetPrice(Money price)
    {
        if (price.Amount <= 0)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(Price), Code = CatalogResourceConstants.PRODUCT_PRICE_REQUIRED });
        Price = price;
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }

    /// <summary>Varyant stok adedini atar (mutlak değer). Negatif red.</summary>
    public ResultDomain SetStockCount(int count)
    {
        if (count < 0)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(StockCount), Code = CatalogResourceConstants.VALUE_INVALID });
        StockCount = count;
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }
}
