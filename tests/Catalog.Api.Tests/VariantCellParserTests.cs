using Catalog.Api.Import;
using Shouldly;
using Xunit;

namespace Catalog.Api.Tests;

// 032 (İlke VI test-first): Varyantlar hücresi parser'ı — `{değer}{✓|✗}[{satıcıSku}]@{fiyat}; …`.
// Bozuk parça SATIRI düşürmez: o parça atlanır, sayaç worker özetine gider (dönüşte ayrışır).
public class VariantCellParserTests
{
    [Fact]
    public void Parse_TypicalApparelCell_ReturnsSpecsInOrder()
    {
        var (specs, broken) = VariantCellParser.Parse(
            "S✓[NovaELByeni74]@1599.99; M✓[NovaELByeni75]@1599.99; L✗[CDEHXY430]@1861.5");

        broken.ShouldBe(0);
        specs.Count.ShouldBe(3);
        specs[0].Value.ShouldBe("S");
        specs[0].InStock.ShouldBeTrue();
        specs[0].SellerSku.ShouldBe("NovaELByeni74");
        specs[0].Price.ShouldBe(1599.99m);
        specs[2].Value.ShouldBe("L");
        specs[2].InStock.ShouldBeFalse();
    }

    [Fact]
    public void Parse_ValueWithSpaces_Preserved()
    {
        var (specs, _) = VariantCellParser.Parse("6-9 AY✓[sku1]@249.90");

        specs.Single().Value.ShouldBe("6-9 AY");
    }

    [Fact]
    public void Parse_MissingPrice_SpecSurvivesWithNullPrice()
    {
        var (specs, broken) = VariantCellParser.Parse("M✓[sku1]");

        broken.ShouldBe(0);
        specs.Single().Price.ShouldBeNull();
    }

    [Fact]
    public void Parse_BrokenPiece_SkippedAndCounted()
    {
        var (specs, broken) = VariantCellParser.Parse("S✓[ok]@10; tamamen-bozuk; M✗[ok2]@12");

        specs.Count.ShouldBe(2);
        broken.ShouldBe(1);
    }

    [Fact]
    public void Parse_EmptyOrNull_ReturnsEmpty()
    {
        VariantCellParser.Parse(null).Specs.ShouldBeEmpty();
        VariantCellParser.Parse("  ").Specs.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_DuplicateValues_SecondSkippedAndCounted()
    {
        var (specs, broken) = VariantCellParser.Parse("M✓[a]@10; M✗[b]@12");

        specs.Single().SellerSku.ShouldBe("a"); // ilk kazanır — aynı kombinasyon iki kez doğamaz
        broken.ShouldBe(1);
    }
}
