# Feature Specification: CatalogDomainLab Kalan Yapıların EC Portu

**Feature Branch**: `031-lab-domains-port`

**Created**: 2026-11-28

**Status**: Draft

**Input**: User description: "CatalogDomainLab kalan yapılarının EC'ye portu (031): Catalog varyant bacağı + PriceList/TaxCategory/MediaAsset/Currency (Catalog), Country/StateProvince (Customer), ShippingMethod/Shipment (Order), Warehouse (Stock), Discount/DiscountSelection (Discount). Lab Orders/Customers/Payments taşınmaz. Davranış + guard'lar birebir; testler lab'dan uyarlanır (test-first, İlke VI)."

**Kademe**: Tam — çok BC'ye yeni aggregate + tablo girer (Anayasa: artefakt ölçekleme).

## Bağlam

030, lab'ın keşif çekirdeğini (ProductType/Brand/Category + generik Product) taşıdı. Lab'da doğrulanmış
(155 test) kalan yapılar EC'ye henüz gelmedi. Bu dilim kalan TÜM taşınabilir yapıları ilgili BC'lere
port eder — **domain katmanı olarak**: aggregate davranışı + unit testler. Dış yüzey (endpoint/MCP),
yayıncı süreçler ve BC-arası kablolar SONRAKİ dilimler (JIT ilkesi; 002/003 dönüş deseni).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Varyantlı ürün modeli (Catalog) (Priority: P1)

Katalog yöneticisi tek üründe birden çok satılabilir birim tanımlayabilir: ürün Simple (kendi
fiyat/stok) ya da Grouped (varyant kabuğu) doğar; her varyant kendi Sku/Gtin/fiyat/stok + şema-kanonik
boyut kombinasyonu (ör. cilt=Karton + dil=Türkçe) taşır. Grouped ürünün satılabilirliği varyantlarından türetilir.

**Why this priority**: 029 keşif modelinin eksik yarısı — tek-SKU baskı/format çoğaltması (aynı kitabın
ciltli/karton ayrı ürün olması) bu modelle biter. Pivotun ana hedefi.

**Independent Test**: Grouped ürün + 2 varyant oluştur; satılabilir varyant sayacı ve IsSalable
türetmesi doğrulanır — başka hiçbir parça gerekmez.

**Acceptance Scenarios**:

1. **Given** BOOK tipli Grouped ürün, **When** şemada Variant-rollü `binding` için "karton" değeriyle varyant oluşturulur, **Then** değer kanonikleşir ("Karton") ve varyant ürüne bağlanır.
2. **Given** şemada olmayan boyut key'i, **When** kombinasyon oluşturulur, **Then** red (şema-dışı boyut).
3. **Given** fiyatlı+stoklu tek varyant, **When** sayaç yeniden hesaplanır, **Then** Grouped ürün satılabilir; varyant stoğu 0'a düşüp sayaç yeniden hesaplanınca satılamaz.
4. **Given** Simple ürün, **When** SalableVariantCount atanmaya çalışılır, **Then** red (yalnız Grouped).
5. **Given** Grouped ürün, **When** Gtin atanır, **Then** red — barkod satılabilir birimde (varyantta) yaşar.

---

### User Story 2 - Ürün zenginleştirme: ölçü/etiket/ilişki (Catalog) (Priority: P2)

Ürün fiziki ölçü (ağırlık/en/boy/yükseklik + birim), serbest etiketler ve ürün-ilişkileri
(ilişkili + çapraz-satış) taşıyabilir. Embedding metni varyant seçeneklerini de içerir.

**Why this priority**: Keşif/öneri sinyali — kargo (ölçü) ve öneri (ilişki) dilimlerinin ön koşulu.

**Independent Test**: Ürüne ölçü + etiket + ilişki ekle; guard'lar (negatif ölçü, boş etiket,
kendine-ilişki) ve embedding metninin "Seçenekler" satırı doğrulanır.

**Acceptance Scenarios**:

1. **Given** negatif ağırlık, **When** ölçü oluşturulur, **Then** red.
2. **Given** ürünün kendisi, **When** ilişkili ürün olarak eklenir, **Then** red; aynı ürün ikinci kez eklenirse no-op.
3. **Given** 2 varyantlı Grouped ürün, **When** embedding metni üretilir, **Then** "Seçenekler" satırı attribute-başına tekil değerleri içerir.

---

### User Story 3 - Katalog ticari altyapı: fiyat listesi, vergi sınıfı, medya, para birimi (Catalog) (Priority: P3)

Yönetici rol-hedefli zaman-pencereli fiyat listesi (sabit/indirim%/markup% stratejili + ürün-özel
ezme), vergi kategorisi, medya kaydı (resim/video/indirme metadata'sı) ve para birimi (kod + kur) tanımlayabilir.

**Why this priority**: B2B fiyatlandırma + vergi/çok-para temeli; bugün tüketicisi yok ama modelin
domain davranışı lab'da doğrulandı, port ucuz.

**Independent Test**: Her aggregate kendi guard'larıyla bağımsız test edilir (ad boş, yüzde aralığı,
tarih penceresi, kur ≤ 0...).

**Acceptance Scenarios**:

1. **Given** DiscountPercentage stratejisi, **When** değer 0 veya >100, **Then** red.
2. **Given** fiyat listesi, **When** bitiş < başlangıç pencere atanır, **Then** red.
3. **Given** para birimi, **When** kur ≤ 0 ile oluşturulur/güncellenir, **Then** red; kod büyük harfe çevrilir.
4. **Given** medya kaydı, **When** dosya adı veya içerik tipi boş, **Then** red.

---

### User Story 4 - Adres dizini: ülke + il/eyalet (Customer) (Priority: P3)

Adres defterinin referans verisi: ülke (ISO kodu + kargoya açık bayrağı) ve altında il/eyalet listesi.

**Independent Test**: Ülke oluştur + il ekle; boş ad guard'ları doğrulanır.

**Acceptance Scenarios**:

1. **Given** boş ülke adı, **When** oluşturulur, **Then** red; ISO kodu büyük harfe çevrilir.
2. **Given** ülke, **When** boş adlı il eklenir, **Then** red.

---

### User Story 5 - Sevkiyat: kargo yöntemi + gönderi yaşam döngüsü (Order) (Priority: P3)

Sipariş kalemleri gönderilere bölünür: kalem ekleme yalnız gönderimden önce; gönderildi (takip no +
tarih) ve teslim edildi işaretleri sıralı yaşam döngüsü kurar.

**Independent Test**: Gönderi oluştur → kalem ekle → gönderildi → teslim; sıra ihlalleri
(boş gönderi, gönderim sonrası kalem, gönderilmeden teslim) red edilir.

**Acceptance Scenarios**:

1. **Given** boş gönderi, **When** gönderildi işaretlenir, **Then** red.
2. **Given** gönderilmiş gönderi, **When** kalem eklenir, **Then** red.
3. **Given** gönderilmemiş gönderi, **When** teslim işaretlenir, **Then** red.

---

### User Story 6 - Depo (Stock) (Priority: P3)

Stokun fiziki konumu: adlı depo kaydı (ileride StockItem-depo bağı için temel).

**Acceptance Scenarios**:

1. **Given** boş ad, **When** depo oluşturulur, **Then** red.

---

### User Story 7 - Zengin indirim modeli (Discount) (Priority: P2)

Yönetici yüzde VEYA sabit-tutar indirim tanımlar: hedef tipi (sipariş toplamı/ara toplam/SKU/kategori/
kargo), üst sınır, tarih penceresi, opsiyonel kupon, kullanım limiti. Çakışmada tek kazanan:
son-başlayan-kazanır seçimi.

**Why this priority**: Mevcut Campaign (tek ürün + oran) pivotun generik modelinde dar kalır; lab
Discount nop damıtımı olarak halefi.

**Independent Test**: İndirim hesabı (yüzde + üst sınır, sabit tutar), kupon doğrulama, kullanım
limiti ve kazanan seçimi saf testlerle doğrulanır.

**Acceptance Scenarios**:

1. **Given** %20 indirim + 50 üst sınır, **When** 1000'e hesaplanır, **Then** 50 (üst sınır keser).
2. **Given** NTimesOnly limit=1 + 1 kullanım, **When** kullanım kaydedilir, **Then** red.
3. **Given** kupon zorunlu indirim, **When** yanlış kod doğrulanır, **Then** false; kod büyük/küçük harf duyarsız.
4. **Given** pencereli + penceresiz iki aktif indirim, **When** kazanan seçilir, **Then** pencereli (son-başlayan) kazanır.

---

### Edge Cases

- Varyant kombinasyonunda aynı boyut iki kez (büyük/küçük harf farklı) → tek sayılır, red (çift boyut).
- Boş kombinasyon ile varyant → red.
- Grouped ürüne fiyat/stok ataması → red (fiyat/stok varyantlarda).
- RecalculateSalableVariantCount yalnız ürünün KENDİ varyantlarını sayar (başka ürünün varyantı sızmaz).
- Penceresiz indirim "en eski başlangıç" kabul edilir — pencereli her zaman onu yener.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Ürün Simple (kendi fiyat/stok) veya Grouped (varyant kabuğu) türüyle doğar; Grouped'ta fiyat/stok/Gtin ataması reddedilir.
- **FR-002**: Varyant; ürüne bağlı Sku + opsiyonel Gtin/fiyat + stok + kombinasyon taşır; satılabilir = fiyat>0 ∧ stok>0. Negatif stok / ≤0 fiyat red.
- **FR-003**: Kombinasyon, ürün tipinin Variant-rollü şemasına kanonikleşir; şema-dışı key, sözlük-dışı değer, çift boyut, boş kombinasyon red.
- **FR-004**: Grouped ürün satılabilirliği denormalize satılabilir-varyant sayacından türetilir; sayaç serbest atanabilir (yalnız Grouped, ≥0) ve gerçek varyant listesinden yeniden hesaplanabilir.
- **FR-005**: Ürün fiziki ölçü (negatif değer red), tekil etiketler (boş red, çift no-op) ve kendine-ilişki-yasaklı ilişkili/çapraz-satış listeleri taşır.
- **FR-006**: Embedding metni varyant seçeneklerini attribute-başına tekilleştirilmiş, deterministik sırayla içerir; fiyat/stok/Gtin/Sku metne girmez.
- **FR-007**: Fiyat listesi: ad zorunlu, strateji (sabit/indirim%/markup%), yüzdede (0,100] aralığı, tarih penceresi (bitiş≥başlangıç), ürün-özel ezme kalemleri, rol hedefleri, IsActiveAt.
- **FR-008**: Vergi kategorisi: ad zorunlu, yeniden adlandırılabilir. Medya kaydı: tip + dosya adı + içerik tipi zorunlu, yalnız metadata+URL (fiziki bit File BC'de). Para birimi: kod zorunlu-büyük harf, kur>0.
- **FR-009**: Ülke: ad zorunlu, ISO kodu büyük harf, il/eyalet child listesi (boş ad red). Depo: ad zorunlu.
- **FR-010**: Gönderi: kalem yalnız gönderimden önce (adet>0), gönderildi boş-gönderi/mükerrer red, teslim yalnız gönderim sonrası. Kargo yöntemi: ad zorunlu.
- **FR-011**: İndirim: yüzde (0,100] VEYA sabit tutar (>0), üst sınırlı hesap, pencere, kupon (duyarsız eşleşme), kullanım limiti (aşım red). Kazanan seçimi: aktifler içinde son-başlayan-kazanır.
- **FR-012**: Tüm yeni aggregate davranışları lab'daki guard'larla birebir; saf domain testleri test-first yazılır (İlke VI) ve lab test setinden uyarlanır.
- **FR-013**: Lab Orders/Customers/Payments modelleri TAŞINMAZ — EC'nin yaşayan BC'leri otorite.

### Key Entities

- **Product (genişler, Catalog)**: Kind (Simple/Grouped), Dimensions?, Tags, RelatedProductIds, CrossSellProductIds, SalableVariantCount; Sku? eklenir.
- **ProductVariant (yeni, Catalog)**: ProductId, Sku, Gtin?, Price?, StockCount, VariantCombination; IsSalable türetilmiş.
- **VariantCombination / Sku / Dimensions (yeni VO'lar, Catalog)**: şema-kanonik boyut-değer çiftleri; stok birimi kodu; fiziki ölçü.
- **PriceList + PriceListItem (yeni, Catalog)**: strateji + pencere + rol hedefi + ürün ezmesi.
- **TaxCategory / MediaAsset / Currency (yeni, Catalog)**: vergi sınıfı; medya metadata; para birimi + kur.
- **Country + StateProvince (yeni, Customer)**: adres referans verisi.
- **ShippingMethod / Shipment + ShipmentItem (yeni, Order)**: kargo yöntemi; gönderi yaşam döngüsü.
- **Warehouse (yeni, Stock)**: fiziki stok konumu.
- **Discount (yeni, Discount)** + **DiscountSelection (saf seçim)**: zengin indirim + son-başlayan-kazanır.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Lab'daki taşınan yapıların TÜM davranış testleri EC'de geçer (uyarlanmış ad/konvansiyonla); mevcut test seti kırılmaz.
- **SC-002**: Tüm çözüm derlenir; Aspire açılışında hiçbir servis crash olmaz (yeni yapılar tüketicisiz, boşla ayakta).
- **SC-003**: Taşınmayan lab yapısı kalmaz: lab'daki her aggregate/VO ya EC'de ya "taşınmaz" listesinde (Orders/Customers/Payments).
- **SC-004**: Varyantlı ürün modeli uçtan uca saf testle gösterilir: Grouped ürün + kanonik kombinasyonlu varyantlar + türetilmiş satılabilirlik.

## Assumptions

- **Dış yüzey yok**: endpoint/MCP/REST bu dilimde açılmaz (JIT — 002/003 dönüş deseni: önce domain, yüzey tüketici doğunca).
- **BC-arası kablo yok**: VariantStockChanged, PriceList-checkout, Shipment-Order bağları sonraki dilimler. Varyant stok yazarı ŞİMDİLİK Catalog.
- **Discount, Campaign'in YANINA gelir** (benim kararım): Campaign + ProductDiscountChanged kablosu DURUR (canlı 003 düzeni kırılmaz); Discount davranış+test olarak girer, Campaign'in emekliliği ayrı spec. Çakışma riski yok — ikisinin de yayıncı süreci henüz yok.
- **Money/MessageItem/ResultDomain** EC Common'daki mevcut tipler kullanılır — lab kopyaları taşınmaz.
- **Lab FacetValue VO'su taşınmaz**: EC Product.Facets sözlük modeli (030) korunur — jsonb arama yolları değişmez.
- **Lab Product.CreateSimple/CreateGrouped ayrımı EC Create'e uyarlanır**: mevcut Create (Gtin zorunlu) Simple sayılır; Grouped için yeni fabrika. Mevcut arama/consumer davranışı değişmez.
