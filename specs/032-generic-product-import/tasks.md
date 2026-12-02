# Tasks: Generik Ürün Import

**Input**: spec.md + plan.md + research.md + data-model.md + contracts/ (032)
**Tests**: Saf domain parçaları TEST-FIRST (İlke VI) — test task'ı implementasyondan ÖNCE.

## Phase 1: Setup

- [X] T001 ClosedXML sürümünü `Directory.Packages.props`'ta doğrula/ekle + `Catalog.Api.csproj`'a sürümsüz `PackageReference`
- [X] T002 `src/services/catalog/Catalog.Api/Options/ImportOptions.cs` — Enabled(bool, default false) + FilePath; `AddOptions<T>().BindConfiguration(...).ValidateDataAnnotations().ValidateOnStart()` kaydı Program.cs'e

## Phase 2: Foundational (US'leri bloklar)

- [X] T003 `ProductAdded` kontrat: `InStock` bool SİLİNDİ, yerine `int InitialStock = 0` (kullanıcı kararı — yayıncısız dönemde sadeleşme); Stock tüketicisi aynen yazar (T020'nin özü buraya çekildi)
- [X] T004 Faz A script (repo-DIŞI, `~/dev/book-crawl/derive_schemas.py`): v2 xlsx → sektör×key değer-frekans → OpenAI önerisi (kanonik+alias; distinct>200 → serbest) → taslak `product-type-schemas.json`
- [X] T005 **ONAY KAPISI:** taslak JSON kullanıcıya sunulur; onaylı hali `src/services/catalog/Catalog.Api/Domains/ProductTypes/product-type-schemas.json` (Content copy-to-output) — contracts/product-type-schemas.md biçimi

## Phase 3: US1 — Tip şemaları doğar (P1) 🎯 MVP

**Goal**: Açılışta 7 sektör şeması idempotent tohumlanır. **Independent Test**: boot → 7 ProductType; ikinci boot değişiklik üretmez; bozuk artefakt açılışı durdurur.

- [X] T006 [US1] TEST-FIRST `tests/Catalog.Api.Tests/SchemaSeedDataTests.cs` — JSON→AttributeDefinition map: rol eşleme, closed/serbest, alias hedef-sözlükte doğrulaması, çift-key red, Variant-rollü ≤1/tip
- [X] T007 [US1] `Domains/ProductTypes/SchemaSeedData.cs` — saf map (JSON modeli → `ProductType.Create`+`AddAttribute`+`AddAlias` çağrı planı); Result hatası fail-fast taşınır
- [X] T008 [US1] `Domains/ProductTypes/ProductTypeSeeder.cs` — açılışta idempotent (tip ADI varsa dokunma); bozuk artefakt → exception (açılış DURUR); Program.cs kaydı (BookTypeSeeder'ın eski deseni)
- [X] T009 [US1] `ProductType.cs:72` bayat yorum düzelt (BookTypeSeeder → ProductTypeSeeder); build + test yeşil

## Phase 4: US2 — Ürünler metinle erişilebilir doğar (P2)

**Goal**: Tek-varyantlı satırlar Simple ürün; idempotent; koşu özeti. **Independent Test**: import koşar → sayılar dosyayla tutarlı; metin araması sonuç döner; ikinci koşu değişiklik üretmez.

- [X] T010 [P] [US2] TEST-FIRST `tests/Catalog.Api.Tests/SyntheticGtinTests.cs` — determinizm (aynı Ad|Marka→aynı kimlik), `KY-` prefix, CoverKey-allowlist uyumu (harf/rakam/tire)
- [X] T011 [P] [US2] TEST-FIRST `tests/Catalog.Api.Tests/ImportRowTests.cs` — data-model tablosu: Özellikler parse (`key=value; `), fiyat parse (boş/negatif→null), kategori kaynağı (Trendyol temiz ad/kitapta tur), Name-boş atla, InitialStock seed tablosu (gerçek adet > Hayır→0 > Evet→%10 stoksuz/%90 20-50 > Grouped→0; rastgele enjekte edilebilir — test deterministik)
- [X] T012 [US2] `Import/SyntheticGtin.cs` + `Import/ImportRow.cs` — saf (T010/T011 yeşile)
- [X] T013 [US2] `Import/ImportWorker.cs` — hosted service: Enabled guard, ClosedXML hücre-referanslı okuma, kimlik setleri ön-yükleme (Gtin+Sku tek sorgu), 500'lük parti `SaveChangesAsync`+`PublishAsync` (outbox atomik), koşu-sonu özet log (FR-009 sayaçları)
- [X] T014 [US2] Satır→Simple akışı worker içinde: `Product.Create`→`AssignType`→`SetFacetValue` hunisi (Canonicalize→alias; eşleşmeyen atla+say; marka/kategori serbest facet)→`SetPopularity`→`ProductAdded(Barcode=Gtin, CoverSourceUrl, InitialStock)`
- [X] T015 [US2] Program.cs worker kaydı; Aspire canlı mini-doğrulama (küçük deneme dosyasıyla): sayılar + `/products/search?text=...` sonuç + ikinci koşu no-op

## Phase 5: US3 — Varyantlı ürünler doğar (P3)

**Goal**: Çok-varyantlı satır → Grouped + varyantlar; tümü düşerse Simple'a geri çekilme. **Independent Test**: Grouped sayısı ≈ 6.8k; kombinasyonlar kanonik; stoklu varyantlı Grouped satılabilir.

- [X] T016 [P] [US3] TEST-FIRST `tests/Catalog.Api.Tests/VariantCellParserTests.cs` — `S✓[sku]@1599.99; …` → VariantSpec listesi; ✗/fiyatsız/bozuk-parça düşer+sayılır; boş hücre
- [X] T017 [US3] `Import/VariantCellParser.cs` — saf parser (T016 yeşile)
- [X] T018 [US3] Worker Grouped yolu: `CreateGrouped`→`SetSku(TY-Gtin)`→tip/facet→varyant başına `ProductVariant.Create` (şemanın TEK Variant-rollü key'i + `VariantCombination`; ✓→30-50 ✗→0; Result hatası→varyant düş+say)→`RecalculateSalableVariantCount`→`ProductAdded(Barcode=Sku, InitialStock=0)`; TÜM varyant düştü→Simple geri-çekilme+say; Grouped idempotensi Sku setinden
- [X] T019 [US3] Aspire canlı mini-doğrulama: Grouped örnek ürün varyantlı + `IsSalable` doğru; özet log geri-çekilme sayısı

## Phase 6: US4 — Yan etkiler akar (P4)

**Goal**: Stok/kapak/embedding zincirleri canlı. **Independent Test**: quickstart SC doğrulamaları.

- [X] T020 [P] [US4] Stock `CatalogConsumers` — `InitialStock` aynen yazılır; rastgele dal silindi (T003'le birlikte yapıldı)
- [X] T021 [P] [US4] `src/services/catalog/Catalog.Api/FileConsumers.cs` — `CoverIngested` eşlemesi `Gtin == Isbn VEYA Sku == Isbn`
- [X] T022 [US4] TAM koşu (gerçek v2 dosyası) + quickstart doğrulaması: SC-001/002/003/004/005 + stok sayımı + kapak damlaması + embedding backfill artışı + `semantic_search` yeni sektör sonucu

## Phase 7: Polish

- [X] T023 [P] FLOW.md as-built: Catalog 1 (planned→ProductTypeSeeder anchor), 2a (ImportWorker anchor), 3c (Sku eşleme); Stock 1b (InitialStock as-built); open hotspot kalmadı kontrolü
- [X] T024 [P] CLAUDE.md BC haritası: Catalog satırına 032 (ürün-doğuş yolu GERİ: artefakt-tohumlu 7 tip + config-gated import; "ürün-doğuş yolu YOK" ibareleri düşer); "Ürün yazım yolu" bölümü güncellenir
- [X] T025 `dotnet build && dotnet test` tam yeşil; `Import:Enabled=false`'a çekilmiş config; işin özeti + kalan damlalar (kapak/embedding süresi) rapor

## Dependencies

- Phase 1 → Phase 2 → US1 → US2 → US3 → US4 → Polish (US'ler sıralı: US2 şemaya, US3 worker'a, US4 event alanına muhtaç)
- T004→T005→T008 (artefakt kapısı); T003 T014'ten önce; T020/T021 birbirinden bağımsız [P]

## Implementation Strategy

MVP = US1 (şemalar). Her US sonunda build+test yeşil + mini canlı doğrulama; TAM koşu yalnız T022'de
(63.8k bir kez). [P] işaretli task'lar farklı dosya — paralel koşabilir.
