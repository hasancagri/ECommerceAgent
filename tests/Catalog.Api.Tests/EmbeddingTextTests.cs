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
}
