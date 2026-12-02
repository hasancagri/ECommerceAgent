# Data Model: Generik Keşif Modeli

Hedef: `~/dev/CatalogDomainLab` saf domain. Mevcut tipler evrilir; yeni aggregate YOK (silinen 2 var).

## ProductType (mevcut — genişler)

- `Name` · `Attributes: IReadOnlyList<AttributeDefinition>` · `AddAttribute` (dup-key Error) · `Find(key)`.
- Değişiklik yok çekirdekte; genişleme AttributeDefinition'da.

## AttributeDefinition (VO — genişler)

- Mevcut: `Key` · `Role (Identity|Variant|Facet|Descriptive)` · `Required` · `AllowedValues` ·
  `Accepts` · `Canonicalize`.
- **Yeni**: `Aliases: IReadOnlyDictionary<string,string>` (alias→kanonik; `AddAlias(alias, canonical)`
  — canonical sözlükte olmalı, Error değilse) · `AllowsMultiple: bool` (çoklu-değer facet).
- `Canonicalize(raw)` sırası: boş→null · sözlük birebir (CI) → kanonik · alias (CI) → kanonik ·
  serbest (sözlüksüz) → trim · aksi → null.

## Product (genişler)

- **Yeni alanlar**: `ProductTypeId: Guid?` (bağlama `AssignType(ProductType)` — Id saklanır) ·
  `Facets: IReadOnlyList<FacetValue>` (eski `SpecificationValueRef` listesi yerine).
- **Yeni davranış**:
  - `AssignType(ProductType type)` — Id kaydeder; facet/varyant doğrulamanın ön şartı.
  - `SetFacetValue(ProductType type, string key, string raw)` — şart: `type.Id == ProductTypeId`;
    key şemada + Role==Facet değilse Error; `Canonicalize` null → Error; `AllowsMultiple=false` ise
    aynı key'in eski değeri değişir, `true` ise kanonik değer kümeye eklenir (dup no-op). 
  - `SetGtin(Gtin)` — Grouped'ta Error (`GtinOnGroupedProduct`); Simple'da atar.
  - `RecalculateSalableVariantCount(IEnumerable<ProductVariant> variants)` — yalnız Grouped;
    `variants.Count(v => v.ProductId == Id && v.IsSalable)` → sayaç.
  - `BuildEmbeddingText(ProductType? type, IEnumerable<ProductVariant> variants)` — satır-etiketli:
    `Tip:` (type.Name) · `Ad:` · `Marka:` (ad çözümü port işi — lab'da BrandName parametre YOK,
    BrandId metne girmez; bkz. contracts) · `Özellikler:` (facet key=value listesi) · `Seçenekler:`
    (variants kombinasyon değerleri attribute-başına tekil birleşim) · `Açıklama:`. Fiyat/stok/
    Gtin/Sku GİRMEZ. Boş bölüm atlanır.
- `CreateGrouped` imzası Gtin almaz (zaten almıyor); Grouped'ta `Gtin` hep null kalır.

## FacetValue (yeni VO — `SpecificationValueRef`'in yerine)

- `Key: string` · `Value: string` (ikisi de kanonik — fabrika `Create(key, canonicalValue)` iç/internal;
  kanonikleştirme Product.SetFacetValue yolundan geçer).

## VariantCombination (VO — fabrika değişir)

- **Yeni fabrika**: `Create(ProductType type, IEnumerable<(string key, string raw)> pairs)` —
  her key: şemada + `Role==Variant` değilse Error (`VariantAttributeNotInSchema`); `Canonicalize(raw)`
  null → Error (`VariantValueNotAllowed`); dup key → Error (mevcut). `Pairs` artık
  `(Key, CanonicalValue)` string çifti — Guid `ProductAttributeId` KALKAR (sözlük emekli).
- `AttributeValuePair` → `(Key, Value)` şekline evrilir ya da sadeleşip tuple-record olur.

## ProductVariant (genişler)

- **Yeni**: `Gtin: Gtin?` — `Create(..., Gtin? gtin = null)` + `SetGtin(Gtin)`.
- Kombinasyon artık yalnız şema-doğrulamalı fabrikadan gelir (tip parametreli yol).

## Silinen

- `SpecificationAttributes/SpecificationAttribute.cs` + testleri.
- `ProductAttributes/ProductAttribute.cs` + testleri.
- `SpecificationValueRef` (yerine FacetValue).
- İlgili hata kodu sabitleri temizlenir; yeni sabitler: `ProductTypeNotAssigned` ·
  `FacetAttributeNotInSchema` · `FacetValueNotAllowed` · `GtinOnGroupedProduct` ·
  `VariantAttributeNotInSchema` · `VariantValueNotAllowed` · `AliasTargetNotInVocabulary` ·
  `RecalculateOnSimpleProduct`.

## Değişmezler (invariant özeti)

1. Facet/varyant değeri HER ZAMAN kanonik saklanır; kanonikleşemeyen değer yazılMAZ.
2. Grouped ürün Gtin taşımaz; barkod satılabilir birimde (Simple ürün gövdesi / varyant).
3. Embedding metni fiyat/stok/kimlik içermez.
4. Çoklu-değer facet idempotent; tek-değer facet son-değer-kazanır.
5. Sayaç yeniden-hesabı yalnız Grouped + yalnız kendi varyantları.
