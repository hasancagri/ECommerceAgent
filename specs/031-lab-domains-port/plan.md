# Implementation Plan: CatalogDomainLab Kalan Yapıların EC Portu

**Branch**: `031-lab-domains-port` | **Date**: 2026-11-28 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/031-lab-domains-port/spec.md`

## Summary

Lab'da doğrulanmış kalan domain yapıları 5 BC'ye port edilir — yalnız domain katmanı (aggregate +
VO + saf testler). Catalog: varyant bacağı (ProductKind/ProductVariant/VariantCombination) + ürün
zenginleştirme (Dimensions/Tags/ilişkiler) + PriceList/TaxCategory/MediaAsset/Currency. Customer:
Country. Order: ShippingMethod/Shipment. Stock: Warehouse. Discount: zengin Discount +
DiscountSelection (Campaign'in yanına). Dış yüzey, yayıncı, BC-arası kablo YOK.

## Technical Context

**Language/Version**: .NET 10 / C# (Nullable + ImplicitUsings açık)

**Primary Dependencies**: Marten (document store), Wolverine (bu dilimde handler YOK), Common (AggregateRoot/ResultDomain/MessageItem)

**Storage**: Postgres/Marten — yeni belge tipleri; `ApplyAllDatabaseChangesOnStartup` şemayı kurar, migration yok

**Testing**: xUnit + Shouldly, saf unit (host yok); lab test seti uyarlanır, test-first (İlke VI)

**Target Platform**: Aspire AppHost altındaki mevcut servisler

**Project Type**: Çok-BC mikroservis çözümü — mevcut 5 servis projesi genişler

**Performance Goals**: Yok (domain katmanı; sorgu/endpoint açılmıyor)

**Constraints**: Lab davranış + guard'lar birebir; mevcut testler + arama yolları kırılmaz; EC Common Result tipleri kullanılır

**Scale/Scope**: ~12 yeni aggregate/VO, 5 BC, ~1000 satır domain + ~uyarlanmış 100+ test

## Constitution Check

*GATE: geçti (tasarım öncesi + sonrası yeniden değerlendirildi — ihlal yok).*

| İlke | Durum |
|---|---|
| I. BC izolasyonu | ✅ Her yapı kendi BC'sine; BC-arası referans yok, kablo yok. Money/Sku gibi VO'lar BC-başına bilinçli tekrar. |
| II. Zengin aggregate | ✅ Tüm yapılar davranışlı; koleksiyonlar private + IReadOnlyList; VO = record + private ctor + statik Create. Child entity'ler (PriceListItem/ShipmentItem/StateProvince) aggregate içinde. |
| III. VSA + CQRS | ✅ Bu dilimde slice açılmıyor (yüzey yok) — `Domains/<Aggregate>/` yerleşimi kurulur, Features iskeleti ihtiyaç doğunca (JIT). Repository yok. |
| IV. Result pattern | ✅ Tüm davranışlar ResultDomain döner; hata kodları `<Service>ResourceConstants`'a eklenir (serbest metin yok). |
| V. Scope yetki | ✅ Etkilenmez — endpoint açılmıyor. |
| VI. Domain-TDD | ✅ Saf domain test-first; tasks.md'de test task'ları implementasyondan önce. |
| VII. FLOW.md | ✅ Domain süreci değişen BC'lerin FLOW.md'si aynı dilimde güncellenir (Catalog varyant adımı; diğerlerinde yeni yapı "planned/uykuda" notu). |
| VIII. Sır yüzeyi | ✅ Etkilenmez. |

## Project Structure

### Documentation (this feature)

```text
specs/031-lab-domains-port/
├── plan.md
├── research.md          # Faz 0: port kararları (kaynak→hedef eşleme gerekçeleri)
├── data-model.md        # Faz 1: BC-başına entity/VO + invariant dökümü
├── quickstart.md        # Faz 1: doğrulama kılavuzu (build + test komutları)
└── tasks.md             # /speckit-tasks üretir
```

contracts/ ÜRETİLMEZ: dış yüzey/endpoint/integration event yok — kontrat değişmiyor.

### Source Code (repository root)

```text
src/services/catalog/Catalog.Api/Domains/
├── Products/Product.cs                        # GENİŞLER: Kind/Dimensions/Tags/ilişkiler/sayaç/Sku
├── Products/ValueObjects/ProductValueObjects.cs  # GENİŞLER: Sku/Dimensions/VariantCombination (Money zaten var)
├── ProductVariants/ProductVariant.cs          # YENİ aggregate
├── PriceLists/PriceList.cs                    # YENİ aggregate (+ PriceListItem child)
├── TaxCategories/TaxCategory.cs               # YENİ aggregate
├── MediaAssets/MediaAsset.cs                  # YENİ aggregate
└── Currencies/Currency.cs                     # YENİ aggregate

src/services/customer/Customer.Api/Domains/Countries/Country.cs      # YENİ (+ StateProvince child)
src/services/order/Order.Api/Domains/Shipments/Shipment.cs           # YENİ (+ ShipmentItem child)
src/services/order/Order.Api/Domains/ShippingMethods/ShippingMethod.cs  # YENİ (ayrı klasör — "Domains/<X> altı tek kök" kuralı)
src/services/stock/Stock.Api/Domains/Warehouses/Warehouse.cs         # YENİ
src/services/discount/Discount.Api/Domains/Discounts/Discount.cs     # YENİ (+ DiscountSelection saf sınıf)
src/services/discount/Discount.Api/Domains/Discounts/ValueObjects/DiscountValueObjects.cs  # YENİ: Money (bilinçli tekrar)

tests/Catalog.Api.Tests/   # ProductVariantTests, VariantCombinationTests, SkuTests, DimensionsTests,
                           # ProductCoreTests(uyarlama), ProductAssociationsTests, PriceListTests,
                           # TaxCategoryTests, MediaAssetTests, DirectoryTests(Currency kısmı), EmbeddingTextTests(uyarlama)
tests/Customer.Api.Tests/  # CountryTests (DirectoryTests'ten)
tests/Order.Api.Tests/     # ShipmentTests, ShippingMethodTests (ShippingTests'ten bölünür)
tests/Stock.Api.Tests/     # WarehouseTests
tests/Discount.Api.Tests/  # DiscountTests, DiscountSelectionTests
```

**Structure Decision**: Mevcut VSA yerleşimi — `Domains/<Aggregate>/<Aggregate>.cs`; "Domains/<X>
hemen altı tek AggregateRoot" kuralı gereği her aggregate kendi klasöründe (Shipment ve ShippingMethod
ayrı klasörler). Aggregate-dışı saf sınıf (DiscountSelection) ilgili aggregate klasöründe yaşayabilir
(seeder/domain-service istisnası). Testler düz `<Konu>Tests.cs`, alt klasörsüz.

## Complexity Tracking

İhlal yok — tablo boş.
