namespace Catalog.Api.Tests;

// 031: Sku VO (lab portu) — boş/whitespace red, trim.
public class SkuTests
{
    [Fact]
    public void Create_NonEmpty_TrimsAndSets()
    {
        var sku = Sku.Create("  ABC-123  ");
        sku.ShouldNotBeNull();
        sku.Value.ShouldBe("ABC-123");
    }

    [Fact]
    public void Create_Whitespace_ReturnsNull() => Sku.Create("   ").ShouldBeNull();
}
