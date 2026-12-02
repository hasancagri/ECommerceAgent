# Data Model: 031 Lab Port

Kaynak: `~/dev/CatalogDomainLab/src/CatalogDomainLab.Domain` (davranış otoritesi). Tüm aggregate'ler
EC `Common.Domains.AggregateRoot`'tan türer; hatalar `ResultDomain` + servis ResourceConstants kodu.

## Catalog BC

### Product (GENİŞLER — mevcut alanlar korunur)

| Yeni alan | Tip | Kural |
|---|---|---|
| Kind | ProductKind enum (Simple=0, Grouped=1) | default Simple — eski belgeler kırılmaz |
| Sku | Sku? (VO) | opsiyonel; SetSku davranışı |
| Dimensions | Dimensions? (VO) | SetDimensions |
| Tags | List<string> (private + IReadOnlyList) | AddTag: boş red, çift no-op |
| RelatedProductIds / CrossSellProductIds | List<Guid> (private) | AddRelated/AddCrossSell: kendine-red, çift no-op |
| SalableVariantCount | int | yalnız Grouped (Simple'da red), ≥0; RecalculateSalableVariantCount(variants) yalnız kendi ProductId'li satılabilirleri sayar |

Davranış değişiklikleri: `SetPrice`/`SetStockCount` Grouped'ta red; `SetGtin` YENİ (Grouped'ta red);
`CreateGrouped(name)` YENİ (Gtin'siz, fiyatsız); `IsSalable` = Simple ? fiyat>0∧stok>0 : SalableVariantCount>0;
`BuildEmbeddingText(type, variants)` overload — "Seçenekler" satırı (attribute-başına tekil, ekleniş sırası).

NOT (Gtin): Grouped ürün Gtin taşımaz → mevcut `Gtin` alanı `string` kalır, Grouped'ta `string.Empty`.
Unique-index boş-değer çakışması: MartenExtensions'taki Gtin unique index'i Grouped belgeleri
çakıştırmayacak şekilde doğrulanır (boş Gtin'li 2. Grouped ürün kaydı implement'te canlı test edilir;
gerekirse index computed-sparse'a çevrilir — implement kararı).

### ProductVariant (YENİ aggregate)

| Alan | Tip | Kural |
|---|---|---|
| ProductId | Guid | zorunlu (Grouped ebeveyn) |
| Sku | Sku (VO) | zorunlu |
| Gtin | Gtin? (VO — YENİ, ProductValueObjects) | opsiyonel; SetGtin |
| Price | Money? | null = satış-dışı; SetPrice >0 |
| StockCount | int | ≥0; SetStockCount |
| Combination | VariantCombination (VO) | zorunlu |
| IsSalable | türetilmiş | Price>0 ∧ Stock>0 |

Create guard'ları: negatif stok red, ≤0 fiyat red.

### VO'lar (ProductValueObjects.cs'e eklenir; Money zaten var)

- **Sku**: boş/whitespace → null; trim. (lab birebir)
- **Gtin VO**: EC Product'ta Gtin string alan olarak kalır (030 kararı); VO yalnız ProductVariant için.
- **Dimensions**: Weight/Width/Height/Length + WeightUnit/LengthUnit enum; negatif → Error.
- **VariantCombination**: `Create(ProductType, pairs)` — boş red; CI-çift-key red; key şemada
  Variant-rollü değil → red; değer `Canonicalize` edilemez → red; kanonik çiftler sıralı saklanır.

### PriceList (YENİ aggregate) + PriceListItem (child)

- Create(name, calcType, calcValue): ad boş red; değer<0 red; yüzde stratejilerinde (0,100] dışı red.
- SetDateRange: bitiş<başlangıç red. AddItem(productId, Money). AddCustomerRole: çift no-op.
- IsActiveAt(atUtc): Active ∧ pencere-içi. PriceCalculationType enum aggregate dosyasında.

### TaxCategory / MediaAsset / Currency (YENİ aggregate'ler)

- TaxCategory: Create/Rename ad-boş red; DisplayOrder.
- MediaAsset: MediaType enum (Picture/Video/Download); fileName/contentType boş red; yalnız metadata+URL.
- Currency: kod boş red + büyük harf; Rate ≤0 red (Create + SetRate); Published default true.

## Customer BC

### Country (YENİ aggregate) + StateProvince (child)

- Create(name, iso2): ad boş red; ISO büyük harf (null→empty). AddState: ad boş red. AllowsShipping default true.

## Order BC

### Shipment (YENİ aggregate) + ShipmentItem (child)

- Create(orderId). AddItem(orderItemId, qty): gönderilmişse red; qty≤0 red.
- MarkShipped(trackingNo, atUtc): mükerrer red; boş gönderi red.
- MarkDelivered(atUtc): gönderilmemişse red.

### ShippingMethod (YENİ aggregate, ayrı klasör)

- Create(name, description, displayOrder): ad boş red.

## Stock BC

### Warehouse (YENİ aggregate)

- Create(name): ad boş red.

## Discount BC

### Discount (YENİ aggregate — Campaign DURUR)

- CreatePercentage(name, type, pct): ad boş red; pct (0,100] dışı red.
- CreateFixed(name, type, Money): ad boş red; tutar ≤0 red.
- SetMaximumDiscountAmount / SetDateRange (bitiş<başlangıç red) / SetCoupon (boş red; RequiresCouponCode=true)
  / SetLimitation(limitation, times).
- IsActiveAt: pencere yoksa hep aktif. ValidateCoupon: zorunlu değilse true; CI eşleşme.
- CalculateDiscount(amount): yüzde→oran, üst sınır keser; sabit→tutar; negatif kırpılır (≥0).
- RecordUsage: NTimes limit aşımı red; sayacı artırır.
- DiscountType (OrderTotal/OrderSubTotal/Skus/Categories/Shipping) + DiscountLimitation enum'ları aggregate dosyasında.

### DiscountSelection (saf statik sınıf — aggregate DEĞİL)

- SelectWinner(candidates, atUtc): aktifler içinde StartDateUtc desc (null=MinValue) ilk — son-başlayan-kazanır.

### Money VO (Discount BC kopyası — bilinçli tekrar)

- Catalog Money ile aynı şekil; `Domains/Discounts/ValueObjects/DiscountValueObjects.cs`.

## Kalıcılık notları

- Marten belge tipleri ilk yazımda şema kurar; yeni index yalnız ProductVariant.ProductId (K9).
- InvariantGlobalization repo-geneli → ı-tablo tuzağı yok, DocumentAlias gerekmez.
- Product'a eklenen alanlar additive — mevcut jsonb belgeler default'larla okunur (Kind=0 Simple).
