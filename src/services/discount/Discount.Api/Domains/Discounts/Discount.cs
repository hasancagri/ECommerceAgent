namespace Discount.Api.Domains.Discounts;

/// <summary>İndirimin neye uygulandığı (nop DiscountType damıtımı; Manufacturers düşürüldü).</summary>
public enum DiscountType { OrderTotal, OrderSubTotal, Skus, Categories, Shipping }

/// <summary>Kullanım sınırı tipi (nop DiscountLimitationType).</summary>
public enum DiscountLimitation { Unlimited, NTimesOnly, NTimesPerCustomer }

/// <summary>İndirim aggregate'i (031 — CatalogDomainLab portu; nop Discount damıtımı). Yüzde VEYA
/// sabit tutar, üst sınır, tarih penceresi, opsiyonel kupon, kullanım limiti. Campaign'den zengin —
/// zaman DIŞARIDAN verilir (IsActiveAt), domain saat okumaz. Campaign DURUR, bu aggregate ayrı eksen.</summary>
public class Discount : AggregateRoot
{
    public string Name { get; private set; } = default!;
    public DiscountType Type { get; private set; }
    public bool UsePercentage { get; private set; }
    public decimal Percentage { get; private set; }
    public Money? Amount { get; private set; }
    public decimal? MaximumDiscountAmount { get; private set; }
    public DateTime? StartDateUtc { get; private set; }
    public DateTime? EndDateUtc { get; private set; }
    public bool RequiresCouponCode { get; private set; }
    public string? CouponCode { get; private set; }
    public DiscountLimitation Limitation { get; private set; } = DiscountLimitation.Unlimited;
    public int? LimitationTimes { get; private set; }
    public int TimesUsed { get; private set; }

    private Discount()
    {
    }

    /// <summary>Yüzde-temelli indirim. Ad boş → Error; yüzde (0,100] dışı → Error.</summary>
    public static ResultDomain<Discount> CreatePercentage(string name, DiscountType type, decimal percentage)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain<Discount>.Error(new MessageItem
            { Property = nameof(Name), Code = DiscountResourceConstants.DISCOUNT_NAME_REQUIRED });
        if (percentage <= 0 || percentage > 100)
            return ResultDomain<Discount>.Error(new MessageItem
            { Property = nameof(Percentage), Code = DiscountResourceConstants.DISCOUNT_PERCENTAGE_INVALID });

        return ResultDomain<Discount>.Ok(new Discount
        {
            Name = name.Trim(), Type = type, UsePercentage = true, Percentage = percentage
        });
    }

    /// <summary>Sabit-tutar indirim. Ad boş → Error; tutar ≤ 0 → Error.</summary>
    public static ResultDomain<Discount> CreateFixed(string name, DiscountType type, Money amount)
    {
        if (string.IsNullOrWhiteSpace(name))
            return ResultDomain<Discount>.Error(new MessageItem
            { Property = nameof(Name), Code = DiscountResourceConstants.DISCOUNT_NAME_REQUIRED });
        if (amount.Amount <= 0)
            return ResultDomain<Discount>.Error(new MessageItem
            { Property = nameof(Amount), Code = DiscountResourceConstants.DISCOUNT_AMOUNT_INVALID });

        return ResultDomain<Discount>.Ok(new Discount
        {
            Name = name.Trim(), Type = type, UsePercentage = false, Amount = amount
        });
    }

    /// <summary>Yüzde indirimler için üst sınır tutarı.</summary>
    public ResultDomain SetMaximumDiscountAmount(decimal max)
    {
        MaximumDiscountAmount = max;
        return ResultDomain.Ok();
    }

    /// <summary>Geçerlilik penceresi. Bitiş başlangıçtan önceyse Error.</summary>
    public ResultDomain SetDateRange(DateTime startUtc, DateTime endUtc)
    {
        if (endUtc < startUtc)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(EndDateUtc), Code = DiscountResourceConstants.DISCOUNT_DATE_RANGE_INVALID });
        StartDateUtc = startUtc;
        EndDateUtc = endUtc;
        return ResultDomain.Ok();
    }

    /// <summary>Kupon kodu atar (kupon zorunlu olur). Boş kod → Error.</summary>
    public ResultDomain SetCoupon(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return ResultDomain.Error(new MessageItem
            { Property = nameof(CouponCode), Code = DiscountResourceConstants.DISCOUNT_COUPON_REQUIRED });
        RequiresCouponCode = true;
        CouponCode = code.Trim();
        return ResultDomain.Ok();
    }

    /// <summary>Kullanım sınırını atar.</summary>
    public ResultDomain SetLimitation(DiscountLimitation limitation, int? times)
    {
        Limitation = limitation;
        LimitationTimes = times;
        return ResultDomain.Ok();
    }

    /// <summary>Verilen anın geçerlilik penceresinde olup olmadığı. Pencere yoksa her zaman aktif.</summary>
    public bool IsActiveAt(DateTime atUtc)
    {
        if (StartDateUtc.HasValue && atUtc < StartDateUtc.Value) return false;
        if (EndDateUtc.HasValue && atUtc > EndDateUtc.Value) return false;
        return true;
    }

    /// <summary>Kupon doğrular. Kupon zorunlu değilse her zaman true.</summary>
    public bool ValidateCoupon(string? code) =>
        !RequiresCouponCode || string.Equals(code?.Trim(), CouponCode, StringComparison.OrdinalIgnoreCase);

    /// <summary>Verilen tutara düşecek indirimi hesaplar (yüzde → oran, üst sınırla; sabit → tutar).</summary>
    public decimal CalculateDiscount(decimal amount)
    {
        var raw = UsePercentage ? amount * Percentage / 100m : (Amount?.Amount ?? 0m);
        if (MaximumDiscountAmount.HasValue && raw > MaximumDiscountAmount.Value)
            raw = MaximumDiscountAmount.Value;
        return Math.Max(0m, raw);
    }

    /// <summary>Bir kullanım kaydeder. NTimes limitleri aşılıyorsa Error.</summary>
    public ResultDomain RecordUsage()
    {
        if (Limitation != DiscountLimitation.Unlimited && LimitationTimes.HasValue && TimesUsed >= LimitationTimes.Value)
            return ResultDomain.Error(new MessageItem
            { Property = nameof(TimesUsed), Code = DiscountResourceConstants.DISCOUNT_USAGE_EXCEEDED });
        TimesUsed++;
        return ResultDomain.Ok();
    }
}
