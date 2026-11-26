# Implementation Plan: EC Catalog Generikleştirme (Faz 1 Port)

**Branch**: `030-catalog-generic-port` | **Date**: 2026-11-26 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/030-catalog-generic-port/spec.md`

## Summary

CatalogDomainLab'da kanıtlanan generik keşif modeli EC Catalog BC'sine taşınır (tek-SKU, BC-içi):
Product kitap-DNA'sından arınır; Authors/Publishers/ImportJobs/BookTaxonomy/WorkKey SİLİNİR;
Brand + ProductType(PTD, BOOK tohumlu) + FacetValue girer; arama (BM25+pgvector) ve ScoutAgent
tool'ları generik facet'e evrilerek KORUNUR. Ürün-doğuş yolu bu dilimde yok (bilinçli) —
canlı uçtan-uca doğrulama sonraki dilime devredilir.

## Technical Context

**Language/Version**: C# / .NET 10 · **Primary Dependencies**: Marten (Postgres belge/jsonb,
ParadeDB pg_search BM25 + pgvector), Wolverine, HybridCache, MAF/MCP (mevcut; sürüm değişikliği YOK)

**Storage**: catalogDb — temiz şema (lokal boş, migration YOK; `ApplyAllDatabaseChangesOnStartup`)

**Testing**: xUnit+Shouldly saf unit (`tests/Catalog.Api.Tests`); host/integration YOK (İlke VI)

**Target Platform**: Aspire AppHost altında Catalog.Api servisi

**Project Type**: mevcut mikroservis BC'si içi evrim

**Performance Goals**: mevcut arama perf korunur (tek-SQL SearchAsync deseni değişmez)

**Constraints**: BC-dışı SIFIR değişiklik (kontratlar/gateway/diğer BC'ler); kopar-gevşetme-değil;
PriceList/varyant/Grouped girmez

**Scale/Scope**: ~benzersiz 25-30 dosya dokunulur; ~10 dosya + 2 klasör + 6 test dosyası silinir

## Constitution Check

| İlke | Durum |
|---|---|
| I (BC izolasyonu) | GEÇER — tüm değişiklik Catalog içi; kontrat/proto dosyalarına dokunulmaz (FR-011). `ProductAdded` yayıncısı (import) silinir ama KONTRAT durur — tüketiciler (File/Stock) kırılmaz, boşta bekler. |
| II (zengin aggregate) | GEÇER — lab Product/ProductType/Brand davranış-zengin taşınır; anemik yok. |
| III (VSA+CQRS) | GEÇER — mevcut slice yapısı korunur; silinen slice'lar (import) bütün olarak kalkar. |
| IV (Result) | GEÇER — `ResultDomain` + `CatalogResourceConstants` kodları. |
| V (scope yetki) | GEÇER — yüzey değişmiyor (admin-import ucu siliniyor; yeni yüzey açılmıyor). |
| VI (test) | GEÇER — saf domain test-first; Marten/SQL yolları canlı (sonraki dilim). |
| VII (FLOW.md) | DİKKAT — Catalog FLOW.md import sürecini anlatıyor; silme = süreç değişikliği → FLOW.md AYNI PR'da güncellenir (task). |
| VIII (sır) | GEÇER — sır yüzeyi yok. |

İhlal yok → Complexity Tracking boş.

## Project Structure

### Documentation (this feature)

```text
specs/030-catalog-generic-port/
├── plan.md · research.md · data-model.md · quickstart.md
├── contracts/surface-preservation.md
└── tasks.md (speckit-tasks üretir)
```

### Source Code (envanter-temelli dokunma haritası)

```text
src/services/catalog/Catalog.Api/
├── Domains/Products/
│   ├── Product.cs                      # EVRİLİR: kitap-alanları çıkar; ProductTypeId+Facets+
│   │                                   #   AssignType/SetFacetValue/BuildEmbeddingText girer
│   ├── BookTaxonomy.cs                 # SİLİNİR (değerleri BOOK tohumuna taşınır)
│   ├── SimilarBooksOptions.cs          # EVRİLİR (facet-temelli skorlar; WorkKey çıkar)
│   ├── ValueObjects/ProductValueObjects.cs  # EVRİLİR: FacetValue girer; Money kalır
│   ├── ProductEndpointExtension.cs     # EVRİLİR: yazar/yayınevi alanları facet'ten okunur
│   └── Features/ (Queries/GetBook, SearchProducts; Agents/Queries/*)  # EVRİLİR (facet-temelli)
├── Domains/ProductTypes/ProductType.cs # YENİ (lab'dan) + BookTypeSeeder (BOOK tohumu, idempotent)
├── Domains/Brands/Brand.cs             # YENİ (lab'dan)
├── Domains/Categories/Category.cs      # YENİ (ağaç; lab'dan)
├── Domains/Authors/ · Domains/Publishers/ · Domains/ImportJobs/   # SİLİNİR
├── Helpers/ (ExcelRowMapper, WorkKeyNormalizer, NameNormalization?)  # Excel+WorkKey SİLİNİR
├── Process/ (ImportJobWorker SİLİNİR · EmbeddingBackfillWorker KALIR)
├── Search/ (EmbeddingText→generik · TaxonomyFacetValidator→SchemaFacetValidator ·
│            SearchPredicateBuilder/ProductSearchQueries/SimilarBooksQueries facet-jsonb'ye evrilir)
├── Filters/AdminApiKeyEndpointFilter   # KALIR (başka admin ucu yoksa da iskelet korunur)
├── Extensions/MartenExtensions.cs      # EVRİLİR: Author/Publisher/ImportJob kayıtları çıkar;
│                                       #   ProductType/Brand/Category + facet index girer
├── Program.cs                          # EVRİLİR: ImportJobWorker/MapImportJobEndpoints çıkar; seeder girer
└── FLOW.md                             # GÜNCELLENİR (import süreci çıkar; şema/tohum süreci girer)

src/others/Gateway/appsettings.json     # catalog-admin import rotası SİLİNİR (admin başka uç yoksa)
tests/Catalog.Api.Tests/                # Authors/Publishers/ImportJob/Excel/WorkKey/BookTaxonomy
                                        #   testleri SİLİNİR; ProductType/Brand/Category/FacetValue/
                                        #   EmbeddingText(generik) testleri lab'dan uyarlanır
```

**Structure Decision**: Mevcut VSA yerleşimi korunur; lab dosyaları EC konvansiyonlarına
(namespace/GlobalUsings/ResourceConstants) uyarlanarak kopyalanır — lab'a geri-bağımlılık YOK.

## Tasarım Kararları (research.md özeti)

- Facet depolama: `Product.Facets` = `FacetValue(Key,Value)` listesi, Marten jsonb; arama filtresi
  021 deseniyle `= ANY`/`?|` jsonb sorgusu (BM25 `@@@` token çarpışması DIŞI — mevcut ders korunur).
- BOOK tohumu: `Process/`'te değil Program açılışında idempotent seeder (ImportJobWorker silindiği
  için durum-güdümlü worker kalmıyor; seeder tek-atımlık, mevcut `identity-admin` seed deseni).
- `search_books` tool imzası: dış şekil korunur (publisher/author parametreleri facet filtrelerine
  map edilir) — ScoutAgent extract akışı DEĞİŞMEZ (FR-009, ayrı dilim).
