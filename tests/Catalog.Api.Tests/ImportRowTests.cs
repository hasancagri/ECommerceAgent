using Catalog.Api.Import;
using Shouldly;
using Xunit;

namespace Catalog.Api.Tests;

// 032 (İlke VI test-first): xlsx satırı → ImportRow saf map'i (data-model.md tablosu).
// Rastgelelik dışarıdan (seed'li Random) → testler deterministik.
public class ImportRowTests
{
    private static Dictionary<string, string?> Cells(params (string k, string? v)[] pairs)
    {
        var d = new Dictionary<string, string?>
        {
            ["Sektör"] = "kitap", ["Gtin"] = "9789753930543", ["Ad"] = "Deneme Kitabı",
            ["Marka"] = "Yapı Kredi Yayınları", ["TrendyolKategori"] = "Kitap",
            ["YaprakKategori"] = "roman", ["Fiyat"] = "191.25", ["Açıklama"] = "Açıklama metni",
            ["Özellikler"] = "Yazar=Enis Batur; Sayfa Sayısı=448", ["VaryantSayısı"] = "1",
            ["Varyantlar"] = null, ["Stokta"] = "Evet", ["Puan"] = "4.5",
            ["FavoriSayısı"] = "21", ["SatınAlmaAdedi"] = "6", ["StokMiktarı"] = null,
            ["GörselUrl"] = "https://img.example/x.jpg",
        };
        foreach (var (k, v) in pairs) d[k] = v;
        return d;
    }

    [Fact]
    public void Create_ValidBookRow_MapsCoreFields()
    {
        var row = ImportRow.Create(Cells())!;

        row.Sector.ShouldBe("kitap");
        row.Gtin.ShouldBe("9789753930543");
        row.Name.ShouldBe("Deneme Kitabı");
        row.Brand.ShouldBe("Yapı Kredi Yayınları");
        row.Price.ShouldBe(191.25m);
        row.RawFacets["Yazar"].ShouldBe("Enis Batur");
        row.RawFacets["Sayfa Sayısı"].ShouldBe("448");
        row.CoverUrl.ShouldBe("https://img.example/x.jpg");
        row.IsGrouped.ShouldBeFalse();
    }

    [Fact]
    public void Create_EmptyName_ReturnsNull()
    {
        ImportRow.Create(Cells(("Ad", "  "))).ShouldBeNull();
    }

    [Fact]
    public void Create_EmptyGtin_GetsDeterministicSyntheticIdentity()
    {
        var row = ImportRow.Create(Cells(("Gtin", null)))!;

        row.Gtin.ShouldStartWith("KY-");
        row.Gtin.ShouldBe(ImportRow.Create(Cells(("Gtin", "")))!.Gtin); // aynı Ad|Marka → aynı kimlik
    }

    [Fact]
    public void Create_BadPrice_BecomesNull()
    {
        ImportRow.Create(Cells(("Fiyat", "")))!.Price.ShouldBeNull();
        ImportRow.Create(Cells(("Fiyat", "-5")))!.Price.ShouldBeNull();
        ImportRow.Create(Cells(("Fiyat", "abc")))!.Price.ShouldBeNull();
    }

    [Fact]
    public void Create_CategoryText_BookUsesLeafOthersUseClean()
    {
        ImportRow.Create(Cells())!.CategoryText.ShouldBe("roman"); // kitap → YaprakKategori (tur)
        var tv = ImportRow.Create(Cells(("Sektör", "elektronik"),
            ("TrendyolKategori", "Dizüstü Bilgisayar"), ("YaprakKategori", "/laptop-x-c103108")))!;
        tv.CategoryText.ShouldBe("Dizüstü Bilgisayar"); // slug KULLANILMAZ
    }

    [Fact]
    public void Create_MultiVariantRow_IsGrouped()
    {
        var row = ImportRow.Create(Cells(("VaryantSayısı", "4"), ("Varyantlar", "S✓[a]@10; M✗[b]@10")))!;

        row.IsGrouped.ShouldBeTrue();
        row.VariantsCell.ShouldNotBeNull();
    }

    [Fact]
    public void ComputeInitialStock_RealCount_WinsOverEverything()
    {
        var row = ImportRow.Create(Cells(("StokMiktarı", "7"), ("Stokta", "Hayır")))!;

        row.ComputeInitialStock(new Random(1)).ShouldBe(7);
    }

    [Fact]
    public void ComputeInitialStock_OutOfStockFlag_Zero()
    {
        ImportRow.Create(Cells(("Stokta", "Hayır")))!.ComputeInitialStock(new Random(1)).ShouldBe(0);
    }

    [Fact]
    public void ComputeInitialStock_Grouped_AlwaysZero()
    {
        var row = ImportRow.Create(Cells(("VaryantSayısı", "3"), ("Varyantlar", "S✓[a]@10")))!;

        row.ComputeInitialStock(new Random(1)).ShouldBe(0);
    }

    [Fact]
    public void ComputeInitialStock_InStock_TenPercentZeroRestTwentyToFifty()
    {
        var row = ImportRow.Create(Cells())!; // Stokta=Evet, StokMiktarı yok
        var rng = new Random(42);
        var samples = Enumerable.Range(0, 1000).Select(_ => row.ComputeInitialStock(rng)).ToList();

        var zeros = samples.Count(s => s == 0);
        zeros.ShouldBeInRange(60, 140); // ~%10 stoksuz (kullanıcı kararı: karışım)
        samples.Where(s => s > 0).ShouldAllBe(s => s >= 20 && s <= 50);
    }
}
