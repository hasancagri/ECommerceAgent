using Catalog.Api.Domains.Brands;

namespace Catalog.Api.Tests;

public class BrandTests
{
    [Fact]
    public void Create_NonEmptyName_SetsName()
    {
        var r = Brand.Create("Penguin", "yayıncı");
        r.IsSuccess.ShouldBeTrue();
        r.Data!.Name.ShouldBe("Penguin");
        r.Data.Description.ShouldBe("yayıncı");
    }

    [Fact]
    public void Create_EmptyName_ReturnsError() => Brand.Create("  ").IsSuccess.ShouldBeFalse();

    [Fact]
    public void Rename_NonEmpty_UpdatesName()
    {
        var b = Brand.Create("Old").Data!;
        b.Rename("New").IsSuccess.ShouldBeTrue();
        b.Name.ShouldBe("New");
    }

    [Fact]
    public void Rename_Empty_ReturnsError()
    {
        var b = Brand.Create("Old").Data!;
        b.Rename("").IsSuccess.ShouldBeFalse();
        b.Name.ShouldBe("Old");
    }
}
