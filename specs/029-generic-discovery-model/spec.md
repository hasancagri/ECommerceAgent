# Feature Specification: Generik Keşif Modeli (PTD bağlama + kanonik varyant + kompoze embedding)

**Feature Branch**: `029-generic-discovery-model`

**Created**: 2026-11-26

**Status**: Draft

**Input**: User description: "Generik keşif modeli — PTD şema bağlama + kanonik varyant (R2 sıfırlama) + kompoze embedding metni. Hedef repo: ~/dev/CatalogDomainLab. Kuzey yıldızı: kullanıcı ASLA seçim yapmaz — yalnız metin/ses ile ürün bulur. Üç katmanlı arama sözleşmesi: LLM böler/genişletir → embedding (recall) → yapısal filtre (precision)."

**Hedef repo**: `~/dev/CatalogDomainLab` (saf domain lab — altyapı yok; ECommerceAgent'a port AYRI iş). Bu spec üç katmanlı arama *sözleşmesini* belgeler; bu dilimde İNŞA edilen yalnız domain-model ayağıdır (şema bağlama, kanonikleştirme, embedding metni). LLM/pgvector/SQL katmanları port dilimlerinde.

## Üç katmanlı arama sözleşmesi *(bağlam — bu dilimde inşa edilmez, model buna hizmet eder)*

1. **LLM böl/genişlet**: sorguyu `{include[], exclude[], anlam-artığı}`na böler; niyet sorgusunu ("hediye") ürün-uzayı terimlerine çevirir; ProductType şeması çıkarım rehberi + kanonikleştirici.
2. **Embedding = recall**: ürün başına TEK kompoze metin, TEK vektör. Anlam taşıyan alanlar girer; fiyat/stok/kimlik GİRMEZ; negasyon embedding'e TAŞINMAZ (tersine teper).
3. **Yapısal filtre = precision**: kanonik varyant değerlerinde kesin eşitlik/NOT; varyant-seviyesi eşleşme ebeveyn ürüne gruplanır. Tükenen varyant: kayıt silinmez; "satışta" şartı varsa elenir, yoksa "tükendi" bayraklı görünür.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Kanonik varyant: kesin sorgu güvenilir eşleşir (Priority: P1)

Müşteri "16GB bilgisayarları getir" der. Sistem 16GB varyantı olan ürün ailelerini eksiksiz listeler — "16 gb"/"16GB"/"16gb" yazım farkı sonucu değiştirmez, çünkü varyant değerleri tip şemasının kapalı sözlüğüne kanonik yazılmıştır.

**Why this priority**: Kesin-attribute sorguları sistemin ekmek kapısı; kanonik olmayan (opak) varyant değerleri filtreyi sessizce deler — keşif vaadinin tamamı buna dayanır.

**Independent Test**: ProductType şeması + Grouped ürün + varyantlar kurulup kombinasyon değerlerinin kanonik forma snap'lendiği, geçersiz/şema-dışı değerin reddedildiği unit testle doğrulanır.

**Acceptance Scenarios**:

1. **Given** COMPUTER tipi (`ram` Variant-rollü, kapalı sözlük {8GB,16GB,32GB}), **When** varyant "16 gb" değeriyle kurulur, **Then** kombinasyonda kanonik "16GB" saklanır.
2. **Given** aynı tip, **When** varyant "48GB" (sözlük-dışı) değeriyle kurulmak istenir, **Then** red (hata kodu ile).
3. **Given** aynı tip, **When** varyant şemada olmayan "hız" attribute'uyla kurulmak istenir, **Then** red.
4. **Given** `ram` için alias "16 GB"→"16GB" tanımlı, **When** alias değeriyle varyant kurulur, **Then** kanonik "16GB" saklanır.

---

### User Story 2 - Ürün tip şemasına bağlanır; facet değerleri snap'lenir (Priority: P1)

Katalog yöneticisi ürünü bir tipe (SHOES/BOOK/LAPTOP…) bağlar; ürünün facet değerleri ("use_case=koşu") tipin şemasına göre doğrulanıp kanonik yazılır. Kullanıcı bu şemayı hiç görmez — şema yalnız arama katmanlarının rehberidir.

**Why this priority**: Şema bağlama kanonikleştirmenin ön şartı; US1 bunun üstüne oturur.

**Independent Test**: Product'ın ProductType'a bağlanması, geçerli facet'in kanonik snap'i, geçersiz facet'in reddi unit testle.

**Acceptance Scenarios**:

1. **Given** SHOES tipi (`use_case` Facet-rollü {Koşu,Günlük,Klasik}), **When** ürün bu tipe bağlanır ve "koşu" facet'i atanır, **Then** kanonik "Koşu" saklanır.
2. **Given** aynı tip, **When** "yüzme" (sözlük-dışı) atanır, **Then** red.
3. **Given** çoklu-değer facet (`connectivity` {WiFi,Bluetooth,Ethernet}), **When** ürüne WiFi + Bluetooth atanır, **Then** iki değer de saklanır; aynı değer ikinci kez atanınca çift satır oluşmaz.

---

### User Story 3 - Kompoze embedding metni: her varyant kelimesi aileyi bulunur kılar (Priority: P2)

Sistem ürün başına tek embedding metni üretir: tip + ad + marka + facet'ler + tüm varyant değerlerinin birleşimi + açıklama. "32GB laptop" veya "kırmızı ayakkabı" sorgusu aileyi bulur çünkü varyant kelimeleri metinde; fiyat/stok/barkod metinde YOKTUR (kesin filtre işi).

**Why this priority**: Recall katmanının girdisi; US1-2'nin kanonik verisi olmadan metin güvenilir üretilemez.

**Independent Test**: `BuildEmbeddingText` çıktısının anlam alanlarını içerdiği, fiyat/stok/kimlik içermediği, varyant değerlerini tekrarsız birleştirdiği unit testle.

**Acceptance Scenarios**:

1. **Given** Grouped laptop (varyantlar 8/16/32GB, Siyah/Gümüş), **When** metin üretilir, **Then** "8GB, 16GB, 32GB" ve "Siyah, Gümüş" birleşik geçer; her varyant için ayrı blok YOK.
2. **Given** fiyatlı/stoklu/barkodlu ürün, **When** metin üretilir, **Then** fiyat, stok adedi ve Gtin/Sku değerleri metinde geçmez.
3. **Given** facet'li Simple ürün, **When** metin üretilir, **Then** tip adı + ürün adı + marka adı + facet değerleri + açıklama metinde geçer.

---

### User Story 4 - Barkod satılabilir birimde: kitap formatları ayrı ISBN (Priority: P2)

Aynı eserin ciltli/karton/e-kitap baskıları tek ürün ailesi altında ayrı varyanttır; her biri KENDİ barkodunu (ISBN/GTIN) taşır. Grouped ürünün kendisi barkod taşımaz; Simple ürün (tek birim) barkodunu kendi üstünde taşır.

**Why this priority**: Kimlik modeli düzeltmesi; yanlış yerde barkod port'ta veri modelini kırar ama keşif akışını US1-3 kadar doğrudan etkilemez.

**Independent Test**: Varyanta Gtin atanabildiği, Grouped ürüne Gtin atamanın reddedildiği, Simple'da Gtin'in korunduğu unit testle.

**Acceptance Scenarios**:

1. **Given** Grouped "Karamazov Kardeşler" + format varyantları, **When** her varyanta kendi ISBN'i atanır, **Then** her varyant kendi Gtin'ini taşır.
2. **Given** Grouped ürün, **When** ürünün kendisine Gtin atanmak istenir, **Then** red.
3. **Given** Simple ürün, **When** Gtin atanır, **Then** ürün üstünde saklanır (mevcut davranış korunur).

---

### User Story 5 - Satılabilir-varyant sayacı dürüst (Priority: P3)

16GB varyantı tükenince ailenin satılabilir-varyant sayacı gerçek varyant durumundan yeniden hesaplanabilir; sayaç serbest atanan bir sayı olmaktan çıkar. Tüm varyantlar tükenirse aile satılamaz görünür; en az biri satılabilirse aile satılabilir kalır.

**Why this priority**: Dürüstlük/iyileştirme — mevcut serbest-set sayaç çalışıyor ama yalan söyleyebilir; gerçek kablo port Faz 2'de.

**Independent Test**: Varyant listesi verilip sayacın satılabilir olanların sayısına eşitlendiği unit testle.

**Acceptance Scenarios**:

1. **Given** 3 varyantlı aile (2 satılabilir, 1 stok=0), **When** sayaç varyantlardan yeniden hesaplanır, **Then** sayaç=2 ve aile satılabilir.
2. **Given** tüm varyantlar stok=0, **When** yeniden hesap, **Then** sayaç=0 ve aile satılamaz.

---

### Edge Cases

- Kapalı sözlüğü BOŞ olan attribute (serbest metin, ör. BOOK `author`): her boş-olmayan değer kabul, trim'lenir; kanonik = trim'li değer.
- Alias zinciri yok: alias doğrudan kanonik değere eşler; alias'ın alias'ı tanımlanamaz.
- Aynı attribute'ta iki kez değer (kombinasyonda `ram` iki kez): mevcut red davranışı korunur.
- Tip şeması sonradan değişirse (değer sözlükten çıkarılırsa) mevcut ürün/varyant verisi: bu dilimde YOK — şema evrimi port işi (lab'da şema kurulum-anında sabit varsayılır).
- Embedding metninde hiç varyant yoksa (Simple): varyant birleşim bölümü atlanır, metin yine üretilir.
- Çoklu-değer facet'te sıra: metin üretiminde deterministik (ekleniş sırası) — hash kararlılığı için.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Ürün bir ProductType'a bağlanabilir MUST; tip şeması ürünün facet ve varyant değerlerinin doğrulama kaynağıdır.
- **FR-002**: Facet değeri atama, tipin Facet-rollü attribute şemasına karşı kanonikleştirilir MUST; sözlük-dışı/şema-dışı değer reddedilir (hata kodu sabitle).
- **FR-003**: Varyant kombinasyonu, tipin Variant-rollü attribute'larına + kapalı değerlerine karşı kanonikleştirilir MUST (R2 opak ref kararı TERSİNE DÖNER); şema-dışı attribute veya sözlük-dışı değer reddedilir.
- **FR-004**: AttributeDefinition alias listesi taşıyabilir MUST; alias değeri kanonik değere snap'lenir ("antrasit"→"Siyah", "16 gb"→"16GB"); eşleşme büyük/küçük harf duyarsız.
- **FR-005**: AttributeDefinition çoklu-değer kabul edebilir MUST (ör. connectivity); çoklu-değer facet ataması idempotent (çift satır yok).
- **FR-006**: Grouped ürün Gtin taşıyamaz MUST NOT; her ProductVariant kendi opsiyonel Gtin'ini taşır; Simple ürün Gtin'i mevcut davranışla korur.
- **FR-007**: Ürün, kompoze embedding metni üretir MUST: tip adı + ürün adı + marka + facet değerleri + varyant değer birleşimi (tekrarsız) + açıklama. Fiyat/stok/Gtin/Sku metne GİRMEZ MUST NOT.
- **FR-008**: Satılabilir-varyant sayacı, verilen varyant kümesinin gerçek satılabilirliğinden yeniden hesaplanabilir MUST; serbest-set yol bu hesapla tutarlı kalır.
- **FR-009**: Mevcut `SpecificationAttribute`/`ProductAttribute` global sözlük aggregate'leri EMEKLİ edilir MUST — şema tek ev ProductType/AttributeDefinition'dır; Product facet referansı ve varyant kombinasyonu artık şemaya bağlıdır. (Çakışma kararı: şema kazanır.)
- **FR-010**: Tüm yeni davranışlar saf domain'dir MUST — altyapı (DB/LLM/vektör) çağrısı yok; test-first (İlke VI).

### Key Entities

- **ProductType** (mevcut): attribute şeması evi. AttributeDefinition listesi; Find/Canonicalize.
- **AttributeDefinition** (mevcut, genişler): + alias listesi, + çoklu-değer bayrağı.
- **Product** (genişler): + ProductTypeId bağlama; facet değerleri şema-doğrulamalı kanonik; `BuildEmbeddingText()`; Grouped'ta Gtin yasağı; sayaç yeniden-hesap yolu.
- **ProductVariant** (genişler): + Gtin (opsiyonel); kombinasyon şema-kanonikleştirmeli kurulur.
- **SpecificationAttribute / ProductAttribute** (emekli): FR-009 ile kaldırılır; testleri de kalkar.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Aynı attribute değerinin üç yazım varyasyonu (büyük/küçük, boşluk, alias) tek kanonik forma iner — doğrulama testlerinde %100.
- **SC-002**: Sözlük-dışı değer/şema-dışı attribute atama girişimlerinin %100'ü açık hata koduyla reddedilir (sessiz kabul yok).
- **SC-003**: Bir ürün ailesinin embedding metni, ailedeki TÜM varyant değerlerini içerir ve HİÇBİR fiyat/stok/kimlik değeri içermez — metin-denetim testlerinde %100.
- **SC-004**: Grouped ailede her satılabilir birim (varyant) kendi barkodunu taşıyabilir; barkod-ebeveyn karışması sıfır.
- **SC-005**: Tüm lab test takımı yeşil kalır; emekli edilen sözlüklerin yerini şema aldıktan sonra kapsam kaybı yok.

## Assumptions

- Lab saf domain kalır; LLM böl/genişlet, embedding üretimi/pgvector ve SQL filtre katmanları bu dilimde İNŞA EDİLMEZ — model onların sözleşmesine hizmet eder (port dilimleri: EC Catalog).
- Şema çakışması kararı: ProductType/AttributeDefinition kazanır; `SpecificationAttribute`/`ProductAttribute` global sözlükleri emekli (FR-009). `SpecificationValueRef`/`AttributeValuePair` VO'ları şema-kanonik değer taşıyacak şekilde evrilir ya da sadeleşir — plan kararı.
- Tip ataması ürün kurulumunda yapılır; tip-değiştirme/şema-evrimi bu dilim dışı.
- Embedding metin formatı EC `EmbeddingText.Build` deseninin (satır-etiketli, boş alan atlanır) generik halidir; SHA256 hash/backfill boru hattı port'ta aynen kullanılır, lab'da üretilmez.
- Tükenen varyant görünürlüğü ("tükendi" bayrağı) arama/yüzey davranışıdır — lab'da yalnız IsSalable durumu modellenir.
