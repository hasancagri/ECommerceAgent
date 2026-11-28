namespace Stock.Api.Tests;

// 031: Warehouse davranış testleri — test-first (İlke VI). CatalogDomainLab portu:
// depo yalnız adla doğar, ad zorunlu ve kırpılır (trim).
public class WarehouseTests
{
    [Fact]
    public void Create_ValidName_SetsTrimmedName()
    {
        var result = Warehouse.Create("  Merkez Depo  ");

        result.IsSuccess.ShouldBeTrue();
        result.Data!.Name.ShouldBe("Merkez Depo");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_EmptyName_ReturnsError(string? name)
    {
        var result = Warehouse.Create(name!);

        result.IsSuccess.ShouldBeFalse();
        result.Messages!.ShouldContain(m => m.Code == StockResourceConstants.WAREHOUSE_NAME_REQUIRED);
    }
}
