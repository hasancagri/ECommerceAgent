# Research: Generik Keşif Modeli

Bilinmez yoktu (tasarım konuşması + lab kodu + EC emsalleri kararları verdi). Kayıt:

- **Decision**: Kanonikleştirme kurulum anında, davranış metodu `ProductType`'ı parametre alır
  (`Product.SetFacetValue(type, key, raw)`, `VariantCombination.Create(type, pairs)`).
  **Rationale**: Lab altyapısız — sözlük yüklemeli domain-service kurulamaz; parametre geçişi saf,
  test edilebilir; EC `SetEnrichment` (BookTaxonomy statik sözlük) emsalinin tip-başına genellemesi.
  **Alternatives**: (a) opak ref + port-zamanı doğrulama (eski R2) — müşteri sorguları ("XL boxer",
  "16GB") kanonik filtre istiyor, RED; (b) statik global sözlük (BookTaxonomy gibi) — tip-başına şema
  gerekir (SHOES≠BOOK), statik tek sözlük yetmez, RED.
- **Decision**: `SpecificationAttribute`/`ProductAttribute` global aggregate'leri silinir (FR-009).
  **Rationale**: ProductType/AttributeDefinition aynı bilgiyi rol + kapalı-sözlük + alias ile taşıyor;
  iki ev = tutarsızlık. **Alternatives**: ikisini yaşatıp senkron etmek — bilinçli tekrar değil
  çift-gerçek, RED.
- **Decision**: Facet referansı `FacetValue(Key, Value)` record'u (Guid ref değil).
  **Rationale**: Şema tip içinde yaşıyor; Guid dolaylaması değer katmıyor, key insan-okur + embedding
  metnine doğrudan girer. **Alternatives**: `SpecificationValueRef(Guid, value)` — emekli sözlüğe
  işaret ediyordu, anlamsız kaldı.
- **Decision**: Alias tek-katman (alias→kanonik; alias'ın alias'ı yok), case-insensitive.
  **Rationale**: EC BookTaxonomy takma-ad deseni; zincir çözümleme karmaşıklığı değersiz.
- **Decision**: Embedding metni EC `EmbeddingText.Build` biçimi (satır-etiketli, boş atlanır);
  fiyat/stok/kimlik dışarıda. **Rationale**: kanıtlanmış desen; hash/backfill port'ta aynen sürer.
