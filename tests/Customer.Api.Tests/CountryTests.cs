namespace Customer.Api.Tests;

// Lab DirectoryTests'in Country/StateProvince kismi (031 portu) — Currency Catalog kapsaminda.
public class CountryTests
{
    [Fact]
    public void Create_EmptyName_ReturnsError()
    {
        var result = Country.Create("  ", "TR");

        result.IsSuccess.ShouldBeFalse();
        result.Messages!.ShouldContain(m => m.Code == CustomerResourceConstants.COUNTRY_NAME_REQUIRED);
    }

    [Fact]
    public void Create_Valid_SetsNameAndUppercaseIso()
    {
        var country = Country.Create("Türkiye", "tr").Data!;

        country.Name.ShouldBe("Türkiye");
        country.TwoLetterIsoCode.ShouldBe("TR");
        country.AllowsShipping.ShouldBeTrue();
        country.StateProvinces.ShouldBeEmpty();
    }

    [Fact]
    public void AddState_ValidName_AppendsState()
    {
        var country = Country.Create("Türkiye", "TR").Data!;

        country.AddState("İstanbul").IsSuccess.ShouldBeTrue();

        country.StateProvinces.Count.ShouldBe(1);
        country.StateProvinces[0].Name.ShouldBe("İstanbul");
    }

    [Fact]
    public void AddState_EmptyName_ReturnsError()
    {
        var country = Country.Create("Türkiye", "TR").Data!;

        var result = country.AddState("  ");

        result.IsSuccess.ShouldBeFalse();
        result.Messages!.ShouldContain(m => m.Code == CustomerResourceConstants.STATE_NAME_REQUIRED);
        country.StateProvinces.ShouldBeEmpty();
    }
}
