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

    // --- 031 varyant bacağı: Simple/Grouped tür ayrımı + türetilmiş satılabilirlik ---

    static Catalog.Api.Domains.ProductVariants.ProductVariant Variant(Guid productId, string size, decimal? price, int stock)
    {
        var t = ShoesType();
        var combo = VariantCombination.Create(t, new[] { ("size", size) }).Data!;
        return Catalog.Api.Domains.ProductVariants.ProductVariant.Create(
            productId, Sku.Create($"S-{size}")!, combo,
            price is null ? null : Money.Create(price.Value), stock).Data!;
    }

    [Fact]
    public void Create_Default_IsSimpleKind()
    {
        // mevcut Create yolu Simple sayılır — eski belgeler/çağıranlar kırılmaz (031 K7).
        NewProduct().Kind.ShouldBe(ProductKind.Simple);
    }

    [Fact]
    public void CreateGrouped_New_NotSalableUntilVariantCount()
    {
        var p = Product.CreateGrouped("Tişört").Data!;
        p.Kind.ShouldBe(ProductKind.Grouped);
        p.Price.ShouldBeNull();
        p.IsSalable.ShouldBeFalse();
    }

    [Fact]
    public void CreateGrouped_EmptyName_ReturnsError() =>
        Product.CreateGrouped("  ").IsSuccess.ShouldBeFalse();

    [Fact]
    public void SetSalableVariantCount_Positive_MakesGroupedSalable()
    {
        var p = Product.CreateGrouped("Tişört").Data!;
        p.SetSalableVariantCount(3).IsSuccess.ShouldBeTrue();
        p.IsSalable.ShouldBeTrue();
    }

    [Fact]
    public void SetSalableVariantCount_OnSimple_ReturnsError() =>
        NewProduct().SetSalableVariantCount(2).IsSuccess.ShouldBeFalse();

    [Fact]
    public void SetSalableVariantCount_Negative_ReturnsError() =>
        Product.CreateGrouped("Tişört").Data!.SetSalableVariantCount(-1).IsSuccess.ShouldBeFalse();

    [Fact]
    public void SetPrice_OnGrouped_ReturnsError() =>
        Product.CreateGrouped("Tişört").Data!.SetPrice(Money.Create(50m)!).IsSuccess.ShouldBeFalse();

    [Fact]
    public void SetStockCount_OnGrouped_ReturnsError() =>
        Product.CreateGrouped("Tişört").Data!.SetStockCount(5).IsSuccess.ShouldBeFalse();

    [Fact]
    public void SetGtin_OnGrouped_ReturnsError() =>
        Product.CreateGrouped("Tişört").Data!.SetGtin("9789750719387").IsSuccess.ShouldBeFalse();

    [Fact]
    public void SetGtin_OnSimple_UpdatesGtin()
    {
        var p = NewProduct();
        p.SetGtin(" 9789750719387 ").IsSuccess.ShouldBeTrue();
        p.Gtin.ShouldBe("9789750719387");
    }

    [Fact]
    public void RecalculateSalableVariantCount_MixedVariants_CountsOnlySalable()
    {
        var p = Product.CreateGrouped("Ayakkabı").Data!;
        var variants = new[]
        {
            Variant(p.Id, "40", 100m, 5),   // satılabilir
            Variant(p.Id, "41", 100m, 3),   // satılabilir
            Variant(p.Id, "40", 100m, 0),   // tükendi
        };
        p.RecalculateSalableVariantCount(variants).IsSuccess.ShouldBeTrue();
        p.SalableVariantCount.ShouldBe(2);
        p.IsSalable.ShouldBeTrue();
    }

    [Fact]
    public void RecalculateSalableVariantCount_AllOutOfStock_ZeroAndNotSalable()
    {
        var p = Product.CreateGrouped("Ayakkabı").Data!;
        var variants = new[] { Variant(p.Id, "40", 100m, 0), Variant(p.Id, "41", null, 5) };
        p.RecalculateSalableVariantCount(variants).IsSuccess.ShouldBeTrue();
        p.SalableVariantCount.ShouldBe(0);
        p.IsSalable.ShouldBeFalse();
    }

    [Fact]
    public void RecalculateSalableVariantCount_OnSimple_ReturnsError() =>
        NewProduct().RecalculateSalableVariantCount([]).IsSuccess.ShouldBeFalse();

    [Fact]
    public void RecalculateSalableVariantCount_IgnoresOtherProductsVariants()
    {
        var p = Product.CreateGrouped("Ayakkabı").Data!;
        var foreign = Variant(Guid.NewGuid(), "40", 100m, 5); // başka ürünün varyantı
        p.RecalculateSalableVariantCount(new[] { foreign }).IsSuccess.ShouldBeTrue();
        p.SalableVariantCount.ShouldBe(0);
    }

    // --- 031 ürün zenginleştirme: ölçü + Sku + etiket + ilişkiler ---

    [Fact]
    public void SetDimensions_Valid_StoresDimensions()
    {
        var p = NewProduct();
        var d = Dimensions.Create(300m, WeightUnit.Gram, 13m, 20m, 2m, LengthUnit.Centimeter).Data!;
        p.SetDimensions(d).IsSuccess.ShouldBeTrue();
        p.Dimensions.ShouldBe(d);
    }

    [Fact]
    public void SetSku_Valid_StoresSku()
    {
        var p = NewProduct();
        p.SetSku(Sku.Create("P-100")!).IsSuccess.ShouldBeTrue();
        p.Sku!.Value.ShouldBe("P-100");
    }

    [Fact]
    public void AddTag_Empty_ReturnsError() =>
        NewProduct().AddTag("  ").IsSuccess.ShouldBeFalse();

    [Fact]
    public void AddTag_Duplicate_NoDuplicateEntry()
    {
        var p = NewProduct();
        p.AddTag("klasik");
        p.AddTag("klasik").IsSuccess.ShouldBeTrue();
        p.Tags.Count(t => t == "klasik").ShouldBe(1);
    }

    [Fact]
    public void AddRelated_SelfReference_ReturnsError()
    {
        var p = NewProduct();
        p.AddRelated(p.Id).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void AddRelated_New_AppendsId()
    {
        var p = NewProduct();
        var other = Guid.NewGuid();
        p.AddRelated(other).IsSuccess.ShouldBeTrue();
        p.RelatedProductIds.ShouldContain(other);
    }

    [Fact]
    public void AddCrossSell_Duplicate_NoDuplicateEntry()
    {
        var p = NewProduct();
        var other = Guid.NewGuid();
        p.AddCrossSell(other);
        p.AddCrossSell(other).IsSuccess.ShouldBeTrue();
        p.CrossSellProductIds.Count(x => x == other).ShouldBe(1);
    }

    [Fact]
    public void AddCrossSell_SelfReference_ReturnsError()
    {
        var p = NewProduct();
        p.AddCrossSell(p.Id).IsSuccess.ShouldBeFalse();
    }
}
