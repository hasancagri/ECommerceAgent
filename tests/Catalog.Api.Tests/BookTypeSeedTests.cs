using Catalog.Api.Domains.ProductTypes;

namespace Catalog.Api.Tests;

// 030: BOOK tohumu — eski BookTaxonomy 98 değeri (20+20+9+49) birebir şemada; alias'lar kanonik eşler.
public class BookTypeSeedTests
{
    static readonly Catalog.Api.Domains.ProductTypes.ProductType Book = BookTypeSeedData.Build();

    [Fact]
    public void Build_Seed_ContainsAll98TaxonomyValues()
    {
        Book.Find("genre")!.AllowedValues.Count.ShouldBe(20);
        Book.Find("mood")!.AllowedValues.Count.ShouldBe(20);
        Book.Find("audience")!.AllowedValues.Count.ShouldBe(9);
        Book.Find("theme")!.AllowedValues.Count.ShouldBe(49);
        (20 + 20 + 9 + 49).ShouldBe(98);
    }

    [Fact]
    public void Build_SpotValues_PresentCanonically()
    {
        Book.Find("genre")!.Canonicalize("roman").ShouldBe("roman");
        Book.Find("mood")!.Canonicalize("mizahi/absürt").ShouldBe("mizahi/absürt");
        Book.Find("theme")!.Canonicalize("distopya/ütopya").ShouldBe("distopya/ütopya");
        Book.Find("audience")!.Canonicalize("genç yetişkin").ShouldBe("genç yetişkin");
    }

    [Fact]
    public void Build_Aliases_MapToCanonical()
    {
        Book.Find("mood")!.Canonicalize("mizahi").ShouldBe("mizahi/absürt");
        Book.Find("mood")!.Canonicalize("kasvetli").ShouldBe("karanlık");
        Book.Find("genre")!.Canonicalize("hikaye").ShouldBe("öykü");
        Book.Find("theme")!.Canonicalize("distopya").ShouldBe("distopya/ütopya");
        Book.Find("audience")!.Canonicalize("genç (13–17)").ShouldBe("genç yetişkin");
    }

    [Fact]
    public void Build_AuthorFacet_IsMultiValueFreeText()
    {
        var author = Book.Find("author")!;
        author.Role.ShouldBe(AttributeRole.Facet);
        author.AllowsMultiple.ShouldBeTrue();
        author.IsClosedVocab.ShouldBeFalse();
        author.Canonicalize("  Fyodor Dostoyevski ").ShouldBe("Fyodor Dostoyevski");
    }

    [Fact]
    public void Build_SingleValueFacets_FlaggedCorrectly()
    {
        Book.Find("genre")!.AllowsMultiple.ShouldBeFalse();
        Book.Find("mood")!.AllowsMultiple.ShouldBeTrue();
        Book.Find("theme")!.AllowsMultiple.ShouldBeTrue();
        Book.Find("publisher")!.AllowsMultiple.ShouldBeFalse();
    }
}
