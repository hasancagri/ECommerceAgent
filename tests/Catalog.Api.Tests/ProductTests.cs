using Catalog.Api.Domains.ProductTypes;

namespace Catalog.Api.Tests;

// 030: generik Product testleri — kitap-DNA davranışları (SetEnrichment/WorkKey/SetAuthors/
// SetPublisher/SetBookMeta/SetBinding/SetTranslators) KALKTI; şema-facet davranışları geldi.
public class ProductTests
{
    static Product NewProduct(Money? price = null) =>
        Product.Create("Ürün", "1234567890123", price, "açıklama").Data!;

    static ProductType ShoesType()
    {
        var t = ProductType.Create("SHOES").Data!;
        t.AddAttribute(AttributeDefinition.Create("use_case", AttributeRole.Facet, false,
            new[] { "Koşu", "Günlük", "Klasik" }).Data!);
        t.AddAttribute(AttributeDefinition.Create("theme", AttributeRole.Facet, false,
            new[] { "aile", "savaş", "aşk" }, allowsMultiple: true).Data!);
        t.AddAttribute(AttributeDefinition.Create("size", AttributeRole.Variant, true,
            new[] { "40", "41" }).Data!);
        return t;
    }

    // --- kalan çekirdek davranışlar ---

    [Fact]
    public void Create_WithoutPrice_BornUnsalable()
    {
        var p = NewProduct();
        p.Price.ShouldBeNull();
        p.IsSalable.ShouldBeFalse();
    }

    [Fact]
    public void Create_EmptyGtin_ReturnsError() =>
        Product.Create("Ürün", " ", null, "").IsSuccess.ShouldBeFalse();

    [Fact]
    public void SetPrice_NonPositive_ReturnsError()
    {
        var p = NewProduct();
        p.SetPrice(Money.Create(0m)!).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void IsSalable_PricedAndStocked_ReturnsTrue()
    {
        // 030: yazar-bacağı DÜŞTÜ — fiyat>0 ∧ stok>0 yeter.
        var p = NewProduct(Money.Create(100m));
        p.SetStockCount(5);
        p.IsSalable.ShouldBeTrue();
    }

    [Fact]
    public void SetStockCount_Negative_ReturnsError() =>
        NewProduct().SetStockCount(-1).IsSuccess.ShouldBeFalse();

    [Fact]
    public void SetPopularity_NegativeCount_ReturnsError() =>
        NewProduct().SetPopularity(4, -1, 0).IsSuccess.ShouldBeFalse();

    [Fact]
    public void SetPopularity_Valid_SetsGenericCounters()
    {
        var p = NewProduct();
        p.SetPopularity(5, 10, 3).IsSuccess.ShouldBeTrue();
        p.Rating.ShouldBe(5);
        p.RatingCount.ShouldBe(10);
        p.PurchaseCount.ShouldBe(3);
    }

    // --- 030 yeni davranışlar: tip bağlama + şema-kanonik facet ---

    [Fact]
    public void AssignType_Valid_StoresTypeId()
    {
        var t = ShoesType();
        var p = NewProduct();
        p.AssignType(t).IsSuccess.ShouldBeTrue();
        p.ProductTypeId.ShouldBe(t.Id);
    }

    [Fact]
    public void SetFacetValue_RawCase_SnapsToCanonical()
    {
        var t = ShoesType();
        var p = NewProduct();
        p.AssignType(t);
        p.SetFacetValue(t, "use_case", "koşu").IsSuccess.ShouldBeTrue();
        p.Facets["use_case"].ShouldBe(new List<string> { "Koşu" });
    }

    [Fact]
    public void SetFacetValue_ValueNotInVocabulary_ReturnsError()
    {
        var t = ShoesType();
        var p = NewProduct();
        p.AssignType(t);
        var r = p.SetFacetValue(t, "use_case", "yüzme");
        r.IsSuccess.ShouldBeFalse();
        r.Messages!.Single().Code.ShouldBe(CatalogResourceConstants.FACET_VALUE_NOT_ALLOWED);
    }

    [Fact]
    public void SetFacetValue_KeyNotFacetRole_ReturnsError()
    {
        var t = ShoesType();
        var p = NewProduct();
        p.AssignType(t);
        p.SetFacetValue(t, "size", "40").IsSuccess.ShouldBeFalse(); // Variant-rollü
    }

    [Fact]
    public void SetFacetValue_WithoutAssignedType_ReturnsError()
    {
        var t = ShoesType();
        NewProduct().SetFacetValue(t, "use_case", "Koşu").IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void SetFacetValue_MultiValue_AppendsDistinct()
    {
        var t = ShoesType();
        var p = NewProduct();
        p.AssignType(t);
        p.SetFacetValue(t, "theme", "aile");
        p.SetFacetValue(t, "theme", "savaş");
        p.SetFacetValue(t, "theme", "AİLE"); // dup (CI) → no-op
        p.Facets["theme"].Count.ShouldBe(2);
    }

    [Fact]
    public void SetFacetValue_SingleValue_LastWins()
    {
        var t = ShoesType();
        var p = NewProduct();
        p.AssignType(t);
        p.SetFacetValue(t, "use_case", "Koşu");
        p.SetFacetValue(t, "use_case", "Klasik");
        p.Facets["use_case"].Count.ShouldBe(1);
        p.Facets["use_case"].Single().ShouldBe("Klasik");
    }

    [Fact]
    public void SetBrand_Valid_StoresBrandId()
    {
        var p = NewProduct();
        var brandId = Guid.NewGuid();
        p.SetBrand(brandId).IsSuccess.ShouldBeTrue();
        p.BrandId.ShouldBe(brandId);
    }

    [Fact]
    public void AddCategory_Duplicate_NoDuplicateEntry()
    {
        var p = NewProduct();
        var cat = Guid.NewGuid();
        p.AddCategory(cat);
        p.AddCategory(cat).IsSuccess.ShouldBeTrue();
        p.CategoryIds.Count(x => x == cat).ShouldBe(1);
    }

    [Fact]
    public void BuildEmbeddingText_WithTypeAndFacets_ExcludesPriceStockIdentity()
    {
        var t = ShoesType();
        var p = Product.Create("Koşucu X", "9990001112223", Money.Create(900m), "rahat koşu ayakkabısı").Data!;
        p.AssignType(t);
        p.SetFacetValue(t, "use_case", "Koşu");
        p.SetStockCount(7);
        var text = p.BuildEmbeddingText(t);
        text.ShouldContain("Koşucu X");
        text.ShouldContain("SHOES");
        text.ShouldContain("use_case=Koşu");
        text.ShouldContain("rahat koşu ayakkabısı");
        text.ShouldNotContain("900");
        text.ShouldNotContain("9990001112223");
        text.ShouldNotContain("7");
    }
}
