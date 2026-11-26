# Tasks: EC Catalog Generikleştirme (Faz 1 Port)

**Input**: `specs/030-catalog-generic-port/` (spec/plan/research/data-model/contracts)
**Hedef**: `~/dev/ECommerceAgent` (Catalog BC içi + gateway rota silme + Catalog testleri + FLOW.md)
**Test-first**: saf domain (İlke VI) — aggregate/VO/EmbeddingText testleri implementasyondan önce.
**Yeşil-nokta kuralı**: EC tek çözüm; her task sonunda `dotnet build` 0 hata + `dotnet test` yeşil → commit.

## Phase 1: Setup

- [X] T001 Feature branch aç: `git checkout -b 030-catalog-generic-port` (master'a doğrudan yazılmaz); başlangıç `dotnet build && dotnet test` yeşil kanıtı.

## Phase 2: Foundational — yeni aggregate'ler (additive, mevcut koda dokunmaz)

- [X] T002 ProductType + AttributeDefinition portu: önce testler `tests/Catalog.Api.Tests/ProductTypeTests.cs` (lab `ProductTypeTests` uyarlanır: Create/AddAttribute-dup/Find-CI/Accepts/Canonicalize/alias/çoklu-değer — adlar `Method_Condition_Outcome`); FAIL; sonra `src/services/catalog/Catalog.Api/Domains/ProductTypes/ProductType.cs` (lab'dan; namespace `Catalog.Api.Domains.ProductTypes`, `Common.Results.ResultDomain`, kodlar `CatalogResourceConstants`a: `ProductTypeNameRequired`/`AttributeDefinitionKeyRequired`/`AttributeDefinitionDuplicate`/`AliasTargetNotInVocabulary`); PASS + commit.
- [X] T003 [P] Brand + Category portu: önce testler `tests/Catalog.Api.Tests/BrandTests.cs` + `CategoryTests.cs` (lab testleri uyarlanır; Category self-parent guard); FAIL; sonra `Domains/Brands/Brand.cs` + `Domains/Categories/Category.cs` (lab'dan; kodlar `BrandNameRequired`/`CategoryNameRequired`/`CategorySelfParent`); PASS + commit. (Eski tek-leaf Category varsa bu task'ta DEĞİL — T005 dalgasında sökülür.)

## Phase 3: US1 — Product generikleşir + kitap-DNA silinir (P1) 🎯 çekirdek dalga

**Goal**: Product kitap-alanlarından arınır; Authors/Publishers/ImportJobs/BookTaxonomy/WorkKey silinir; çözüm yeşil.
**Independent Test**: ProductTests yeni davranışla geçer; grep temizliği (quickstart SC-001) sıfır eşleşme.

- [X] T004 [US1] Product yeni-model testleri: `tests/Catalog.Api.Tests/ProductTests.cs` YENİDEN yazılır (kalan davranışlar: Create fiyatsız-doğum/SetPrice guard/SetStockCount/SetImage/IsSalable=fiyat∧stok; YENİ: `AssignType_Valid_StoresTypeId`, `SetFacetValue_RawCase_SnapsToCanonical`, `SetFacetValue_ValueNotInVocabulary_ReturnsError`, `SetFacetValue_MultiValue_AppendsDistinct`, `SetFacetValue_SingleValue_LastWins`, `SetFacetValue_WithoutAssignedType_ReturnsError`, `AddCategory_Duplicate_NoDuplicateEntry`, `SetBrand_Valid_StoresBrandId`; SİLİNEN davranış testleri kalkar: SetEnrichment/WorkKey/yazar-bacağı); derlenmeyen RED kabul.
- [X] T005 [US1] Çekirdek dalga (tek yeşil-noktaya kadar sıralı):
  (a) `Domains/Products/Product.cs` — data-model.md "kalan/silinen/yeni" listesi birebir; `FacetValue` VO `ValueObjects/ProductValueObjects.cs`e; `BuildEmbeddingText(ProductType?)` dahil; kodlar `ProductTypeNotAssigned`/`FacetAttributeNotInSchema`/`FacetValueNotAllowed`.
  (b) SİL: `Domains/Authors/` · `Domains/Publishers/` · `Domains/ImportJobs/` · `Domains/Products/BookTaxonomy.cs` · `Helpers/ExcelRowMapper.cs` · `Helpers/WorkKeyNormalizer.cs` (varsa) · `Process/ImportJobWorker.cs` · `Filters/` import'a-özel filtre varsa koru/temizle (AdminApiKeyEndpointFilter KALIR).
  (c) `Program.cs` — ImportJobWorker/MapImportJobEndpoints kayıtları çıkar; `Extensions/MartenExtensions.cs` — Author/Publisher/ImportJob kayıtları çıkar, ProductType(Name unique)/Brand/Category + ProductTypeId/BrandId indexleri girer.
  (d) Derleme kalıntıları: `ProductEndpointExtension`/`GetBook`/`SearchProducts`/Agents sorguları/`Search/*` içindeki Author/Publisher/taksonomi referansları GEÇİCİ olarak facet-temelli minimal karşılığa bağlanır (tam arama evrimi T007'de) — hedef: çözüm derlenir.
  (e) SİL testler: `Authors/` · `Publishers/` · `ImportJobTests` · `ExcelRowMapperTests` · `BookTaxonomyTests` · `WorkKeyNormalizerTests`.
  `dotnet build` 0 hata + `dotnet test` yeşil (T004 testleri dahil) + grep temizliği → commit `feat(catalog)!: generic product core; drop book DNA + Authors/Publishers/ImportJobs`.
- [X] T006 [US1] Gateway rota silme: `src/others/Gateway/appsettings.json` — `catalog-admin` rotası çıkar (`/api/catalog/**` kalır); build + commit `feat(gateway): drop catalog admin import route`.

## Phase 4: US2 — BOOK tohumu + şema-kanonik akış (P1)

**Goal**: BOOK tipi açılışta idempotent tohumlanır; eski 98 taksonomi değeri + takma-adlar şemada.
**Independent Test**: Seeder saf kurulum fonksiyonu unit testli; değer birebirliği testle sayılır.

- [X] T007a [US2] Tohum verisi + testler: `Domains/ProductTypes/BookTypeSeedData.cs` (statik holder: eski BookTaxonomy tür/ton/seviye/konu değerleri + takma-adlar BİREBİR; author/publisher/language serbest facet tanımları); test `tests/Catalog.Api.Tests/BookTypeSeedTests.cs` — `BuildBookType_Seed_ContainsAll98TaxonomyValues` (eski değer listesiyle karşılaştırır), `BuildBookType_Aliases_MapToCanonical`, `BuildBookType_AuthorFacet_IsMultiValueFreeText`; FAIL→PASS.
- [X] T007b [US2] Açılış seeder'ı: `Domains/ProductTypes/BookTypeSeeder.cs` (IHostedService/başlangıç çağrısı — "BOOK var mı? yoksa kur" idempotent; `Program.cs` kaydı); build + commit `feat(catalog): BOOK product type seed (taxonomy -> schema)`.

## Phase 5: US3 — Arama + ScoutAgent generik facet'e evrilir (P1)

**Goal**: BM25+pgvector+facet filtreleri `Facets` jsonb üstünden; dış imzalar korunur; şema-temelli doğrulama.
**Independent Test**: Predicate/validator/sorgu-birim testleri; canlı doğrulama ürün-doğuş dilimine devredilir.

- [X] T008 [US3] SchemaFacetValidator: önce test `tests/Catalog.Api.Tests/SchemaFacetValidatorTests.cs` (`Validate_UnknownValue_ReturnsError`, `Validate_AliasValue_Canonicalizes`, `Validate_KnownValues_Passes` — BOOK şemasına karşı); FAIL; sonra `Search/SchemaFacetValidator.cs` (eski `TaxonomyFacetValidator` SİLİNİR); REST 400 davranışı endpoint'te korunur; PASS.
- [X] T009 [US3] Predicate/sorgu evrimi: `Search/SearchPredicateBuilder.cs` + `ProductSearchQueries.cs` + `SearchRequest.cs`/`SearchParameters.cs` — Genre/Moods/AudienceLevel/Themes kolon filtreleri → `Facets` jsonb (`=ANY`/`?|`; BM25 `@@@` DIŞI — 021 dersi); author/publisher parametreleri facet filtresine map; `SearchPredicateBuilderTests`/`ProductSearchValidationTests`/`SearchModeResolutionTests` yeni şekle güncellenir; build+test + commit.
- [X] T010 [US3] SimilarBooks + Agents sorguları: `Search/SimilarBooksQueries.cs` (theme+mood → facet örtüşme; `DISTINCT ON WorkKey` kalkar; stok-önce sürer) + `Domains/Products/SimilarBooksOptions.cs` + `Features/Agents/Queries/*` (SearchBooks/SimilarBooks/SemanticSearch/RecommendBooks — dış tool imzaları AYNEN, iç dolgu facet) + `Features/Queries/GetBook.cs`/`ProductEndpointExtension.cs` (yazar/yayınevi cevap alanları facet'ten; kitap-özel alanlar düşer); build+test + commit `feat(catalog): search + agent tools on generic facets`.

## Phase 6: US4 — Generik embedding metni (P2)

- [X] T011 [US4] EmbeddingText generikleşir: önce `tests/Catalog.Api.Tests/EmbeddingTextTests.cs` YENİDEN (`Build_WithTypeFacetsDescription_IncludesAll`, `Build_Always_ExcludesPriceStockIdentity`, `Build_EmptySections_Skipped`, `Hash_SameInput_Stable`); FAIL; sonra `Search/EmbeddingText.cs` — `Build(name, typeName, facets, description)` (satır-etiketli; eski taksonomi parametreleri kalkar) + `Process/EmbeddingBackfillWorker.cs` çağrı yeri yeni imzaya; PASS + commit.

## Phase 7: US5 — Kategori ağacı entegrasyonu (P3)

- [X] T012 [US5] Ürün-kategori bağı + arama: Product.CategoryIds zaten T005'te; `SearchRequest.categoryId` filtresi yeni çoklu-kategori alanına bağlanır (`CategoryIds.Contains`); ilgili arama testi güncellenir; build+test + commit. (Gezinme yüzeyi AÇILMAZ.)

## Final Phase: Polish

- [X] T013 FLOW.md + CLAUDE.md hizası: `src/services/catalog/FLOW.md` — import süreci çıkar; "tip şeması tohumu + facet kanonikleştirme + ürün-doğuş-yolu-yok" süreci girer (EventStorming notasyonu; İlke VII AYNI PR). `CLAUDE.md` BC haritası catalog satırı güncellenir (Authors/Publishers/ImportJobs gitti, ProductType/Brand/FacetValue geldi; ürün yazım yolu YOK notu). Commit `docs: catalog FLOW + CLAUDE map (generic port)`.
- [X] T014 Quickstart doğrulaması: SC-001 grep sıfır · `dotnet build`+`dotnet test` çözüm yeşil · Aspire açılışı (boş katalog, crash yok, BOOK tohumu DB'de) · `git diff --stat` BC-dışı sıfır kanıtı. Sapma → düzelt. Final commit.

## Dependencies

- T001 → hepsi. T002 → T003(P)/T004+ (ProductType'ı Product/seeder/validator kullanır).
- T004→T005→T006 (US1 içi sıra; T005 çekirdek dalga — bölünemez yeşil-nokta).
- T007a→T007b (US2); T005 sonrası. T008→T009→T010 (US3); T005+T007 sonrası (validator BOOK şeması ister).
- T011 (US4) T005 sonrası bağımsız. T012 (US5) T009 sonrası. T013-T014 en son.

## Parallel Opportunities

- T003 [P] (yeni dosyalar, T002 ile çakışmaz — ama ikisi de CatalogResourceConstants'a dokunur; sıralı da olur).
- Gerisi sıralı: Catalog.Api çekirdek dosyaları ortak.

## Implementation Strategy

- **MVP = T001-T005**: generik Product + silmeler + derlenen çözüm — pivotun geri-dönülmez çekirdeği.
- Sonra BOOK tohumu (US2) → arama evrimi (US3) → embedding (US4) → kategori (US5) → docs/doğrulama.
- Canlı dolu-katalog doğrulaması bu dilimde YOK (bilinçli) — ürün-doğuş dilimi sonrası.
