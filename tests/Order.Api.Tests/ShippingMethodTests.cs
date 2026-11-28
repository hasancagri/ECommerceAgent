namespace Order.Api.Tests;

// Lab ShippingTests'in ShippingMethod yarisi (031 portu; Warehouse Stock BC'de — kapsam disi).
public class ShippingMethodTests
{
    [Fact]
    public void Create_EmptyName_ReturnsError() =>
        ShippingMethod.Create("  ").IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_ValidName_SetsTrimmedName()
    {
        var r = ShippingMethod.Create(" Standart ", "3-5 is gunu", 1);
        r.IsSuccess.ShouldBeTrue();
        r.Data!.Name.ShouldBe("Standart");
        r.Data.Description.ShouldBe("3-5 is gunu");
        r.Data.DisplayOrder.ShouldBe(1);
    }
}
