namespace Catalog.Api.Tests;

// 030/032: generik predicate — facet sözlüğü DÜZ jsonb dizi (`data->'Facets'->'<key>'`; $values YOK —
// dict-içi listeler sarmasız; CategoryIds property-listesi $values'LI kalır), yazar/yayınevi facet
// metni, Negate'li dışlama. 021 dersi sürer: facet filtreleri `@@@` DIŞI jsonb.
public class SearchPredicateBuilderTests
{
    static readonly string[] TextKeys = ["genre", "mood", "theme"];

    [Fact]
    public void Build_EmptyRequest_NullClauseNoFilters()
    {
        var p = SearchPredicateBuilder.Build(new SearchRequest());
        p.PdbClause.ShouldBeNull();
        p.SqlFilters.ShouldBeEmpty();
    }

    [Fact]
    public void Build_TextTerm_IncludesNameDescriptionAndFacetPaths()
    {
        var p = SearchPredicateBuilder.Build(new SearchRequest(Text: "mizahi"), TextKeys);
        p.PdbClause.ShouldNotBeNull();
        p.PdbClause.ShouldContain("data.Name:mizahi");
        p.PdbClause.ShouldContain("data.Description:mizahi");
        p.PdbClause.ShouldContain("data.Facets.mood:mizahi");
    }

    [Fact]
    public void Build_Author_BecomesFacetTextTerms()
    {
        // Bm25Terms min-uzunluk 3: "Fyodor Dostoyevski" → iki token da facet yoluna düşer.
        var p = SearchPredicateBuilder.Build(new SearchRequest(Author: "Fyodor Dostoyevski"));
        p.PdbClause.ShouldNotBeNull();
        p.PdbClause.ShouldContain("data.Facets.author:fyodor");
        p.PdbClause.ShouldContain("data.Facets.author:dostoyevski");
    }

    [Fact]
    public void Build_Publisher_BecomesFacetTextTerms()
    {
        var p = SearchPredicateBuilder.Build(new SearchRequest(Publisher: "Can"));
        p.PdbClause.ShouldNotBeNull();
        p.PdbClause.ShouldContain("data.Facets.marka:can");
    }

    [Fact]
    public void Build_ExcludePublisher_NegatedJsonbFilter()
    {
        var p = SearchPredicateBuilder.Build(new SearchRequest(ExcludePublisher: "Can Yayınları"));
        var f = p.SqlFilters.Single();
        f.Column.ShouldBe("data->'Facets'->'marka'");
        f.Op.ShouldBe("?|");
        f.Negate.ShouldBeTrue();
        ((string[])f.Value).ShouldBe(new[] { "Can Yayınları" });
    }

    [Fact]
    public void Build_FacetFilters_OneJsonbFilterPerKey()
    {
        var facets = new Dictionary<string, IReadOnlyList<string>>
        {
            ["genre"] = new[] { "roman", "öykü" },
            ["mood"] = new[] { "mizahi" },
        };
        var p = SearchPredicateBuilder.Build(new SearchRequest(Facets: facets));
        p.SqlFilters.Count.ShouldBe(2);
        p.SqlFilters.ShouldContain(f => f.Column == "data->'Facets'->'genre'" && f.Op == "?|");
        p.SqlFilters.ShouldContain(f => f.Column == "data->'Facets'->'mood'" && f.Op == "?|");
        p.PdbClause.ShouldBeNull(); // facet filtreleri @@@ DIŞI (021 dersi)
    }

    [Fact]
    public void Build_UnsafeFacetKey_Skipped()
    {
        var facets = new Dictionary<string, IReadOnlyList<string>>
        {
            ["gen're; DROP"] = new[] { "x" },
        };
        var p = SearchPredicateBuilder.Build(new SearchRequest(Facets: facets));
        p.SqlFilters.ShouldBeEmpty(); // injection taşıyamaz
    }

    [Fact]
    public void Build_CategoryId_JsonbMembershipFilter()
    {
        var catId = Guid.NewGuid();
        var p = SearchPredicateBuilder.Build(new SearchRequest(CategoryId: catId));
        var f = p.SqlFilters.Single();
        f.Column.ShouldBe("data->'CategoryIds'->'$values'");
        ((string[])f.Value).Single().ShouldBe(catId.ToString());
    }

    [Fact]
    public void Build_PriceRange_ClosedInterval()
    {
        var p = SearchPredicateBuilder.Build(new SearchRequest(PriceMin: 50, PriceMax: 150.5m));
        p.PdbClause.ShouldBe("data.Price.Amount:[50 TO 150.5]");
    }

    [Fact]
    public void Build_OnlySalableAndDiscounted_PositiveTerms()
    {
        var p = SearchPredicateBuilder.Build(new SearchRequest(OnlySalable: true, OnlyDiscounted: true));
        p.PdbClause.ShouldBe("data.IsSalable:true AND data.DiscountRate:>0");
    }

    [Fact]
    public void Build_OnlyInStock_SqlCountFilter()
    {
        var p = SearchPredicateBuilder.Build(new SearchRequest(OnlyInStock: true));
        var f = p.SqlFilters.Single();
        f.Column.ShouldBe("(data->>'StockCount')::int");
        f.Op.ShouldBe(">");
    }
}
