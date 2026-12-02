namespace Catalog.Api.Tests;

// 031: Dimensions VO (lab portu) — negatif değer red; birimler VO-içi enum.
public class DimensionsTests
{
    [Fact]
    public void Create_AllNonNegative_SetsAllFields()
    {
        var r = Dimensions.Create(0.5m, WeightUnit.Kilogram, 10m, 20m, 30m, LengthUnit.Centimeter);
        r.IsSuccess.ShouldBeTrue();
        var d = r.Data!;
        d.Weight.ShouldBe(0.5m);
        d.WeightUnit.ShouldBe(WeightUnit.Kilogram);
        d.Width.ShouldBe(10m);
        d.Height.ShouldBe(20m);
        d.Length.ShouldBe(30m);
        d.LengthUnit.ShouldBe(LengthUnit.Centimeter);
    }

    [Fact]
    public void Create_NegativeWeight_ReturnsError() =>
        Dimensions.Create(-1m, WeightUnit.Gram, 1m, 1m, 1m, LengthUnit.Meter).IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_NegativeLength_ReturnsError() =>
        Dimensions.Create(1m, WeightUnit.Gram, 1m, 1m, -1m, LengthUnit.Meter).IsSuccess.ShouldBeFalse();
}
