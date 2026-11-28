namespace Catalog.Api.Domains.Currencies;

/// <summary>Para birimi (031 — lab portu). Kod + birincil-paraya oran. Sistem tek-para (TRY)
/// varsayımıyla sürer; model çok-para taşır (referans). Tüketicisi sonraki dilim.</summary>
public class Currency : AggregateRoot
{
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public decimal Rate { get; private set; }
    public bool Published { get; private set; } = true;

    private Currency() { }

    /// <summary>Para birimi oluşturur. Kod boş → Error; oran ≤ 0 → Error. Kod büyük harfe çevrilir.</summary>
    public static ResultDomain<Currency> Create(string code, string name, decimal rate)
    {
        if (string.IsNullOrWhiteSpace(code))
            return ResultDomain<Currency>.Error(new MessageItem
            { Property = nameof(Code), Code = CatalogResourceConstants.CURRENCY_CODE_REQUIRED });
        if (rate <= 0)
            return ResultDomain<Currency>.Error(new MessageItem
            { Property = nameof(Rate), Code = CatalogResourceConstants.CURRENCY_RATE_INVALID });
        return ResultDomain<Currency>.Ok(new Currency
        { Code = code.Trim().ToUpperInvariant(), Name = name.Trim(), Rate = rate });
    }

    /// <summary>Döviz oranını günceller. ≤ 0 → Error.</summary>
    public ResultDomain SetRate(decimal rate)
    {
        if (rate <= 0)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(Rate), Code = CatalogResourceConstants.CURRENCY_RATE_INVALID });
        Rate = rate;
        UpdatedTime = DateTime.UtcNow;
        return ResultDomain.Ok();
    }
}
