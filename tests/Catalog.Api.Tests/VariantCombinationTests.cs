using Catalog.Api.Domains.ProductTypes;

namespace Catalog.Api.Tests;

// 031: VariantCombination VO (lab portu) — tip şemasının Variant-rollü eksenine KANONİK snap;
// şema-dışı key / sözlük-dışı değer / çift key / boş kombinasyon red.
public class VariantCombinationTests
{
    static ProductType ComputerType()
    {
        var t = ProductType.Create("COMPUTER").Data!;
        var ram = AttributeDefinition.Create("ram", AttributeRole.Variant, true, new[] { "8GB", "16GB", "32GB" }).Data!;
        ram.AddAlias("16 GB", "16GB");
        t.AddAttribute(ram);
        t.AddAttribute(AttributeDefinition.Create("cpu", AttributeRole.Variant, true, new[] { "i5", "i7" }).Data!);
        t.AddAttribute(AttributeDefinition.Create("os", AttributeRole.Facet, false, new[] { "Windows", "Linux" }).Data!);
        return t;
    }

    [Fact]
    public void Create_RawCaseVariant_SnapsToCanonical()
    {
        var r = VariantCombination.Create(ComputerType(), new[] { ("ram", "16 gb"), ("cpu", "I7") });
        r.IsSuccess.ShouldBeTrue();
        r.Data!.Pairs.ShouldContain(("ram", "16GB"));
        r.Data.Pairs.ShouldContain(("cpu", "i7"));
    }

    [Fact]
    public void Create_ValueNotInVocabulary_ReturnsError()
    {
        var r = VariantCombination.Create(ComputerType(), new[] { ("ram", "48GB") });
        r.IsSuccess.ShouldBeFalse();
        r.Messages!.Single().Code.ShouldBe(CatalogResourceConstants.VARIANT_VALUE_NOT_ALLOWED);
    }

    [Fact]
    public void Create_KeyNotVariantRole_ReturnsError()
    {
        // "os" şemada var ama Facet-rollü — varyant ekseni DEĞİL
        var r = VariantCombination.Create(ComputerType(), new[] { ("os", "Windows") });
        r.IsSuccess.ShouldBeFalse();
        r.Messages!.Single().Code.ShouldBe(CatalogResourceConstants.VARIANT_ATTRIBUTE_NOT_IN_SCHEMA);
    }

    [Fact]
    public void Create_KeyNotInSchema_ReturnsError() =>
        VariantCombination.Create(ComputerType(), new[] { ("hız", "3GHz") }).IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_AliasValue_SnapsToCanonical()
    {
        var r = VariantCombination.Create(ComputerType(), new[] { ("ram", "16 GB") });
        r.Data!.Pairs.ShouldContain(("ram", "16GB"));
    }

    [Fact]
    public void Create_DuplicateKey_ReturnsError() =>
        VariantCombination.Create(ComputerType(), new[] { ("ram", "8GB"), ("ram", "16GB") })
            .IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_Empty_ReturnsError() =>
        VariantCombination.Create(ComputerType(), Array.Empty<(string, string)>()).IsSuccess.ShouldBeFalse();
}
