namespace Discount.Api.Tests;

// Sınıf adı proje kök namespace'iyle (Discount.Api → Discount) çakışır; namespace-içi alias şart.
using Discount = global::Discount.Api.Domains.Discounts.Discount;

// 031: İndirim çakışma kuralı testleri (lab portu) — hedefte ≤1 etkin indirim, SON-BAŞLAYAN-KAZANIR;
// pencersiz indirim hep aktif, başlangıcı "en eski" sayılır (pencereli olan onu yener).
public class DiscountSelectionTests
{
    private static readonly DateTime Now = new(2026, 6, 10, 0, 0, 0, DateTimeKind.Utc);

    private static Discount Pct(string name, decimal pct, DateTime start)
    {
        var d = Discount.CreatePercentage(name, DiscountType.OrderTotal, pct).Data!;
        d.SetDateRange(start, start.AddDays(30));
        return d;
    }

    [Fact]
    public void SelectWinner_MultipleActive_LastStartedWins()
    {
        // EC CampaignSelection kuralı: üründe ≤1 etkin indirim, son-gelen-kazanır
        var early = Pct("Erken", 20m, Now.AddDays(-10));
        var late = Pct("Geç", 10m, Now.AddDays(-2));
        DiscountSelection.SelectWinner(new[] { early, late }, Now).ShouldBe(late);
    }

    [Fact]
    public void SelectWinner_InactiveExcluded_ReturnsActiveOne()
    {
        var expired = Pct("Bitti", 50m, Now.AddDays(-60)); // penceresi kapandı
        var active = Pct("Aktif", 10m, Now.AddDays(-1));
        DiscountSelection.SelectWinner(new[] { expired, active }, Now).ShouldBe(active);
    }

    [Fact]
    public void SelectWinner_NoneActive_ReturnsNull()
    {
        var expired = Pct("Bitti", 50m, Now.AddDays(-60));
        DiscountSelection.SelectWinner(new[] { expired }, Now).ShouldBeNull();
    }

    [Fact]
    public void SelectWinner_WindowlessDiscount_TreatedAsActive()
    {
        var windowless = Discount.CreatePercentage("Hep", DiscountType.OrderTotal, 5m).Data!;
        DiscountSelection.SelectWinner(new[] { windowless }, Now).ShouldBe(windowless);
    }
}
