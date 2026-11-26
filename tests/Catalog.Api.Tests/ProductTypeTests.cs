using Catalog.Api.Domains.ProductTypes;

namespace Catalog.Api.Tests;

public class ProductTypeTests
{
    static AttributeDefinition Color() =>
        AttributeDefinition.Create("color", AttributeRole.Variant, true, new[] { "Siyah", "Beyaz", "Kırmızı" }).Data!;

    [Fact]
    public void Create_EmptyName_ReturnsError() => ProductType.Create("  ").IsSuccess.ShouldBeFalse();

    [Fact]
    public void AddAttribute_New_AppendsToSchema()
    {
        var t = ProductType.Create("SHOES").Data!;
        t.AddAttribute(Color()).IsSuccess.ShouldBeTrue();
        t.Attributes.Count.ShouldBe(1);
    }

    [Fact]
    public void AddAttribute_DuplicateKey_ReturnsError()
    {
        var t = ProductType.Create("SHOES").Data!;
        t.AddAttribute(Color());
        t.AddAttribute(AttributeDefinition.Create("COLOR", AttributeRole.Facet, false).Data!)
            .IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Find_ExistingKey_CaseInsensitive()
    {
        var t = ProductType.Create("SHOES").Data!;
        t.AddAttribute(Color());
        t.Find("COLOR").ShouldNotBeNull();
        t.Find("nope").ShouldBeNull();
    }

    [Fact]
    public void Create_EmptyKey_ReturnsError() =>
        AttributeDefinition.Create("  ", AttributeRole.Facet, false).IsSuccess.ShouldBeFalse();

    [Fact]
    public void Canonicalize_CaseInsensitiveMatch_ReturnsStoredCanonical()
    {
        Color().Canonicalize("siyah").ShouldBe("Siyah");
        Color().Canonicalize("mor").ShouldBeNull();
    }

    [Fact]
    public void Canonicalize_FreeTextAttribute_TrimsAnyNonEmpty()
    {
        var free = AttributeDefinition.Create("author", AttributeRole.Facet, false).Data!;
        free.Canonicalize("  Dostoyevski ").ShouldBe("Dostoyevski");
        free.Canonicalize("  ").ShouldBeNull();
    }

    [Fact]
    public void AddAlias_CanonicalInVocab_MapsAliasToCanonical()
    {
        var c = Color();
        c.AddAlias("antrasit", "Siyah").IsSuccess.ShouldBeTrue();
        c.Canonicalize("Antrasit").ShouldBe("Siyah");
    }

    [Fact]
    public void AddAlias_CanonicalNotInVocab_ReturnsError() =>
        Color().AddAlias("eflatun", "Mor").IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_AllowsMultiple_SetsFlag()
    {
        var multi = AttributeDefinition.Create("theme", AttributeRole.Facet, false,
            new[] { "aile", "savaş" }, allowsMultiple: true).Data!;
        multi.AllowsMultiple.ShouldBeTrue();
        Color().AllowsMultiple.ShouldBeFalse();
    }
}
