# Implementation Plan: Generik Keşif Modeli (PTD bağlama + kanonik varyant + kompoze embedding)

**Branch**: `029-generic-discovery-model` | **Date**: 2026-11-26 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/029-generic-discovery-model/spec.md`

## Summary

CatalogDomainLab'daki generik katalog modelini keşif-hazır hale getirir: Product bir ProductType
(Amazon PTD) şemasına bağlanır; facet + varyant değerleri şemanın kapalı sözlüğüne **kanonik**
yazılır (opak R2 kararı tersine döner); barkod satılabilir birime (varyant) iner; ürün başına tek
kompoze embedding metni üretilir (saf string — embed çağrısı YOK); satılabilir-varyant sayacı gerçek
varyantlardan yeniden hesaplanabilir. Global sözlük aggregate'leri (`SpecificationAttribute`/
`ProductAttribute`) emekli edilir — şema tek ev. Tamamı saf domain + test-first; altyapı yok.

## Technical Context

**Language/Version**: C# / .NET 10 (`Nullable`+`ImplicitUsings`)

**Primary Dependencies**: YOK — saf domain class library. Test: xUnit + Shouldly.

**Storage**: N/A (lab altyapısız; port'ta Marten/pgvector — bu dilim dışı)

**Testing**: xUnit + Shouldly, `tests/CatalogDomainLab.Domain.Tests` (mevcut 130 test yeşil)

**Target Platform**: .NET class library (platform bağımsız)

**Project Type**: library (ayrı repo `~/dev/CatalogDomainLab`; EC spec-kit'i yalnız artefakt evi)

**Performance Goals**: N/A (saf domain; ölçek kaygısı port dilimlerinde)

**Constraints**: Altyapı çağrısı yasak (DB/LLM/HTTP/vektör). EC konvansiyonları: zengin aggregate,
`ResultDomain`, VO=record+private ctor+Create, hata kodu sabit, test adı `Method_Condition_Outcome`.

**Scale/Scope**: ~6 dosya değişir/eklenir, 2 aggregate dosyası silinir; ~25-30 yeni test.

## Constitution Check

*GATE: lab EC çözümünün DIŞINDA (ayrı repo, BC değil) — anayasa ilkeleri "taşınabilir domain
disiplini" olarak uygulanır; BC/altyapı kapıları N/A.*

| İlke | Durum |
|---|---|
| I (BC izolasyonu) | N/A — lab tek kitaplık, BC yok. Port'ta Catalog BC içi kalacak (sıfır BC-dışı). |
| II (zengin aggregate) | UYGULANIR — davranış aggregate metodunda, koleksiyon private, VO=record+Create. |
| III (VSA+CQRS) | N/A — handler/endpoint yok (saf domain). |
| IV (Result) | UYGULANIR — davranış `ResultDomain`, hata kodu sabit. |
| V (scope yetki) | N/A — yüzey yok. |
| VI (test disiplini) | UYGULANIR — saf domain test-first; host/integration harness YOK (zaten yasak). |
| VII (FLOW.md) | N/A lab'da (BC değil); port dilimi Catalog FLOW.md'yi güncelleyecek. |
| VIII (sır) | N/A — sır/kimlik değeri yok. |

İhlal yok → Complexity Tracking boş.

## Project Structure

### Documentation (this feature)

```text
specs/029-generic-discovery-model/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/domain-api.md
└── tasks.md   (/speckit-tasks üretir)
```

### Source Code (hedef repo: ~/dev/CatalogDomainLab)

```text
src/CatalogDomainLab.Domain/
├── Common/CatalogLabResourceConstants.cs      # değişir: yeni kodlar + emekli kod temizliği
└── Catalog/
    ├── ProductTypes/ProductType.cs            # değişir: AttributeDefinition + alias + çoklu-değer
    ├── Products/Product.cs                    # değişir: ProductTypeId + facet snap + Gtin kuralı
    │                                          #          + BuildEmbeddingText + sayaç yeniden-hesap
    ├── ProductVariants/ProductVariant.cs      # değişir: Gtin + şema-kanonik kombinasyon kurulumu
    ├── SharedValueObjects.cs                  # değişir: FacetValue evrimi; VariantCombination
    │                                          #          şema-doğrulamalı fabrika
    ├── SpecificationAttributes/               # SİLİNİR (FR-009)
    └── ProductAttributes/                     # SİLİNİR (FR-009)

tests/CatalogDomainLab.Domain.Tests/
├── ProductTypeTests.cs                        # genişler: alias + çoklu-değer
├── ProductCoreTests.cs / yeni ProductSchemaTests.cs  # bağlama + facet snap + Gtin kuralı
├── ProductVariantTests.cs                     # genişler: kanonik kombinasyon + Gtin
├── EmbeddingTextTests.cs                      # yeni: kompoze metin
├── SpecificationAttributeTests.cs             # SİLİNİR
└── ProductAttributeTests.cs                   # SİLİNİR
```

**Structure Decision**: Mevcut lab yerleşimi korunur (aggregate klasörleri çoğul, VO'lar
`SharedValueObjects.cs`, sabitler `Common/`). Yeni dosya minimumu: yalnız test tarafında.

## Tasarım Kararları (research.md özeti)

- **Kanonikleştirme kurulum anında** (davranış metodu `ProductType` parametresi alır) — domain-service
  değil; aggregate-arası referans yalnız okuma amaçlı parametre geçişi (II ihlali değil).
- **FacetValue**: `SpecificationValueRef` yerini `FacetValue(Key, Value)` alır (şema-kanonik; Guid ref
  değil key — şema zaten tip içinde).
- **VariantCombination**: fabrika `Create(ProductType, pairs)` olur — Variant-rollü attribute kontrolü
  + kapalı-sözlük/alias kanonikleştirme fabrika içinde.
- **Grouped Gtin yasağı**: `Product.SetGtin` Grouped'ta Error; `CreateGrouped` Gtin almaz.
- **BuildEmbeddingText** EC `EmbeddingText.Build` deseni: satır-etiketli, boş bölüm atlanır;
  varyant değer birleşimi attribute-başına tekilleştirilmiş.
