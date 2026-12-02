using Catalog.Api.Import;
using Shouldly;
using Xunit;

namespace Catalog.Api.Tests;

// 032 (İlke VI test-first): Gtin-boş satıra deterministik sentetik kimlik — yeniden-koşuda AYNI
// değer (insert-only idempotensi buna yaslanır). CoverKey allowlist'ine (harf/rakam/tire) uymalı.
public class SyntheticGtinTests
{
    [Fact]
    public void Create_SameNameAndBrand_IsDeterministic()
    {
        var a = SyntheticGtin.Create("Başkalaşımlar I-X", "Yapı Kredi Yayınları");
        var b = SyntheticGtin.Create("Başkalaşımlar I-X", "Yapı Kredi Yayınları");

        a.ShouldBe(b);
    }

    [Fact]
    public void Create_DifferentInputs_Differ()
    {
        SyntheticGtin.Create("Kitap A", "X").ShouldNotBe(SyntheticGtin.Create("Kitap B", "X"));
        SyntheticGtin.Create("Kitap A", "X").ShouldNotBe(SyntheticGtin.Create("Kitap A", "Y"));
    }

    [Fact]
    public void Create_Output_HasPrefixAndCoverKeySafeChars()
    {
        var gtin = SyntheticGtin.Create("Aşk-ı Memnu (Günümüz Türkçesiyle)", "İş Bankası");

        gtin.ShouldStartWith("KY-");
        gtin.Length.ShouldBe(3 + 16); // KY- + 16 hex
        gtin.ShouldAllBe(c => char.IsLetterOrDigit(c) || c == '-'); // CoverKey allowlist
    }
}
