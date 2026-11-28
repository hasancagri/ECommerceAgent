# Tasks: CatalogDomainLab Kalan Yapıların EC Portu

**Input**: `specs/031-lab-domains-port/` (spec.md, plan.md, research.md, data-model.md, quickstart.md)

**Kaynak otorite**: `~/dev/CatalogDomainLab` (davranış + testler birebir uyarlanır). Test-first (İlke VI):
her story'de test task'ı implementasyondan ÖNCE — testler önce kırmızı, implementasyonla yeşil.

## Phase 1: Setup

- [X] T001 [P] Catalog hata kodları: `src/services/catalog/Catalog.Api/Constants/CatalogResourceConstants.cs`'e varyant/ölçü/etiket/ilişki/fiyat-listesi/vergi/medya/para-birimi sabitleri (lab CatalogLabResourceConstants eşlemesi)
- [X] T002 [P] Discount hata kodları: `src/services/discount/Discount.Api/Constants/DiscountResourceConstants.cs`'e indirim sabitleri (ad/yüzde/tutar/pencere/kupon/limit)
- [X] T003 [P] Customer/Order/Stock hata kodları: ilgili `<Service>ResourceConstants.cs` dosyalarına ülke/il, sevkiyat, depo sabitleri

## Phase 2: Foundational

(Yok — Common tipleri hazır, yeni proje açılmıyor. Her story bağımsız ilerler.)

## Phase 3: US1 — Varyantlı ürün modeli (Catalog, P1) 🎯 MVP

**Goal**: Simple/Grouped ayrımı + şema-kanonik kombinasyonlu ProductVariant + türetilmiş satılabilirlik.

**Independent Test**: `dotnet test tests/Catalog.Api.Tests` — Grouped ürün + 2 varyant + sayaç senaryoları.

- [X] T004 [US1] TEST: `tests/Catalog.Api.Tests/SkuTests.cs` + `DimensionsTests.cs` (lab'dan uyarla; Method_Condition_Outcome)
- [X] T005 [US1] TEST: `tests/Catalog.Api.Tests/VariantCombinationTests.cs` (boş/çift-key/şema-dışı/sözlük-dışı/kanonikleşme — lab'dan)
- [X] T006 [US1] TEST: `tests/Catalog.Api.Tests/ProductVariantTests.cs` (Create guard'ları, SetPrice/SetStockCount/SetGtin, IsSalable — lab'dan)
- [X] T007 [US1] TEST: `tests/Catalog.Api.Tests/ProductTests.cs`'e Grouped senaryoları EKLE (CreateGrouped, Grouped'ta SetPrice/SetStockCount/SetGtin red, SalableVariantCount yalnız-Grouped, Recalculate kendi-varyantları, IsSalable türetmesi — lab ProductCoreTests'ten)
- [X] T008 [US1] VO'lar: `src/services/catalog/Catalog.Api/Domains/Products/ValueObjects/ProductValueObjects.cs`'e Sku + Gtin(VO) + Dimensions + VariantCombination ekle (lab SharedValueObjects'ten; FacetValue TAŞINMAZ — K6)
- [X] T009 [US1] Product genişlet: `src/services/catalog/Catalog.Api/Domains/Products/Product.cs` — ProductKind + Kind alanı (default Simple) + CreateGrouped + SetGtin + SalableVariantCount/SetSalableVariantCount/RecalculateSalableVariantCount + SetPrice/SetStockCount Grouped guard'ları + IsSalable iki-bacaklı
- [X] T010 [US1] ProductVariant aggregate: `src/services/catalog/Catalog.Api/Domains/ProductVariants/ProductVariant.cs` (lab birebir; EC Result/sabit konvansiyonu)
- [X] T011 [US1] Marten kaydı: `src/services/catalog/Catalog.Api/Extensions/MartenExtensions.cs`'e ProductVariant belgesi + ProductId index (K9); Gtin unique-index'in boş-Gtin Grouped belgeleriyle çakışmadığını doğrula (gerekirse sparse — data-model notu)
- [X] T012 [US1] Koşu: `dotnet test tests/Catalog.Api.Tests/Catalog.Api.Tests.csproj` yeşil

**Checkpoint**: Varyant modeli tek başına teslim edilebilir.

## Phase 4: US2 — Ürün zenginleştirme (Catalog, P2)

**Goal**: Dimensions ataması + Tags + Related/CrossSell + varyant-seçenekli embedding metni.

**Independent Test**: ProductTests ölçü/etiket/ilişki + EmbeddingText "Seçenekler" senaryoları.

- [X] T013 [US2] TEST: `tests/Catalog.Api.Tests/ProductTests.cs`'e SetDimensions/AddTag/AddRelated/AddCrossSell senaryoları (negatif ölçü, boş etiket, kendine-ilişki, çift no-op — lab ProductAssociationsTests'ten)
- [X] T014 [US2] TEST: `tests/Catalog.Api.Tests/EmbeddingTextTests.cs` — varyantlı BuildEmbeddingText ("Seçenekler" attribute-başına tekil, deterministik sıra; fiyat/stok/Gtin girmez — lab'dan)
- [X] T015 [US2] Product davranışları: `Product.cs`'e Dimensions?/SetDimensions + Tags/AddTag + RelatedProductIds/AddRelated + CrossSellProductIds/AddCrossSell + Sku?/SetSku
- [X] T016 [US2] Embedding: `Product.BuildEmbeddingText(type, variants)` overload — `src/services/catalog/Catalog.Api/Search/EmbeddingText.cs`'e Seçenekler satırı desteği (mevcut imza kırılmaz; worker davranışı değişmez)
- [X] T017 [US2] Koşu: Catalog testleri yeşil

## Phase 5: US7 — Zengin indirim modeli (Discount, P2)

**Goal**: Yüzde/sabit indirim + kupon + limit + üst sınır + son-başlayan-kazanır seçimi; Campaign DURUR.

**Independent Test**: `dotnet test tests/Discount.Api.Tests` — hesap/kupon/limit/seçim.

- [X] T018 [P] [US7] TEST: `tests/Discount.Api.Tests/DiscountTests.cs` (CreatePercentage/CreateFixed guard'ları, CalculateDiscount üst-sınır, ValidateCoupon CI, RecordUsage limit — lab'dan)
- [X] T019 [P] [US7] TEST: `tests/Discount.Api.Tests/DiscountSelectionTests.cs` (son-başlayan-kazanır, penceresiz=en-eski — lab'dan)
- [X] T020 [US7] Money VO: `src/services/discount/Discount.Api/Domains/Discounts/ValueObjects/DiscountValueObjects.cs` (Catalog Money şekli — bilinçli tekrar K4)
- [X] T021 [US7] Discount aggregate + DiscountSelection: `src/services/discount/Discount.Api/Domains/Discounts/Discount.cs` + `DiscountSelection.cs` (enum'lar aggregate dosyasında; Campaign'e DOKUNMA — K3)
- [X] T022 [US7] Koşu: Discount testleri yeşil (mevcut Campaign testleri dahil)

## Phase 6: US3 — Katalog ticari altyapı (Catalog, P3)

**Goal**: PriceList + TaxCategory + MediaAsset + Currency aggregate'leri.

**Independent Test**: İlgili test dosyaları bağımsız yeşil.

- [X] T023 [P] [US3] TEST: `tests/Catalog.Api.Tests/PriceListTests.cs` (ad/değer/yüzde-aralık/pencere/ezme/rol/IsActiveAt — lab'dan)
- [X] T024 [P] [US3] TEST: `tests/Catalog.Api.Tests/TaxCategoryTests.cs` + `MediaAssetTests.cs` + `CurrencyTests.cs` (lab TaxCategory/MediaAsset/DirectoryTests-Currency'den)
- [X] T025 [US3] Aggregate'ler: `Domains/PriceLists/PriceList.cs` + `Domains/TaxCategories/TaxCategory.cs` + `Domains/MediaAssets/MediaAsset.cs` + `Domains/Currencies/Currency.cs` (Catalog.Api altında; lab birebir)
- [X] T026 [US3] Koşu: Catalog testleri yeşil

## Phase 7: US4 — Ülke/il dizini (Customer, P3)

- [X] T027 [P] [US4] TEST: `tests/Customer.Api.Tests/CountryTests.cs` (ad guard, ISO büyük harf, AddState — lab DirectoryTests-Country'den)
- [X] T028 [US4] Country aggregate: `src/services/customer/Customer.Api/Domains/Countries/Country.cs` (+ StateProvince child)
- [X] T029 [US4] Koşu: Customer testleri yeşil

## Phase 8: US5 — Sevkiyat (Order, P3)

- [X] T030 [P] [US5] TEST: `tests/Order.Api.Tests/ShipmentTests.cs` + `ShippingMethodTests.cs` (yaşam döngüsü sıra ihlalleri — lab ShippingTests'ten bölünür)
- [X] T031 [US5] Aggregate'ler: `src/services/order/Order.Api/Domains/Shipments/Shipment.cs` (+ ShipmentItem) + `Domains/ShippingMethods/ShippingMethod.cs`
- [X] T032 [US5] Koşu: Order testleri yeşil

## Phase 9: US6 — Depo (Stock, P3)

- [X] T033 [P] [US6] TEST: `tests/Stock.Api.Tests/WarehouseTests.cs` (lab ShippingTests-Warehouse'dan)
- [X] T034 [US6] Warehouse aggregate: `src/services/stock/Stock.Api/Domains/Warehouses/Warehouse.cs`
- [X] T035 [US6] Koşu: Stock testleri yeşil

## Phase 10: Polish & Doğrulama

- [X] T036 [P] FLOW.md güncellemeleri (İlke VII): `src/services/catalog/FLOW.md` varyant adımı; order/stock/customer/discount FLOW.md'lerine yeni yapı satırı `_(planned)_`/uykuda notuyla (tüketicisiz)
- [X] T037 [P] CLAUDE.md BC haritası: catalog satırına varyant bacağı + yeni aggregate'ler; discount satırına Discount-Campaign birlikte-yaşama (K3)
- [X] T038 Tam doğrulama: `dotnet build && dotnet test` (quickstart.md); SC-003 kontrolü — lab'da taşınmamış yapı kalmadı (Orders/Customers/Payments bilinçli hariç)

## Dependencies

- Phase 1 (sabitler) → ilgili story'lerden önce (T001→US1/US2/US3; T002→US7; T003→US4/US5/US6).
- US1 → US2 (Product.cs aynı dosya, Kind/varyant önce). Diğer story'ler birbirinden bağımsız.
- US7/US4/US5/US6 paralel yürüyebilir (farklı BC, farklı dosyalar).
- Her story içinde: TEST task'ları implementasyondan ÖNCE (İlke VI).

## Parallel Example

```text
# US1 bitince aynı anda:
US7 (Discount)  — T018..T022
US4 (Customer)  — T027..T029
US5 (Order)     — T030..T032
US6 (Stock)     — T033..T035
```

## Implementation Strategy

MVP = US1 (varyant modeli — pivotun ana hedefi). Sonra US2 (aynı dosya devamı), ardından kalan
story'ler bağımsız artışlar. Her checkpoint'te `dotnet test` yeşil tutulur; davranış otoritesi lab kodu.
