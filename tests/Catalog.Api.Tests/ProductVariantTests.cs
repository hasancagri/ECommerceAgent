using Catalog.Api.Domains.ProductTypes;
using Catalog.Api.Domains.ProductVariants;

namespace Catalog.Api.Tests;

// 031: ProductVariant aggregate (lab portu) — satılabilir birim: kendi Sku/Gtin/fiyat/stok +
// şema-kanonik kombinasyon; IsSalable = fiyat>0 ∧ stok>0.
public class ProductVariantTests
{
    static Sku TestSku() => Sku.Create("V-1")!;

    static VariantCombination Combo()
    {
        var t = ProductType.Create("SHOES").Data!;
        t.AddAttribute(AttributeDefinition.Create("color", AttributeRole.Variant, true, new[] { "Kırmızı", "Siyah" }).Data!);
        return VariantCombination.Create(t, new[] { ("color", "Kırmızı") }).Data!;
    }

    static ProductVariant NewVariant(Money? price = null, int stock = 0) =>
        ProductVariant.Create(Guid.NewGuid(), TestSku(), Combo(), price, stock).Data!;

    [Fact]
    public void Create_ValidWithoutPrice_NotSalable()
    {
        var v = NewVariant(price: null, stock: 10);
        v.IsSalable.ShouldBeFalse();
    }

    [Fact]
    public void Create_NegativeStock_ReturnsError() =>
        ProductVariant.Create(Guid.NewGuid(), TestSku(), Combo(), null, -1).IsSuccess.ShouldBeFalse();

    [Fact]
    public void Create_ZeroPrice_ReturnsError() =>
        ProductVariant.Create(Guid.NewGuid(), TestSku(), Combo(), Money.Zero(), 5).IsSuccess.ShouldBeFalse();

    [Fact]
    public void SetPrice_Positive_MakesSalableWhenStocked()
    {
        var v = NewVariant(price: null, stock: 5);
        v.SetPrice(Money.Create(9.9m)!).IsSuccess.ShouldBeTrue();
        v.IsSalable.ShouldBeTrue();
    }

    [Fact]
    public void SetPrice_Zero_ReturnsError()
    {
        var v = NewVariant(stock: 5);
        var r = v.SetPrice(Money.Zero());
        r.IsSuccess.ShouldBeFalse();
        r.Messages!.Single().Code.ShouldBe(CatalogResourceConstants.PRODUCT_PRICE_REQUIRED);
    }

    [Fact]
    public void SetStockCount_Negative_ReturnsError()
    {
        var v = NewVariant();
        v.SetStockCount(-3).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void IsSalable_PricedAndStocked_ReturnsTrue()
    {
        var v = NewVariant(price: Money.Create(5m), stock: 2);
        v.IsSalable.ShouldBeTrue();
    }

    [Fact]
    public void Create_WithGtin_StoresGtin()
    {
        // kitap: her format kendi ISBN'ini taşır — barkod satılabilir birimde yaşar
        var v = ProductVariant.Create(Guid.NewGuid(), TestSku(), Combo(),
            gtin: GtinValue.Create("9789750719387")).Data!;
        v.Gtin!.Value.ShouldBe("9789750719387");
    }

    [Fact]
    public void SetGtin_Valid_UpdatesGtin()
    {
        var v = NewVariant();
        v.SetGtin(GtinValue.Create("9789750719387")!).IsSuccess.ShouldBeTrue();
        v.Gtin!.Value.ShouldBe("9789750719387");
    }
}
