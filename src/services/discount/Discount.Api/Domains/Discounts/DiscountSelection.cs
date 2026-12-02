namespace Discount.Api.Domains.Discounts;

/// <summary>İndirim çakışma kuralı (CampaignSelection generiği): hedefte ≤1 etkin indirim,
/// SON-BAŞLAYAN-KAZANIR. Aggregate değil — saf seçim mantığı (iki discount'u tek aggregate göremez);
/// çağıran (checkout süreci) aday listeyi verir. Pencersiz indirim hep aktif sayılır,
/// başlangıcı "en eski" kabul edilir (pencereli olan onu yener).</summary>
public static class DiscountSelection
{
    public static Discount? SelectWinner(IEnumerable<Discount> candidates, DateTime atUtc) =>
        candidates
            .Where(d => d.IsActiveAt(atUtc))
            .OrderByDescending(d => d.StartDateUtc ?? DateTime.MinValue)
            .FirstOrDefault();
}
