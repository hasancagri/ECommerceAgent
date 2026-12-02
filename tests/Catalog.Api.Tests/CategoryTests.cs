using Catalog.Api.Domains.Categories;

namespace Catalog.Api.Tests;

public class CategoryTests
{
    [Fact]
    public void Create_NullParent_IsRoot()
    {
        var c = Category.Create("Elektronik").Data!;
        c.ParentCategoryId.ShouldBeNull();
        c.Name.ShouldBe("Elektronik");
    }

    [Fact]
    public void Create_EmptyName_ReturnsError() => Category.Create("  ").IsSuccess.ShouldBeFalse();

    [Fact]
    public void SetParent_ValidId_UpdatesParent()
    {
        var c = Category.Create("Telefon").Data!;
        var parentId = Guid.NewGuid();
        c.SetParent(parentId).IsSuccess.ShouldBeTrue();
        c.ParentCategoryId.ShouldBe(parentId);
    }

    [Fact]
    public void SetParent_SelfReference_ReturnsError()
    {
        var c = Category.Create("Telefon").Data!;
        c.SetParent(c.Id).IsSuccess.ShouldBeFalse();
        c.ParentCategoryId.ShouldBeNull();
    }
}
