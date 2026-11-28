namespace Discount.Api.Domains.Discounts.ValueObjects;

// Discount aggregate'inin value object'leri — aggregate başına TEK dosya (VO başına ayrı dosya açılmaz).

/// <summary>
/// Para değeri (tutar + para birimi). Değeriyle tanımlı value object — kimliği yok.
/// Tutar çıplak decimal yerine birim taşıyan VO'ya sarılır (invariant: tutar >= 0).
/// Catalog'daki Money ile BİLİNÇLİ TEKRAR — BC izolasyonu, Catalog'a referans verilmez.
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
