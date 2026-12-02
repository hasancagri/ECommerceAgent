namespace Catalog.Api.Tests;

// 030: generik embedding metni — satır-etiketli kompozisyon; fiyat/stok/kimlik GİRMEZ.
public class EmbeddingTextTests
{
    static Dictionary<string, List<string>> Facets() => new()
    {
        ["genre"] = ["roman"],
        ["mood"] = ["hüzünlü", "felsefi"],
        ["author"] = ["Dostoyevski"],
    };

    [Fact]
    public void Build_WithTypeFacetsDescription_IncludesAll()
    {
        var text = EmbeddingText.Build("Karamazov Kardeşler", "BOOK", Facets(), "aile ve inanç romanı");
        text.ShouldContain("Tip: BOOK");
        text.ShouldContain("Ad: Karamazov Kardeşler");
        text.ShouldContain("genre=roman");
        text.ShouldContain("mood=hüzünlü");
        text.ShouldContain("author=Dostoyevski");
        text.ShouldContain("Açıklama: aile ve inanç romanı");
    }

    [Fact]
    public void Build_EmptySections_Skipped()
    {
        var text = EmbeddingText.Build("Ürün", null, new Dictionary<string, List<string>>(), null);
        text.ShouldBe("Ad: Ürün");
    }

    [Fact]
    public void Build_EmptyValueLists_NotRendered()
    {
        var facets = new Dictionary<string, List<string>> { ["mood"] = [] };
        var text = EmbeddingText.Build("Ürün", null, facets, null);
        text.ShouldNotContain("Özellikler");
    }

    [Fact]
    public void Hash_SameInput_Stable()
    {
        var a = EmbeddingText.Build("Ürün", "BOOK", Facets(), "açıklama");
        EmbeddingText.Hash(a).ShouldBe(EmbeddingText.Hash(a));
        EmbeddingText.Hash(a).Length.ShouldBe(64);
    }

    [Fact]
    public void Hash_DifferentInput_Differs()
    {
        EmbeddingText.Hash("a").ShouldNotBe(EmbeddingText.Hash("b"));
    }

    // --- 031: varyant seçenekleri — Grouped ürünün embed metnine attribute-başına tekil birleşim ---

    static Catalog.Api.Domains.ProductTypes.ProductType LaptopType()
    {
        var t = Catalog.Api.Domains.ProductTypes.ProductType.Create("LAPTOP").Data!;
        t.AddAttribute(Catalog.Api.Domains.ProductTypes.AttributeDefinition.Create(
            "ram", Catalog.Api.Domains.ProductTypes.AttributeRole.Variant, true, new[] { "8GB", "16GB", "32GB" }).Data!);
        t.AddAttribute(Catalog.Api.Domains.ProductTypes.AttributeDefinition.Create(
            "color", Catalog.Api.Domains.ProductTypes.AttributeRole.Variant, true, new[] { "Siyah", "Gümüş" }).Data!);
        t.AddAttribute(Catalog.Api.Domains.ProductTypes.AttributeDefinition.Create(
            "use_case", Catalog.Api.Domains.ProductTypes.AttributeRole.Facet, false, new[] { "Ofis", "Oyun" }).Data!);
        return t;
    }

    static Catalog.Api.Domains.ProductVariants.ProductVariant Variant(
        Guid productId, Catalog.Api.Domains.ProductTypes.ProductType t, string ram, string color)
    {
        var combo = VariantCombination.Create(t, new[] { ("ram", ram), ("color", color) }).Data!;
        return Catalog.Api.Domains.ProductVariants.ProductVariant.Create(
            productId, Sku.Create($"V-{ram}-{color}")!, combo, Money.Create(100m), 5).Data!;
    }

    static (Product p, Catalog.Api.Domains.ProductTypes.ProductType t,
        List<Catalog.Api.Domains.ProductVariants.ProductVariant> variants) GroupedLaptop()
    {
        var t = LaptopType();
        var p = Product.CreateGrouped("XPS Masaüstü").Data!;
        p.AssignType(t);
        p.SetFacetValue(t, "use_case", "Ofis");
        var variants = new List<Catalog.Api.Domains.ProductVariants.ProductVariant>
        {
            Variant(p.Id, t, "8GB", "Siyah"),
            Variant(p.Id, t, "16GB", "Siyah"),
            Variant(p.Id, t, "32GB", "Gümüş"),
        };
        return (p, t, variants);
    }

    [Fact]
    public void BuildEmbeddingText_GroupedWithVariants_JoinsValuesPerAttribute()
    {
        var (p, t, variants) = GroupedLaptop();
        var text = p.BuildEmbeddingText(t, variants);
        text.ShouldContain("8GB, 16GB, 32GB");
        text.ShouldContain("Siyah, Gümüş");
        // varyant-başı ayrı blok yok: "8GB" yalnız bir kez geçer (birleşim satırında)
        text.Split("8GB").Length.ShouldBe(2);
    }

    [Fact]
    public void BuildEmbeddingText_GroupedWithVariants_ExcludesPriceStockIdentity()
    {
        var (p, t, variants) = GroupedLaptop();
        var text = p.BuildEmbeddingText(t, variants);
        text.ShouldNotContain("100");       // fiyat
        text.ShouldNotContain("V-8GB");     // SKU
        text.ShouldNotContain("Stok");      // stok
    }

    [Fact]
    public void BuildEmbeddingText_SimpleNoVariants_SkipsVariantSection()
    {
        var p = Product.Create("Kulaklık", "111", null, "").Data!;
        var text = p.BuildEmbeddingText(null, []);
        text.ShouldContain("Ad: Kulaklık");
        text.ShouldNotContain("Seçenekler:");
        text.ShouldNotContain("Tip:");
    }

    [Fact]
    public void BuildEmbeddingText_DeterministicOrder_SameInputSameText()
    {
        var (p, t, variants) = GroupedLaptop();
        p.BuildEmbeddingText(t, variants).ShouldBe(p.BuildEmbeddingText(t, variants));
    }
}
