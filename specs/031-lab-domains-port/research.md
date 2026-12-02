# Research: 031 Lab Port Kararları

Faz 0 — NEEDS CLARIFICATION kalmadı; aşağıda port eşlemelerinin karar kayıtları.

## K1: Yapı → BC eşlemesi

- **Decision**: Varyant bacağı + PriceList/TaxCategory/MediaAsset/Currency → Catalog; Country →
  Customer; Shipment/ShippingMethod → Order; Warehouse → Stock; Discount/DiscountSelection → Discount.
- **Rationale**: Lab tek-proje laboratuvardı; EC çok-BC. Eşleme iş alanına göre: fiyatlandırma/vergi/
  medya/para-birimi = katalog yönetimi; ülke = adres referansı; sevkiyat = sipariş yerine-getirme;
  depo = envanter; indirim = kampanya alanı.
- **Alternatives considered**: Hepsi Catalog'a (lab'daki gibi) → BC izolasyonunu anlamsızlaştırır,
  İlke I ruhuna aykırı. Yeni Shipping BC'si → tüketicisi yokken servis açmak YAGNI.

## K2: Lab Orders/Customers/Payments taşınmaz

- **Decision**: Taşınmaz.
- **Rationale**: EC'de yaşayan zengin BC'ler var (Order 094 pay-by-link, Customer AddressBook,
  Payment intent makinesi). Lab kopyaları nop-öğrenim damıtımıydı — EC modelleri zaten üstün.
- **Alternatives considered**: Davranış karşılaştırıp zenginleştirme → ayrı inceleme işi, port değil.

## K3: Discount, Campaign'in YANINA

- **Decision**: Lab Discount yeni aggregate olarak Discount BC'ye girer; Campaign + 
  `ProductDiscountChanged` kablosu AYNEN durur.
- **Rationale**: Campaign canlı kabloya sahip (Catalog DiscountRate kopyası 003). İkisinin de yayıncı
  süreci henüz yok — çakışma ancak yürürlük süreci (CampaignWindowProcess benzeri) açılınca doğar;
  o dilim hangisinin yaşayacağına karar verir. Bu dilimde söküm riski almaya gerek yok.
- **Alternatives considered**: Campaign'i söküp Discount'a geçmek → ProductDiscountChanged kontratı +
  Catalog kopya kablosu + mevcut testlere dokunur, dilimi şişirir; geri-dönüşü zor.

## K4: Ortak tipler — bilinçli tekrar

- **Decision**: Lab'ın AggregateRoot/ResultDomain/MessageItem kopyaları TAŞINMAZ → EC
  `Common.Domains`/`Common.Results` kullanılır. Money BC-başına kopya: Catalog'da VAR
  (ProductValueObjects), Discount'a YENİ kopya eklenir.
- **Rationale**: Common zaten paylaşılan altyapı; Money ise domain VO'su — BC-arası paylaşım İlke I'e
  takılır, conventions "bilinçli tekrar" bunu açıkça sanksiyonlar.
- **Alternatives considered**: Money'yi Common'a çıkarmak → ortak domain modeli yasağı (İlke I).

## K5: Lab Money null-dönüş vs EC Money ResultDomain

- **Decision**: EC Catalog Money (mevcut) korunur; Discount kopyası EC desenine uyar (statik Create).
  Lab'ın `Money?` null-dönüş imzası EC'de sürmez — EC VO deseni neyse o.
- **Rationale**: 030'da Catalog Money zaten EC'de; lab zaten "EC Money birebir (R4)" notu taşır.

## K6: FacetValue VO'su taşınmaz

- **Decision**: Lab `FacetValue` (list of record) yerine EC'nin `Dictionary<string, List<string>>`
  Facets modeli (030) korunur.
- **Rationale**: jsonb arama yolu (`data->'Facets'->'<key>'->'$values'`) + BM25 facet filtreleri bu
  şekle bağlı; değiştirmek 018/030 arama katmanını kırar, sıfır kazanç.

## K7: Product Simple/Grouped — mevcut Create'in evrimi

- **Decision**: Mevcut `Create(name, gtin, price, description)` Simple üretir (Kind=Simple default);
  YENİ `CreateGrouped(name)` eklenir. Mevcut SetPrice/SetStockCount'a Grouped guard'ı eklenir
  (lab davranışı). Grouped'ta Gtin yok → Gtin alanı `string` → nullable'a GEVŞEMEZ; Grouped fabrikası
  Gtin'siz kurar, mevcut unique-index sparse davranışıyla uyum data-model'de.
- **Rationale**: Mevcut 22k ürün + tüm tüketiciler (arama/consumer'lar) Simple varsayımıyla yaşıyor;
  default Kind=Simple ile eski belgeler kırılmaz (enum default 0 = Simple).
- **Alternatives considered**: Lab'daki gibi CreateSimple'a rename → tüm çağıran/test dalgası, kazanç yok.

## K8: Varyant stok yazarı ŞİMDİLİK Catalog

- **Decision**: `ProductVariant.SetStockCount` Catalog içinde serbest çağrılır; Stock BC varyant
  kavramı BİLMEZ. `VariantStockChanged` kablosu yok.
- **Rationale**: Lab notu da "gerçek kablo Faz 2" der; Stock BC'ye varyant eklemek bu dilimi katlar.
  Ürün-doğuş yolu bile yokken kablo spekülatif.
- **Alternatives considered**: Stock BC'de varyant → StockItem ProductId-unique varsayımı kırılır,
  StockChanged kontratı değişir; sonraki dilim.

## K9: Marten kaydı — minimum

- **Decision**: Yeni aggregate'ler için MartenExtensions'a yalnız gereken index'ler: ProductVariant
  (ProductId index; Sku unique DEĞİL — çok-depo/çok-liste senaryosu netleşmeden kilitlememek).
  Diğerleri kayıtsız (Marten ilk kullanımda şema kurar; InvariantGlobalization ı-tuzağını kökten çözer).
- **Rationale**: Yazma yolu yokken agresif index spekülatif; `ApplyAllDatabaseChangesOnStartup` var.

## K10: Test uyarlama haritası

- **Decision**: Lab test dosyaları hedef BC test projesine taşınır; adlar `Method_Condition_Outcome`
  korunur; `CatalogLabResourceConstants` → hedef servisin ResourceConstants sabitleri. ProductCoreTests/
  EmbeddingTextTests mevcut EC ProductTests ile ÇAKIŞANLAR uyarlanır (EC davranışı otorite), yeni
  davranışlar (Grouped/sayaç/ölçü/ilişki) eklenir. MoneyTests/BaseTypesTests taşınmaz (EC'de eşdeğeri var).
- **Rationale**: SC-001 "lab davranış testleri EC'de geçer" + İlke VI test-first.
