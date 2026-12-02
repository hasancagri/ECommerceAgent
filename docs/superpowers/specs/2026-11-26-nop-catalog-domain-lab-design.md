# nopCommerce Catalog → DDD Domain Lab — Tasarım Belgesi

**Tarih:** 2026-11-26
**Durum:** onay bekliyor
**İlgili:** [[catalog-generic-marketplace-pivot]] · [[025-embedding-backbone-personalization-arc]] · [[018-unified-search]]

## Niyet ve neden

ECommerceAgent'ı kitap-katalogdan **generik (her sektör / her fiziksel ürün) keşif-marketplace**'ine
taşıma pivotunun ilk somut adımı. Moat = sektör değil **motor** (ScoutAgent + embedding keşif +
kişiselleştirme); kitap = ilk vitrin.

nopCommerce = olgun, savaş-test edilmiş katalog modeli — ama anemik, EF-bağlı, katmanlı. Bu belge
**iki işi** ayırır:

1. **nop Catalog modelini DDD'ye damıt** — anemik + EF yapıyı zengin aggregate / VO / invariant /
   Result desenine çevir. nop'un *bilgeliğini* al, *kodunu* değil.
2. **ECommerceAgent'a al** — model oturunca seçerek absorbe et (ayrı, sonraki iş).

Doğrudan ECommerceAgent Catalog'u yerinde değiştirmek riskli: çalışan kitap-katalog (prod canlı,
22k kitap, embedding) kirlenir, Docker reset / re-embed maliyeti erken ödenir. Bu yüzden **ayrı,
saf-domain bir laboratuvarda** model kanıtlanır; port ayrı karar.

## Hedefler

- nop Catalog'un generik keşif-marketplace'ine değer katan kavramlarını **zengin DDD** olarak ifade et.
- Model **kitap-agnostik** doğsun — hiçbir kitap-DNA'sı (ISBN-anlamlı Gtin, PageCount, Binding,
  BookTaxonomy, WorkKey, Author, okuma-sayaçları) sandbox'a girmez.
- **Varyant yolu B**'yi (varyant = ayrı satılabilir birim) saf domain olarak kanıtla.
- Çıktı **port-edilebilir**: sandbox aggregate'leri ECommerceAgent Catalog'a kopyala-yapıştır yakınlığında.
- Saf domain davranışı **test-first** (İlke VI) — aggregate metotları + VO'lar unit test'li.

## Hedef-değil (non-goals)

- EF / Marten / Wolverine / REST / Aspire / herhangi bir altyapı. **Yalnız domain yapıları + test.**
- ECommerceAgent'a port (iş 2, ayrı spec). Bu belge yalnız iş 1.
- Order / Payment / Customer / Basket yeniden-türetme — EC'de zaten çalışıyor, nop'tan türetmek gerileme.
- Varyantın Stock/Basket/Order'a dokunan kenarları (pivot Faz 2, port-zamanı).
- Generik arama/facet REST yüzeyi + import (pivot Faz 3-4).

## Anti-hedefler (başarısızlık işaretleri)

- Teknik olarak derlense de nop'un anemik şişkinliğini (GiftCard/Rental/Recurring/Download/TierPrice/
  RewardPoints/ReturnRequest/ACL/multi-store/Tax/Vendor) taşırsa **başarısız** — bunlar keşif moat'ına
  katkısız, bilinçle elendi.
- Model kitaba özel bir alan taşırsa (generiklik ihlali) başarısız.
- Port adımında "aslında EC AggregateRoot'una uymuyor" çıkarsa (yaklaşım yanlış seçilmiş) başarısız.

## Kısıtlar

- **Tek satıcı (first-party).** Mallar mağazanın → nop `Vendor` (çok-satıcı/komisyon/payout) **alınmaz**.
  "Ürün kimin markası" ihtiyacını **Brand** (nop Manufacturer) karşılar.
- **Kopar, gevşetme.** Kitap-alanları silinir, opsiyonel bırakılmaz (kullanıcı kararı).
- ECommerceAgent konvansiyonları port hedefi: zengin aggregate (`AggregateRoot` tabanı: Id + denetim),
  VO = `record` + private ctor + statik `Create`, davranış `ResultDomain`/`ResultDomain<T>` döner,
  invariant aggregate içinde (koleksiyon private, okuma `IReadOnlyList`), test adı `Method_Condition_Outcome`.
- Mod: **öğrenme ama işe-döndürülebilir** — prodüksiyon-kalite desen, arz/müşteri peşinde koşma yok.

## Yaklaşımlar

**Yaklaşım 1 — nop-sadık, sonra adapte.** Saf C# sınıfları, hiçbir dış tipe bağımlı değil; nop
kavramlarını birebir DDD'ye çevir, port anında EC tabanına uydur.
*Takas:* şekli iki kez verme — sandbox temiz ama port'ta ciddi yeniden-kablolama; port'ta "EC
tabanına uymuyor" riski geç çıkar.

**Yaklaşım 2 — ECommerceAgent-sadık baştan (SEÇİLDİ).** Sandbox gün-1'den EC domain tabanını kullanır
(`AggregateRoot`, `ResultDomain`, VO deseni, test adı). Altyapı (EF/Marten/Wolverine) **yok**, ama
domain *dili* aynı. EC'den yalnız birkaç taban tipi kopyalanır (`Common/Domains/AggregateRoot.cs`,
`Common/Results/ResultDomain.cs` + `MessageItem`).
*Takas:* birkaç taban tipi kopyalama (küçük, değişmez).
*Kazanç:* iş 2 = kopyala-yapıştır; sandbox gerçek port hedefinin diliyle konuşur; "uymuyor" riski
gün-1'de görünür.

**Yaklaşım 3 — EC Catalog'u yerinde generikleştir.** Reddedildi: çalışan prod katalog kirlenir, erken
reset maliyeti, geri-dönüş riski; pivot notunun "ayrı projede şekillendir" kararına aykırı.

**Seçim:** Yaklaşım 2. Gerekçe yukarıda.

## Kapsam — alınan / elenen nop kavramları

**Kesin al (Catalog çekirdek):**
- `ProductType` **Simple / Grouped** — Grouped = varyant ebeveyni.
- **Varyant yolu B:** `ProductVariant` = ayrı satılabilir birim (kendi Sku/Price/Stock), nop
  `ProductAttributeCombination`'ın damıtımı (kombinasyon başına SKU/fiyat/stok).
- **`ProductAttribute` (varyant boyutu)** ↔ **`SpecificationAttribute` (facet)** ayrımı — pivotun kilit
  bilgeliği. ProductAttribute SKU/fiyat/stok değiştirir; SpecificationAttribute yalnız filtre
  (`AllowFiltering`), fiyat-stok değiştirmez.
- `Category` **ağaç** (`ParentCategoryId`) — EC'de tek-leaf'e inmişti, nop ağaç geri.
- `Brand` (nop `Manufacturer`) — ürün markası/üreticisi, facet + filtre.
- `ProductTag` · `RelatedProduct` + `CrossSellProduct` (keşif motoruna yakıt).

**Al ama port'ta tart (cross-domain, EC'de zayıf/yok):**
- **Ölçü birimi + weight/dimensions** — generik fiziksel ürün için şart (kitap değil kg/litre/cm;
  kargo hesabına girer). Sandbox'ta Product VO'su olarak modellenir.
- **`Discounts`** (kupon + kural-tabanlı) — EC `Campaign` zayıf (tek ürün + oran). Sandbox'ta
  opsiyonel ikinci aggregate; port kararı ayrı.

**Alınmaz (israf / zaten var / alakasız):**
- GiftCard · Rental · Recurring · Download · TierPrice · RewardPoints · ReturnRequest · ACL ·
  multi-store · Tax · **Vendor** · Blog/Topic/Cms/Menu/Message/Affiliate/Seo/Gdpr.
- Order/Payment/Customer/Basket (EC'de çalışıyor).

## Karar verilen model (generik Catalog)

Ubiquitous dil; alan listeleri yönlendirici, birebir şart değil.

**`Product` (AggregateRoot, gruplama ebeveyni)**
- `Name`, `ShortDescription`, `FullDescription`
- `Sku`, `Gtin` (generik ürün kodları, nullable — ISBN-anlamı YOK)
- `BrandId` (Brand referansı)
- `ProductType` enum (`Simple | Grouped`) — `Product.cs` içinde (ayrı dosya yok)
- `Dimensions` VO (weight + W/H/L + ölçü birimi referansı)
- Kategori üyeliği (çoklu), facet değerleri (SpecificationAttribute option ref'leri), tag'ler,
  Related/CrossSell ürün ref'leri — hepsi private koleksiyon, okuma `IReadOnlyList`, mutasyon aggregate metodundan
- **Simple:** kendi `Price`/`StockCount`'u (tek satılabilir birim)
- **Grouped:** fiyat/stok varyantlarda; Product fiyatsız/stoksuz gruplama kabuğu + denormalize
  `SalableVariantCount` (aşağı R1)
- `IsSalable`: Simple → `Price>0 ∧ Stock>0`; Grouped → `SalableVariantCount > 0`. **(Yazar-bacağı
  düşer — kitaba özeldi.)**

**`ProductVariant` (AggregateRoot — yol B)**
- `ProductId` (ebeveyn), kendi `Sku` / `Price` / `StockCount`
- Varyantı tanımlayan ProductAttribute değer kombinasyonu (ör. Renk=Kırmızı, Beden=M) — VO
- `IsSalable = Price>0 ∧ Stock>0`

**`ProductAttribute` (AggregateRoot — varyant boyut sözlüğü)**
- `Name` (ör. "Renk", "Beden") + değer kümesi; varyant SKU/fiyat/stok etkiler.

**`SpecificationAttribute` (AggregateRoot — facet sözlüğü)**
- `Name` (ör. "Malzeme", "Menşe") + option değerleri + `AllowFiltering`; yalnız filtre, SKU etkisiz.

**`Category` (AggregateRoot — ağaç)**
- `Name`, `Description`, `ParentCategoryId` (null = kök), `DisplayOrder`. Döngü-engeli invariant'ı.

**`Brand` (AggregateRoot)**
- `Name`, `Description`. (nop Manufacturer damıtımı.)

**VO'lar** (`<Aggregate>/ValueObjects/...`): `Money` (R4), `Sku`, `Gtin`, `Dimensions` (R3),
`VariantCombination` (ProductAttribute değer çiftleri), `SpecificationValueRef`.

**(Opsiyonel, port'ta tart)** `Discount` aggregate: kupon kodu + kural (kategori/ürün/sepet hedefi) +
zaman penceresi.

## Reviewer sonrası kararlar (yazarın kararı, onaya açık)

- **R1 — Varyant = ayrı AggregateRoot + denormalize sayaç.** Yol B pivotta kilitli (varyant = ayrı
  satılabilir birim; Stock/Basket/Order ona re-key olur). Product, varyantları private koleksiyonda
  TUTMAZ (ayrı aggregate); Grouped `IsSalable` için Product'ta denormalize `SalableVariantCount`
  taşınır — EC'nin `StockCount`-kopya desenini aynalar (`StockChanged`→Catalog kopyası). Lab'da sayaç
  bir aggregate metoduyla set edilir; port'ta gerçek kablo (`VariantStockChanged`→Product kopya, Faz 2).
- **R2 — Attribute/Spec referansları opak, construction-time doğrulanır; sözlük-kanonikleştirme port'a
  ertelenir.** `VariantCombination` ve `SpecificationValueRef` değerleri VO olarak kendi içinde (şekil/
  non-empty) doğrulanır; ama ProductAttribute/SpecificationAttribute sözlüğüne karşı kanonikleştirme
  (kitap `SetEnrichment` gibi) sözlük-aggregate'i YÜKLEMEK ister → altyapı gerekir → lab kapsamı dışı.
  Lab opak ref saklar; port'ta domain-service kanonikleştirir. Lab-altyapısızlık ilkesinden.
- **R3 — Ölçü birimi = `Dimensions` VO içinde enum**, ayrı aggregate değil. nop `MeasureWeight`/
  `MeasureDimension` tabloları lab için aşırı; enum (ör. `WeightUnit`, `LengthUnit`) VO'ya gömülür.
- **R4 — `Money` = EC VO'su birebir aynalanır:** `Amount` (decimal) + `Currency` (string, default
  `"TRY"`) + private ctor + statik `Create` (negatifse null) + `Zero`. Tek-para varsayımı (TRY);
  multi-currency alınmaz (multi-store/Tax elendiğiyle tutarlı).

## Builder'a bırakılan

- **Varyant kombinasyonu temsili:** `VariantCombination` VO'nun tam şekli (ProductAttribute değer
  çiftleri nasıl tutulur — nop `AttributesXml`'in düzgün-tipli karşılığı). İki küçük şekli dene,
  temiz olanı seç; aggregate davranışını değiştirmez.
- **Simple ↔ Grouped geçişi:** bir Product tipini değiştirebilir mi, yoksa doğumda sabit mi —
  sandbox'ta en basit invariant'la başla (doğumda sabit), gerekirse gevşet.
- Proje adı önerisi: `~/dev/CatalogDomainLab` (ayrı repo, EC dışı — kullanıcı "dev ayrı" dedi).
  Tek .NET classlib + xUnit/Shouldly test projesi.

## Port-zamanına ertelenen kararlar (iş 2, bu belgenin dışı)

- **Author facet mi entity mi:** generik nop modelinde Author kavramı YOK (Manufacturer +
  SpecificationAttribute var). Sandbox Author taşımaz. "Kitaplar yazar-sayfası/bio/`get_author`/
  yazar-arama'yı korusun mu" = port kararı, sandbox'ı etkilemez.
- Varyantın Stock (tek-yazar/ProductId-unique) / Basket / Order re-key'i (pivot Faz 2).
- embedding/BM25 input'unun generik facet'ten beslenmesi (pivot Faz 1 port + Faz 3).
