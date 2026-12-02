using Catalog.Api.Domains.TaxCategories;

namespace Catalog.Api.Tests;

// 031: TaxCategory aggregate (lab portu) — vergi sınıfı kimliği (oran hesabı bu modelde değil).
public class TaxCategoryTests
{
    [Fact]
    public void Create_EmptyName_ReturnsError() => TaxCategory.Create("  ").IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_Valid_SetsName()
    {
        var t = TaxCategory.Create("KDV %20", 1).Data!;
        t.Name.ShouldBe("KDV %20");
        t.DisplayOrder.ShouldBe(1);
    }

    [Fact]
    public void Rename_Empty_ReturnsError()
    {
        var t = TaxCategory.Create("KDV %20").Data!;
        t.Rename("").IsSuccess.ShouldBeFalse();
        t.Name.ShouldBe("KDV %20");
    }
}
