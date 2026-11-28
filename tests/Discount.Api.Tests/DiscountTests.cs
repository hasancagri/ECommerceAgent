namespace Discount.Api.Tests;

// Sınıf adı proje kök namespace'iyle (Discount.Api → Discount) çakışır; namespace-içi alias şart.
using Discount = global::Discount.Api.Domains.Discounts.Discount;

// 031: Discount davranış testleri — test-first (İlke VI), lab (CatalogDomainLab) birebir port.
// Zaman DIŞARIDAN verilir (IsActiveAt), domain saat okumaz; yüzde VEYA sabit tutar, üst sınır,
// opsiyonel kupon, kullanım limiti.
public class DiscountTests
{
    [Fact]
    public void CreatePercentage_Over100_ReturnsError() =>
        Discount.CreatePercentage("Yaz", DiscountType.OrderTotal, 150m).IsSuccess.ShouldBeFalse();

    [Fact]
    public void CreatePercentage_Valid_SetsRate()
    {
        var d = Discount.CreatePercentage("Yaz", DiscountType.OrderTotal, 20m).Data!;
        d.UsePercentage.ShouldBeTrue();
        d.Percentage.ShouldBe(20m);
    }

    [Fact]
    public void CreateFixed_NonPositive_ReturnsError() =>
        Discount.CreateFixed("X", DiscountType.OrderTotal, Money.Zero()).IsSuccess.ShouldBeFalse();

    [Fact]
    public void CalculateDiscount_Percentage_AppliesRate()
    {
        var d = Discount.CreatePercentage("Yaz", DiscountType.OrderTotal, 10m).Data!;
        d.CalculateDiscount(200m).ShouldBe(20m);
    }

    [Fact]
    public void CalculateDiscount_PercentageWithCap_CapsAtMax()
    {
        var d = Discount.CreatePercentage("Yaz", DiscountType.OrderTotal, 50m).Data!;
        d.SetMaximumDiscountAmount(30m);
        d.CalculateDiscount(200m).ShouldBe(30m);
    }

    [Fact]
    public void CalculateDiscount_Fixed_ReturnsAmount()
    {
        var d = Discount.CreateFixed("X", DiscountType.OrderTotal, Money.Create(15m)!).Data!;
        d.CalculateDiscount(200m).ShouldBe(15m);
    }

    [Fact]
    public void SetDateRange_EndBeforeStart_ReturnsError()
    {
        var d = Discount.CreatePercentage("Yaz", DiscountType.OrderTotal, 10m).Data!;
        var start = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        d.SetDateRange(start, start.AddDays(-1)).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void IsActiveAt_WithinWindow_ReturnsTrue()
    {
        var d = Discount.CreatePercentage("Yaz", DiscountType.OrderTotal, 10m).Data!;
        var start = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        d.SetDateRange(start, start.AddDays(10));
        d.IsActiveAt(start.AddDays(5)).ShouldBeTrue();
        d.IsActiveAt(start.AddDays(20)).ShouldBeFalse();
    }

    [Fact]
    public void ValidateCoupon_Match_ReturnsTrue()
    {
        var d = Discount.CreatePercentage("Yaz", DiscountType.OrderTotal, 10m).Data!;
        d.SetCoupon("YAZ10");
        d.ValidateCoupon("YAZ10").ShouldBeTrue();
        d.ValidateCoupon("WRONG").ShouldBeFalse();
    }

    [Fact]
    public void RecordUsage_NTimesOnly_BlocksAfterLimit()
    {
        var d = Discount.CreatePercentage("Yaz", DiscountType.OrderTotal, 10m).Data!;
        d.SetLimitation(DiscountLimitation.NTimesOnly, 1);
        d.RecordUsage().IsSuccess.ShouldBeTrue();
        d.RecordUsage().IsSuccess.ShouldBeFalse();
    }
}
