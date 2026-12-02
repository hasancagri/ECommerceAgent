# Implementation Plan: Generik Ürün Import

**Branch**: `032-generic-product-import` | **Date**: 2026-12-02 | **Spec**: [spec.md](spec.md)

**Input**: `specs/032-generic-product-import/spec.md` + onaylı tasarım belgesi
`docs/superpowers/specs/2026-12-02-generic-import-design.md`

## Summary

Ürün-doğuş yolu (030'da söküldü) generik kurulur: (A) offline LLM sözlük damıtması →
insan-onaylı `product-type-schemas.json`; (B) açılışta idempotent `ProductTypeSeeder` (7 sektör);
(C) config-gated `ImportWorker` — xlsx satır → Simple/Grouped ürün + kanonik facet + varyant +
`ProductAdded(InitialStock, CoverSourceUrl)`. Yan zincirler (Stock seed, kapak, embedding backfill)
mevcut kablolarla akar; tek genişleme `FileConsumers` Gtin-veya-Sku eşlemesi.

## Technical Context

**Language/Version**: C# / .NET 10 (mevcut çözüm)
**Primary Dependencies**: Marten (Postgres), Wolverine (in-proc + RabbitMQ fanout), ClosedXML
(xlsx okuma — çözümde emsal 004; `Directory.Packages.props`'ta duruyorsa aynen, yoksa eklenir),
Options pattern. Faz A script'i repo-DIŞI Python + OpenAI (enrich_books.py emsali).
**Storage**: catalogDb (Marten; Product/ProductType/ProductVariant mevcut) — YENİ tablo yok
**Testing**: xUnit + Shouldly, saf unit (İlke VI); parser/map/kanonikleştirme test-first
**Target Platform**: Aspire AppHost altında Catalog.Api hosted service
**Project Type**: mevcut mikroservis çözümüne dilim
**Performance Goals**: 63.805 satır tek koşuda < ~10 dk (batch session, 500'lük parti)
**Constraints**: koşuda LLM yok (deterministik artefakt); insert-only idempotensi; event'ler additive
**Scale/Scope**: 63.805 ürün · 7 tip şeması · ~6.8k Grouped + ~25k varyant · 41k kapak indirme (File BC, damla)

## Constitution Check

*GATE: geçti — ihlal yok.*

- **İlke I (BC izolasyonu):** Import Catalog-içi; dışa yol yalnız `ProductAdded` fanout (additive
  alan). Stock/File kendi tüketicisinde işler; DB çaprazlaması yok. ✅
- **İlke II (zengin aggregate):** Doğum/facet/varyant yolu MEVCUT aggregate metotlarından
  (`Create/CreateGrouped/SetSku/AssignType/SetFacetValue/ProductVariant.Create`); worker glue'dur,
  kural taşımaz. Model değişikliği YOK. ✅
- **İlke III (VSA/CQRS):** Worker kullanıcı-tetiksiz süreç → `Process/` değil mi? Hayır — tek-seferlik
  açılış işi, `Process/` dayanıklı-süreç evi; emsal `EmbeddingBackfillWorker`/`RegistryBackfillHostedService`
  hosted-service kökte. Aynı yerleşim. Repository yok, handler yok (slice açılmaz — niyet yüzeyi değil). ✅
- **İlke IV (Result):** Aggregate çağrılarının Result'ları işlenir; hata → satır-sayaç. ✅
- **İlke V (scope):** Yüzey yok (config-gated worker) — yetki gerekmiyor. ✅
- **İlke VI (test):** Saf parçalar (Varyantlar parser, satır-map, sentetik Gtin, kanonikleştirme
  çözümü, seed-data map) test-first; Marten/RabbitMQ yolu Aspire'da elle. ✅
- **İlke VII (FLOW.md):** Mini-storm işlendi (Catalog 1/2a/3c + Stock 1b); implement'te
  planned ekleri as-built'e döner. ✅
- **İlke VIII (sır):** OpenAI key yalnız offline script'te (repo-dışı), log'a girmez. ✅

## Project Structure

### Documentation (this feature)

```text
specs/032-generic-product-import/
├── plan.md • research.md • data-model.md • quickstart.md
├── contracts/product-type-schemas.md   # artefakt JSON biçimi
├── contracts/product-added-v2.md       # ProductAdded additive alan
└── tasks.md                            # /speckit-tasks üretir
```

### Source Code (repository root)

```text
src/services/catalog/Catalog.Api/
├── Domains/ProductTypes/ProductTypeSeeder.cs        # YENİ — artefakttan 7 tip (idempotent)
├── Domains/ProductTypes/product-type-schemas.json   # YENİ — insan-onaylı artefakt (embedded/copy)
├── Import/ImportWorker.cs                           # YENİ — config-gated hosted service
├── Import/ImportRow.cs                              # YENİ — satır DTO + saf map
├── Import/VariantCellParser.cs                      # YENİ — "S✓[sku]@1599.99; …" parser (saf)
├── Import/SyntheticGtin.cs                          # YENİ — KY-{sha256 kısa} (saf, deterministik)
├── Import/SchemaSeedData.cs                         # YENİ — JSON → AttributeDefinition map (saf)
├── Options/ImportOptions.cs                         # YENİ — Enabled + FilePath
├── FileConsumers.cs                                 # DEĞİŞİR — Gtin VEYA Sku eşleme
└── Program.cs                                       # DEĞİŞİR — seeder + worker kaydı + options

src/others/Shared/IntegrationEvents.cs               # DEĞİŞİR — ProductAdded.InitialStock (int?, additive)
src/services/stock/Stock.Api/CatalogConsumers.cs     # DEĞİŞİR — InitialStock non-null KAZANIR
tests/Catalog.Api.Tests/                             # YENİ testler (parser/map/gtin/seed-map)
src/services/catalog/FLOW.md + src/services/stock/FLOW.md  # planned → as-built
```

**Structure Decision**: Worker + yardımcıları `Import/` klasöründe (Domains dışı — kullanıcı-niyet
yüzeyi değil, süreç-glue; `Migration/` klasörlü File BC emsali). Seeder tip-domain'inin yanında
(BookTypeSeeder'ın eski evi). Faz A script'i repo-DIŞI (`~/dev/book-crawl` emsali), yalnız ÇIKTI
artefaktı repo'da.

## Complexity Tracking

İhlal yok — tablo boş.
