namespace Catalog.Api.Domains.PriceLists;

/// <summary>Fiyat hesap stratejisi (031 — nop PriceCalculationType damıtımı, lab portu).</summary>
public enum PriceCalculationType { FixedPrice, DiscountPercentage, MarkupPercentage }

/// <summary>Fiyat listesi kalemi — PriceList aggregate'inin child entity'si (ürün-özel fiyat ezmesi).</summary>
public class PriceListItem
{
    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public Money Price { get; private set; } = default!;

    private PriceListItem() { }

    internal static PriceListItem Create(Guid productId, Money price) =>
        new() { Id = Guid.NewGuid(), ProductId = productId, Price = price };
}

/// <summary>Fiyat listesi aggregate'i (031 — lab portu). Müşteri-rol hedefli, zaman pencereli,
/// hesap stratejili (sabit/indirim%/markup%) B2B fiyatlandırma. Discount'tan farkı: grup-temelli
/// fiyat, kupon değil. Ürün-özel ezmeler child kalemlerde. Tüketicisi sonraki dilim.</summary>
public class PriceList : AggregateRoot
{
    private readonly List<PriceListItem> _items = new();
    private readonly List<Guid> _customerRoleIds = new();

    public string Name { get; private set; } = default!;
    public bool Active { get; private set; } = true;
    public DateTime? StartDateUtc { get; private set; }
    public DateTime? EndDateUtc { get; private set; }
    public PriceCalculationType CalculationType { get; private set; }
    public decimal CalculationValue { get; private set; }
    public int Priority { get; private set; }
    public IReadOnlyList<PriceListItem> Items => _items;
    public IReadOnlyList<Guid> CustomerRoleIds => _customerRoleIds;

    private PriceList() { }

    /// <summary>Fiyat listesi oluşturur. Ad boş → Error; değer negatif → Error; yüzde
    /// stratejilerinde değer (0,100] dışı → Error.</summary>
    public static ResultDomain<PriceList> Create(string name, PriceCalculationType calculationType, decimal calculationValue)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain<PriceList>.Error(new MessageItem
            { Property = nameof(Name), Code = CatalogResourceConstants.PRICELIST_NAME_REQUIRED });
        if (calculationValue < 0)
            return ResultDomain<PriceList>.Error(new MessageItem
            { Property = nameof(CalculationValue), Code = CatalogResourceConstants.PRICELIST_VALUE_INVALID });
        var isPercentage = calculationType is PriceCalculationType.DiscountPercentage or PriceCalculationType.MarkupPercentage;
        if (isPercentage && (calculationValue <= 0 || calculationValue > 100))
            return ResultDomain<PriceList>.Error(new MessageItem
            { Property = nameof(CalculationValue), Code = CatalogResourceConstants.PRICELIST_VALUE_INVALID });
        return ResultDomain<PriceList>.Ok(new PriceList
        {
            Name = name.Trim(), CalculationType = calculationType, CalculationValue = calculationValue
        });
    }

    /// <summary>Geçerlilik penceresini atar. Bitiş başlangıçtan önceyse Error.</summary>
    public ResultDomain SetDateRange(DateTime startUtc, DateTime endUtc)
    {
        if (endUtc < startUtc)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(EndDateUtc), Code = CatalogResourceConstants.PRICELIST_DATE_RANGE_INVALID });
        StartDateUtc = startUtc;
        EndDateUtc = endUtc;
        return ResultDomain.Ok();
    }

    /// <summary>Ürün-özel fiyat ezmesi ekler.</summary>
    public ResultDomain AddItem(Guid productId, Money price)
    {
        _items.Add(PriceListItem.Create(productId, price));
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }

    /// <summary>Hedef müşteri rolü ekler. Zaten varsa no-op (Ok).</summary>
    public ResultDomain AddCustomerRole(Guid customerRoleId)
    {
        if (!_customerRoleIds.Contains(customerRoleId))
            _customerRoleIds.Add(customerRoleId);
        return ResultDomain.Ok();
    }

    /// <summary>Verilen anın aktif + pencere içinde olup olmadığı. Saf sorgu.</summary>
    public bool IsActiveAt(DateTime atUtc)
    {
        if (!Active) return false;
        if (StartDateUtc.HasValue && atUtc < StartDateUtc.Value) return false;
        if (EndDateUtc.HasValue && atUtc > EndDateUtc.Value) return false;
        return true;
    }
}
