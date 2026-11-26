# Tasks: Generik Keşif Modeli (PTD bağlama + kanonik varyant + kompoze embedding)

**Input**: `specs/029-generic-discovery-model/` (spec.md, plan.md, data-model.md, contracts/domain-api.md)
**Hedef repo**: `~/dev/CatalogDomainLab` (tüm dosya yolları o repo köküne göre)
**Test-first**: İlke VI — her davranış task'ında test implementasyondan ÖNCE yazılır, FAIL görülür.
Her task sonunda `dotnet test` tüm takım yeşil + commit.

## Phase 1: Setup

Yok — lab kurulu, bağımlılık eklenmiyor.

## Phase 2: Foundational (tüm story'lerin ön şartı)

- [X] T001 AttributeDefinition genişlet (alias + çoklu-değer): önce `tests/CatalogDomainLab.Domain.Tests/ProductTypeTests.cs`e testler — `AddAlias_CanonicalInVocab_MapsAliasToCanonical`, `AddAlias_CanonicalNotInVocab_ReturnsError`, `Canonicalize_AliasMatch_ReturnsCanonical` ("16 GB"→"16GB"), `Create_AllowsMultiple_SetsFlag`; FAIL gör; sonra `src/CatalogDomainLab.Domain/Catalog/ProductTypes/ProductType.cs`te `Aliases`+`AddAlias`+`AllowsMultiple`+`Canonicalize` alias adımı (data-model sırası: sözlük→alias→serbest) + `Common/CatalogLabResourceConstants.cs`e `AliasTargetNotInVocabulary`; PASS + commit.

## Phase 3: US1 — Kanonik varyant (P1) 🎯 MVP

**Goal**: Varyant kombinasyonu tip şemasına kanonik snap; sözlük/şema-dışı red.
**Independent Test**: `VariantCombinationTests` — snap/red/alias senaryoları.

- [X] T002 [US1] VariantCombination şema-fabrikası: önce `tests/.../VariantCombinationTests.cs`i YENİDEN yaz — `Create_RawCaseVariant_SnapsToCanonical` ("16 gb"→"16GB"), `Create_ValueNotInVocabulary_ReturnsError` ("48GB"), `Create_KeyNotVariantRole_ReturnsError` (facet-rollü key), `Create_KeyNotInSchema_ReturnsError`, `Create_AliasValue_SnapsToCanonical`, `Create_DuplicateKey_ReturnsError`; FAIL; sonra `src/.../Catalog/SharedValueObjects.cs`te `VariantCombination.Create(ProductType, IEnumerable<(string Key, string Raw)>)` (contracts imzası) — `AttributeValuePair`ı `(Key, Value)` kanonik çifte evir, Guid ref kaldır; sabitler `VariantAttributeNotInSchema`/`VariantValueNotAllowed`; PASS.
- [X] T003 [US1] ProductVariant yeni fabrikaya geçir: `tests/.../ProductVariantTests.cs`teki kombinasyon kurulumunu tip-şemalı yola taşı (helper `Combo()` ProductType kurar); FAIL/düzelt döngüsü; `src/.../Catalog/ProductVariants/ProductVariant.cs` dokunuşu minimal (Combination tipi aynı kalır); tüm takım PASS + commit `feat(catalog): canonical variant combination (schema-snapped)`.

## Phase 4: US2 — Tip bağlama + facet snap + sözlük emekliliği (P1)

**Goal**: Product→ProductType bağlama; facet değerleri kanonik; global sözlükler silinir.
**Independent Test**: `ProductSchemaTests` — bağlama/snap/red/çoklu-değer.

- [X] T004 [US2] Product tip bağlama + facet snap: önce yeni `tests/.../ProductSchemaTests.cs` — `AssignType_Valid_StoresTypeId`, `SetFacetValue_RawCase_SnapsToCanonical` ("koşu"→"Koşu"), `SetFacetValue_ValueNotInVocabulary_ReturnsError` ("yüzme"), `SetFacetValue_KeyNotFacetRole_ReturnsError`, `SetFacetValue_WithoutAssignedType_ReturnsError`, `SetFacetValue_MultiValue_AppendsDistinct` (WiFi+Bluetooth, dup no-op), `SetFacetValue_SingleValue_LastWins`; FAIL; sonra `src/.../Catalog/Products/Product.cs`e `ProductTypeId`+`AssignType`+`SetFacetValue` ve `SharedValueObjects.cs`e `FacetValue(Key,Value)` (SpecificationValueRef yerine; `AddFacetValue` emekli); sabitler `ProductTypeNotAssigned`/`FacetAttributeNotInSchema`/`FacetValueNotAllowed`; PASS.
- [X] T005 [US2] Global sözlükleri emekli et (FR-009): `src/.../Catalog/SpecificationAttributes/` + `src/.../Catalog/ProductAttributes/` klasörlerini ve `tests/.../SpecificationAttributeTests.cs` + `ProductAttributeTests.cs`i SİL; `ProductAssociationsTests.cs`teki `AddFacetValue` testlerini `SetFacetValue` yoluna taşı; kullanılmayan sabitleri (`SpecAttribute*`/`Attribute(Name|Value)*`) temizle; build 0 hata + tüm takım PASS + commit `feat(catalog): product type binding + facet snap; retire global dictionaries`.

## Phase 5: US3 — Kompoze embedding metni (P2)

**Goal**: Ürün başına tek metin; anlam girer, fiyat/stok/kimlik girmez.
**Independent Test**: `EmbeddingTextTests`.

- [X] T006 [US3] BuildEmbeddingText: önce yeni `tests/.../EmbeddingTextTests.cs` — `BuildEmbeddingText_GroupedWithVariants_JoinsValuesPerAttribute` ("8GB, 16GB, 32GB" tek satır; varyant-başı blok yok), `BuildEmbeddingText_Always_ExcludesPriceStockIdentity` (fiyat/stok/Gtin/Sku değerleri metinde geçmez), `BuildEmbeddingText_WithTypeFacetsDescription_IncludesAll` (Tip/Ad/Özellikler/Açıklama satırları), `BuildEmbeddingText_SimpleNoVariants_SkipsVariantSection`, `BuildEmbeddingText_DeterministicOrder_SameInputSameText`; FAIL; sonra `src/.../Catalog/Products/Product.cs`e `BuildEmbeddingText(ProductType?, IEnumerable<ProductVariant>)` (EC EmbeddingText.Build deseni: satır-etiketli, boş bölüm atlanır; BrandId metne girmez); PASS + commit `feat(catalog): composed embedding text (BuildEmbeddingText)`.

## Phase 6: US4 — Gtin satılabilir birimde (P2)

**Goal**: Varyant kendi barkodunu taşır; Grouped ürün Gtin taşımaz.
**Independent Test**: `ProductVariantTests` + `ProductSchemaTests` Gtin senaryoları.

- [X] T007 [US4] Gtin taşıma kuralı: önce testler — `ProductVariantTests`e `Create_WithGtin_StoresGtin`, `SetGtin_Valid_UpdatesGtin`; `ProductSchemaTests`e `SetGtin_OnGrouped_ReturnsError`, `SetGtin_OnSimple_StoresGtin`; FAIL; sonra `src/.../Catalog/ProductVariants/ProductVariant.cs`e `Gtin?` alan + `Create(..., Gtin? gtin = null)` + `SetGtin`; `src/.../Catalog/Products/Product.cs`e `SetGtin` (Grouped → `GtinOnGroupedProduct` Error); PASS + commit `feat(catalog): barcode lives on sellable unit (variant Gtin; grouped forbidden)`.

## Phase 7: US5 — Sayaç dürüstlüğü (P3)

**Goal**: SalableVariantCount gerçek varyantlardan yeniden hesaplanır.
**Independent Test**: `ProductCoreTests` yeniden-hesap senaryoları.

- [X] T008 [US5] RecalculateSalableVariantCount: önce `tests/.../ProductCoreTests.cs`e — `RecalculateSalableVariantCount_MixedVariants_CountsOnlySalable` (2 satılabilir + 1 stok=0 → 2 + IsSalable true), `RecalculateSalableVariantCount_AllOutOfStock_ZeroAndNotSalable`, `RecalculateSalableVariantCount_OnSimple_ReturnsError`, `RecalculateSalableVariantCount_IgnoresOtherProductsVariants` (ProductId filtresi); FAIL; sonra `src/.../Catalog/Products/Product.cs`e metot (yalnız Grouped; `variants.Count(v => v.ProductId == Id && v.IsSalable)`); sabit `RecalculateOnSimpleProduct`; PASS + commit `feat(catalog): honest salable variant count (recalculate from variants)`.

## Final Phase: Polish

- [X] T009 README + model haritası güncelle: `README.md` — emekli sözlükler listeden düşer, ProductType/AttributeDefinition + FacetValue + kanonik kombinasyon + BuildEmbeddingText eklenir; test sayısı güncellenir; commit `docs: discovery model map update`.
- [X] T010 Quickstart doğrulaması: `dotnet build` 0 hata + `dotnet test` tüm takım yeşil; quickstart.md senaryo-test eşlemesi birebir tutuyor mu kontrol; sapma varsa düzelt; final commit.

## Dependencies

- T001 (Foundational) → her şeyin ön şartı (alias/çoklu-değer, US1+US2 kullanır).
- T002→T003 (US1 içi sıra). T004→T005 (US2 içi sıra; emeklilik snap'ten sonra).
- US1 ile US2 Foundational sonrası bağımsız BAŞLAYABİLİR ama ikisi de `SharedValueObjects.cs`/`Product.cs`e dokunur → sıralı öner (P yok).
- US3 (T006) US1+US2'ye bağlı (kanonik facet+varyant metni besler). US4 (T007) US2'ye bağlı (ProductSchemaTests + Grouped kuralı). US5 (T008) bağımsız (mevcut IsSalable üstüne) — T003 sonrası her an.
- T009-T010 en son.

## Parallel Opportunities

- Dosya çakışması nedeniyle gerçek [P] yok — tek kitaplık, çekirdek dosyalar ortak (`Product.cs`, `SharedValueObjects.cs`). Sıralı yürütme en temiz: T001→T002→T003→T004→T005→T006→T007→T008→T009→T010.

## Implementation Strategy

- **MVP = Foundational + US1** (T001-T003): kanonik varyant — keşif vaadinin kalbi ("16GB getir" güvenilir). Sonra US2 (şema tek ev), ardından P2'ler, P3, polish.
- Her task kendi commit'i; takım hiçbir commit'te kırmızı kalmaz.
