# Domain API Contract (lab public yüzeyi)

Tüketici = port dilimleri (EC Catalog) + lab testleri. İmzalar:

```csharp
// AttributeDefinition (VO)
static ResultDomain<AttributeDefinition> Create(string key, AttributeRole role, bool required,
    IEnumerable<string>? allowedValues = null, bool allowsMultiple = false);
ResultDomain AddAlias(string alias, string canonical);   // canonical sözlükte değilse Error
string? Canonicalize(string raw);                        // sözlük→alias→serbest; geçersiz null
bool Accepts(string value);

// ProductType (aggregate — mevcut + yukarıdaki genişleme)
static ResultDomain<ProductType> Create(string name);
ResultDomain AddAttribute(AttributeDefinition definition);
AttributeDefinition? Find(string key);

// Product (genişleme)
ResultDomain AssignType(ProductType type);
ResultDomain SetFacetValue(ProductType type, string key, string rawValue);
ResultDomain SetGtin(Gtin gtin);                         // Grouped → Error
ResultDomain RecalculateSalableVariantCount(IEnumerable<ProductVariant> variants); // Simple → Error
string BuildEmbeddingText(ProductType? type, IEnumerable<ProductVariant> variants);

// FacetValue (VO) — Product.Facets elemanı
// record FacetValue { string Key; string Value; }  (kanonik; dışarıdan yalnız okunur)

// VariantCombination (VO — fabrika değişir)
static ResultDomain<VariantCombination> Create(
    ProductType type, IEnumerable<(string Key, string Raw)> pairs);
// Pairs: IReadOnlyList<(string Key, string Value)>  (kanonik)

// ProductVariant (genişleme)
static ResultDomain<ProductVariant> Create(Guid productId, Sku sku, VariantCombination combination,
    Money? price = null, int stockCount = 0, Gtin? gtin = null);
ResultDomain SetGtin(Gtin gtin);
```

Notlar:
- `BuildEmbeddingText` SAF — hiçbir dış çağrı yok; marka ADI lab'da çözülmez (BrandId metne girmez;
  port'ta ad-çözümlü overload eklenebilir).
- Emekli: `SpecificationAttribute`, `ProductAttribute`, `SpecificationValueRef`,
  eski `VariantCombination.Create(IEnumerable<AttributeValuePair>)`, `AttributeValuePair.Create(Guid,…)`.
