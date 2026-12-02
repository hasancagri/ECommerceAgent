using Catalog.Api.Domains.Currencies;

namespace Catalog.Api.Tests;

// 031: Currency aggregate (lab portu) — kod + birincil-paraya oran; model çok-para taşır (referans),
// sistem tek-para (TRY) varsayımıyla sürer.
public class CurrencyTests
{
    [Fact]
    public void Create_EmptyCode_ReturnsError() =>
        Currency.Create("  ", "Türk Lirası", 1m).IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_NonPositiveRate_ReturnsError() =>
        Currency.Create("TRY", "Türk Lirası", 0m).IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_Valid_UppercasesCodeAndSetsFields()
    {
        var c = Currency.Create("try", "Türk Lirası", 1m).Data!;
        c.Code.ShouldBe("TRY");
        c.Rate.ShouldBe(1m);
        c.Published.ShouldBeTrue();
    }

    [Fact]
    public void SetRate_NonPositive_ReturnsError()
    {
        var c = Currency.Create("TRY", "Türk Lirası", 1m).Data!;
        c.SetRate(-2m).IsSuccess.ShouldBeFalse();
    }
}
