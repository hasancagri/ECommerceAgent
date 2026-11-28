namespace Discount.Api.Constants;

// Discount context'ine özel hata kodu sabitleri (Result pattern: Code kaynak sabitidir).
public static class DiscountResourceConstants
{
    // Guard: ProductId boş Guid.
    public const string CAMPAIGN_PRODUCT_REQUIRED = "DISCOUNT_CAMPAIGN_PRODUCT_REQUIRED";

    // Guard: oran %1-%90 aralığı dışında.
    public const string CAMPAIGN_RATE_INVALID = "DISCOUNT_CAMPAIGN_RATE_INVALID";

    // Guard: zaman penceresi geçersiz (bitiş ≤ başlangıç).
    public const string CAMPAIGN_WINDOW_INVALID = "DISCOUNT_CAMPAIGN_WINDOW_INVALID";

    // 031: zengin Discount aggregate guard'ları (lab portu — Campaign DURUR).
    public const string DISCOUNT_NAME_REQUIRED = "DISCOUNT_NAME_REQUIRED";
    public const string DISCOUNT_PERCENTAGE_INVALID = "DISCOUNT_PERCENTAGE_INVALID";
    public const string DISCOUNT_AMOUNT_INVALID = "DISCOUNT_AMOUNT_INVALID";
    public const string DISCOUNT_DATE_RANGE_INVALID = "DISCOUNT_DATE_RANGE_INVALID";
    public const string DISCOUNT_COUPON_REQUIRED = "DISCOUNT_COUPON_REQUIRED";
    public const string DISCOUNT_USAGE_EXCEEDED = "DISCOUNT_USAGE_EXCEEDED";
}
