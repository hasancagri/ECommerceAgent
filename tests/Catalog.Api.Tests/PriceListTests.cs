using Catalog.Api.Domains.PriceLists;

namespace Catalog.Api.Tests;

// 031: PriceList aggregate (lab portu) — rol-hedefli, zaman-pencereli, stratejili B2B fiyat listesi.
public class PriceListTests
{
    static PriceList NewList() =>
        PriceList.Create("Bayi", PriceCalculationType.DiscountPercentage, 10m).Data!;

    [Fact]
    public void Create_EmptyName_ReturnsError() =>
        PriceList.Create("  ", PriceCalculationType.FixedPrice, 0m).IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_PercentageOver100_ReturnsError() =>
        PriceList.Create("Bayi", PriceCalculationType.DiscountPercentage, 150m).IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_Valid_IsActiveNoItems()
    {
        var pl = NewList();
        pl.Active.ShouldBeTrue();
        pl.Items.ShouldBeEmpty();
    }

    [Fact]
    public void AddItem_New_AppendsOverride()
    {
        var pl = NewList();
        pl.AddItem(Guid.NewGuid(), Money.Create(50m)!).IsSuccess.ShouldBeTrue();
        pl.Items.Count.ShouldBe(1);
    }

    [Fact]
    public void AddCustomerRole_Duplicate_NoDuplicateEntry()
    {
        var pl = NewList();
        var role = Guid.NewGuid();
        pl.AddCustomerRole(role);
        pl.AddCustomerRole(role).IsSuccess.ShouldBeTrue();
        pl.CustomerRoleIds.Count(x => x == role).ShouldBe(1);
    }

    [Fact]
    public void SetDateRange_EndBeforeStart_ReturnsError()
    {
        var pl = NewList();
        var start = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        pl.SetDateRange(start, start.AddDays(-1)).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void IsActiveAt_WithinWindow_ReturnsTrue()
    {
        var pl = NewList();
        var start = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        pl.SetDateRange(start, start.AddDays(10));
        pl.IsActiveAt(start.AddDays(3)).ShouldBeTrue();
        pl.IsActiveAt(start.AddDays(30)).ShouldBeFalse();
    }
}
