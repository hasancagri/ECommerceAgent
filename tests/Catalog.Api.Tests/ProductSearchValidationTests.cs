using Catalog.Api.Domains.ProductTypes;

namespace Catalog.Api.Tests;

// 030: şema-temelli facet doğrulama (TaxonomyFacetValidator'ın halefi) — saf birim (tip listesi parametre).
public class ProductSearchValidationTests
{
    static Catalog.Api.Domains.ProductTypes.ProductType BookType()
    {
        var t = Catalog.Api.Domains.ProductTypes.ProductType.Create("BOOK").Data!;
        var genre = AttributeDefinition.Create("genre", AttributeRole.Facet, false,
            new[] { "roman", "öykü", "polisiye" }).Data!;
        genre.AddAlias("romanlar", "roman");
        t.AddAttribute(genre);
        t.AddAttribute(AttributeDefinition.Create("mood", AttributeRole.Facet, false,
            new[] { "mizahi", "karanlık" }, allowsMultiple: true).Data!);
        t.AddAttribute(AttributeDefinition.Create("format", AttributeRole.Variant, true,
            new[] { "Ciltli", "Karton" }).Data!);
        return t;
    }

    static SchemaFacetValidation.FacetValidationResult Validate(
        Dictionary<string, IReadOnlyList<string>> facets) =>
        SchemaFacetValidation.Validate([BookType()], facets);

    [Fact]
    public void Validate_KnownValues_PassesCanonicalized()
    {
        var r = Validate(new() { ["genre"] = new[] { "ROMAN" }, ["mood"] = new[] { "mizahi" } });
        r.IsValid.ShouldBeTrue();
        r.Canonical["genre"].Single().ShouldBe("roman");
    }

    [Fact]
    public void Validate_AliasValue_Canonicalizes()
    {
        var r = Validate(new() { ["genre"] = new[] { "romanlar" } });
        r.IsValid.ShouldBeTrue();
        r.Canonical["genre"].Single().ShouldBe("roman");
    }

    [Fact]
    public void Validate_UnknownValue_ReturnsInvalid()
    {
        var r = Validate(new() { ["genre"] = new[] { "ansiklopedi" } });
        r.IsValid.ShouldBeFalse();
        r.InvalidKey.ShouldBe("genre");
        r.InvalidValue.ShouldBe("ansiklopedi");
    }

    [Fact]
    public void Validate_UnknownKey_ReturnsInvalidKey()
    {
        var r = Validate(new() { ["renk"] = new[] { "mavi" } });
        r.IsValid.ShouldBeFalse();
        r.InvalidKey.ShouldBe("renk");
    }

    [Fact]
    public void Validate_VariantRoleKey_RejectedAsFacet()
    {
        // format Variant-rollü — facet filtresi olarak kullanılamaz.
        var r = Validate(new() { ["format"] = new[] { "Ciltli" } });
        r.IsValid.ShouldBeFalse();
        r.InvalidKey.ShouldBe("format");
    }

    [Fact]
    public void Validate_EmptyInput_Passes()
    {
        SchemaFacetValidation.Validate([BookType()], null).IsValid.ShouldBeTrue();
    }
}
