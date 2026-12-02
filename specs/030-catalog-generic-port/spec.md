# Feature Specification: EC Catalog Generikleştirme (Faz 1 Port)

**Feature Branch**: `030-catalog-generic-port`

**Created**: 2026-11-26

**Status**: Draft

**Input**: User description: "EC Catalog generikleştirme — Faz 1 port (CatalogDomainLab modeli ECommerceAgent'a). BC-içi, tek-SKU; Authors+Publishers silinir, Brand+ProductType(PTD) girer, BookTaxonomy→BOOK şeması, Category ağaç, arama korunur, re-import+re-embed."

**Kaynak model**: `~/dev/CatalogDomainLab` (029 keşif modeli + tartışma rafineleri; `specs/029-generic-discovery-model` emsal). **Kapsam**: YALNIZ Catalog BC içi, tek-SKU. Varyant/Grouped, PriceList, çok-BC değişiklikleri Faz 2+. Stock/Basket/Order/Library kontratları ve dış yüzeyler AYNEN (sıfır BC-dışı değişiklik).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Generik ürün modeli: kitap-DNA'sı koparılır (Priority: P1)

Katalog, her sektörden fiziksel ürünü taşıyabilir hale gelir. Ürün çekirdeği sektör-bağımsızdır (ad, açıklama, fiyat, stok-kopyası, marka, popülerlik); kitaba özgü tüm alanlar üründen çıkar. Kitaba özgü bilgi artık tip şemasının facet değerlerinde yaşar.

**Why this priority**: Pivotun varlık sebebi; diğer her şey bunun üstüne oturur.

**Independent Test**: Product aggregate'inin kitap-alanı taşımadığı, generik alanlarla kurulduğu, IsSalable'ın yazar-bacağısız hesaplandığı unit testlerle; build'de kitap-alanı referansı kalmadığı derlemeyle.

**Acceptance Scenarios**:

1. **Given** generik Product, **When** aggregate incelenir, **Then** PageCount/PublishedOn/Language/Binding/WorkKey/okuma-sayaçları/Genre/Moods/AudienceLevel/Themes/EnrichmentConfidence alanları YOKTUR; Rating/RatingCount/PurchaseCount DURUR.
2. **Given** fiyatlı+stoklu ürün (yazarsız — kavram kalktı), **When** IsSalable okunur, **Then** true (fiyat>0 ∧ stok>0).
3. **Given** Authors/Publishers aggregate'leri, **When** çözüm derlenir, **Then** ikisi de ve tüm referansları silinmiştir; Brand aggregate'i vardır.

---

### User Story 2 - BOOK tip şeması: taksonomi devri + kanonikleştirme (Priority: P1)

ProductType (PTD) aggregate'i katalogda yaşar. BOOK tipi tohumlanır: eski BookTaxonomy'nin 98-değerli kapalı sözlükleri (tür/ton/seviye/konu) BOOK şemasının facet sözlükleri olur; yazar/yayınevi serbest-metin facet'tir. Ürüne facet atama şemaya kanonik snap'lenir (takma-ad eşle, geçersiz red) — eski SetEnrichment kanonikleştirmesi şemaya devrolur.

**Why this priority**: Keşif ekseni (tür/ton/konu) kaybolmadan generikleşmenin tek yolu; arama/ScoutAgent buna dayanır.

**Independent Test**: BOOK tohum şemasının eski sözlük değerlerini birebir taşıdığı; SetFacetValue'nun alias/kanonik/red davranışı; saf unit testler.

**Acceptance Scenarios**:

1. **Given** BOOK tipi tohumlanmış, **When** şema okunur, **Then** genre/mood/audience/theme facet'leri eski BookTaxonomy değerleriyle kapalı-sözlüklü; author/publisher serbest-metin facet.
2. **Given** BOOK'a bağlı ürün, **When** "hüzünlü" ham değeriyle mood atanır, **Then** kanonik sözlük değeri saklanır; sözlük-dışı değer reddedilir (hata koduyla).
3. **Given** eski taksonomi takma-adları, **When** alias ile atama yapılır, **Then** kanonik değere snap'lenir.

---

### User Story 3 - Arama ve ScoutAgent kesintisiz (Priority: P1)

Kullanıcı (ve Kâşif agent'ı) aramayı aynen kullanmaya devam eder: metin araması (BM25) + anlam araması (embedding) + facet filtreleri çalışır. Facet filtreleri artık generik facet değerlerinden beslenir; sözlük-dışı facet isteği şema-temelli doğrulamayla reddedilir. `search_books`/`similar_books` tool'ları BOOK facet'leriyle çalışır kalır.

**Why this priority**: Çalışan keşif deneyimi pivotta kaybolmamalı — "sistem bozulmadı" kanıtı.

**Independent Test**: Arama sorgu birimlerinin generik facet alanlarıyla derlendiği unit testler; uçtan-uca canlı doğrulama ürün-doğuş dilimi sonrası (katalog bu dilimde boş).

**Acceptance Scenarios**:

1. **Given** generik facet'li arama yolu, **When** çözüm derlenir + arama birim testleri koşar, **Then** metin/filtre/sort yolları generik FacetValue üstünden çalışır (taksonomi kolonu referansı sıfır).
2. **Given** sözlük-dışı facet değeri ile arama isteği, **When** istek işlenir, **Then** şema-temelli doğrulama 400 ile reddeder.
3. **Given** `search_books`/`similar_books` tool'ları, **When** çözüm derlenir, **Then** BOOK facet'leriyle çalışır imzalar korunur (WorkKey-tekilleştirme kalkar).

---

### User Story 4 - Kompoze embedding metni (Priority: P2)

Her ürünün embedding metni generik kompozisyonla üretilir (tip + ad + marka + facet'ler + açıklama; fiyat/stok/kimlik girmez). Backfill worker + hash mekanizması generik metne bağlanır. (Re-embed/canlı doğrulama ürün-doğuş yolu gelince — bu dilimde katalog boş, bilinçli.)

**Why this priority**: Keşif motorunun yakıtı; US1-2 oturduktan sonra anlamlı.

**Independent Test**: Metin üretiminin saf unit testleri (girer/girmez listesi) + worker'ın generik metni kullandığının derleme/birim kanıtı.

**Acceptance Scenarios**:

1. **Given** BOOK ürünü, **When** embedding metni üretilir, **Then** tip adı + ürün adı + facet değerleri (yazar/tür/ton/konu) + açıklama satır-etiketli yer alır; fiyat/stok/ISBN geçmez.

---

### User Story 5 - Kategori ağacı geri (Priority: P3)

Kategori tek-leaf modelinden ağaca döner: ebeveyn-çocuk ilişkisi (kök=ebeveynsiz), kendine-ebeveyn reddedilir. Ağaç yalnız iç/LLM etiketi — kullanıcı gezinme yüzeyi AÇILMAZ (kuzey yıldızı: seçim yok).

**Why this priority**: Model hazırlığı; keşif akışını hemen etkilemez.

**Independent Test**: Category aggregate'inin ebeveyn atama/self-guard davranışı saf unit testlerle.

**Acceptance Scenarios**:

1. **Given** iki kategori, **When** biri diğerine ebeveyn atanır, **Then** ilişki kurulur; kendine-ebeveyn Error.

---

### Edge Cases

- Fiyatsız ürün doğumu: korunur (katalogda görünür, satılamaz) — 001 davranışı generikte sürer.
- Import satırında taksonomi değeri sözlük-dışı: facet düşer/reddedilir, ürün yine de doğar (eski "karşılıksız düş" davranışı şemaya devrolur).
- Tip atanmamış ürün: facet atanamaz (Error); arama metin/embedding yoluyla yine bulur.
- Eski veriyle uyum: YOK — lokal DB boş (Docker reset), temiz şema; migration yazılmaz. Prod ayrı, bu dilimde dokunulmaz.
- `WorkKey` kalkınca `similar_books` tekilleştirmesi: baskı-tekilleştirme Faz 1'de düşer (tek-SKU dünyada baskılar ayrı ürün); Faz 2 varyantla geri gelir.
- Kapak zinciri (`CoverIngested`→ImageUrl) ve `StockChanged`/`ProductDiscountChanged` tüketicileri: ProductId-temelli, kontratlar DURUR; import silindiğinden `ProductAdded` yayıncısı bu dilimde akmaz (tüketiciler boşta bekler, kırılmaz).
- Ürün-doğuş yolu YOK (bilinçli): katalog boş; generik import/oluşturma sonraki dilim.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Product kitap-alanlarından arınır MUST (PageCount/PublishedOn/Language/Binding/WorkKey/okuma-sayaçları/taksonomi alanları silinir — kopar, gevşetme değil); Rating/RatingCount/PurchaseCount generik popülerlik olarak kalır.
- **FR-002**: Authors + Publishers aggregate'leri ve tüm yüzey/sorgu referansları silinir MUST; Brand aggregate'i (lab modeli) girer; Product.BrandId taşır.
- **FR-003**: ProductType (PTD) aggregate'i girer MUST: AttributeDefinition (rol + kapalı sözlük + alias + çoklu-değer + Canonicalize). BOOK tipi idempotent tohumlanır: BookTaxonomy sözlükleri genre/mood/audience/theme facet'lerine, yazar/yayınevi serbest-metin facet'e devrolur.
- **FR-004**: Product.AssignType + SetFacetValue (şema-kanonik FacetValue listesi) girer MUST; kanonikleşemeyen değer reddedilir (hata kodu sabit); SetEnrichment ve BookTaxonomy statik sözlüğü emekli edilir.
- **FR-005**: Embedding metni generik kompozisyonla üretilir MUST (tip/ad/marka/facet/açıklama; fiyat/stok/kimlik GİRMEZ); mevcut backfill worker + hash-atlama mekanizması korunur.
- **FR-006**: IsSalable = fiyat>0 ∧ stok>0 MUST (yazar-bacağı düşer); fiyatsız doğum + SetPrice davranışı korunur.
- **FR-007**: Category ağaç modeline döner MUST (ParentCategoryId, self-parent red); kullanıcıya gezinme yüzeyi AÇILMAZ.
- **FR-008**: Arama (BM25 metin+sort+browse + pgvector anlam + facet filtre) çalışır kalır MUST; facet filtreleri generik FacetValue'dan beslenir; şema-temelli facet doğrulaması sözlük-dışını reddeder (eski TaxonomyFacetValidator emekli).
- **FR-009**: ScoutAgent `search_books`/`similar_books` MCP tool'ları çalışır kalır MUST; `similar_books` benzerliği facet (konu+ton) üstünden sürer; WorkKey-tekilleştirme Faz 1'de kalkar.
- **FR-010**: ImportJobs SİLİNİR MUST (kullanıcı kararı): aggregate + import REST uçları + ImportJobWorker + Excel eşleme + gateway admin-import rotası kaldırılır. Ürün-doğuş yolu bu dilimde YOK (bilinçli); generik import/oluşturma sonraki dilim. Kapak zinciri kontratları (ProductAdded/CoverIngested) durur — yayıncı yolu sonraki dilimle geri akar.
- **FR-011**: BC-dışı sıfır değişiklik MUST: yayınlanan/tüketilen kontratlar (ProductAdded/StockChanged/ProductDiscountChanged/CoverIngested/UserSearched) ve gateway rotaları aynen; Stock/Basket/Order/Library/File/Personalization'a dokunulmaz.
- **FR-012**: Saf domain davranışları test-first MUST (İlke VI); Marten/arama SQL yolları Aspire canlı doğrulama.

### Key Entities

- **Product** (evrilir): generik çekirdek + ProductTypeId + FacetValue listesi + BuildEmbeddingText; kitap-DNA gider.
- **ProductType / AttributeDefinition** (yeni): tip şeması; BOOK tohumu.
- **Brand** (yeni): Publisher'ın yerine generik marka; Author ölür.
- **Category** (evrilir): ağaç.
- **Silinen**: Author, Publisher, **ImportJob (+worker+uçlar+Excel eşleme)**, BookTaxonomy (statik sözlük), WorkKeyNormalizer, TaxonomyFacetValidator, SetEnrichment.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Build + tüm unit testler yeşil; Product/çözümde kitap-alanı, Author/Publisher, BookTaxonomy ve ImportJobs referansı sıfır.
- **SC-002**: BOOK tip şeması tohumlu doğar; eski 98 taksonomi değerinin %100'ü BOOK facet sözlüklerinde birebir bulunur.
- **SC-003**: Facet doğrulama: sözlük-dışı değerli istekler %100 açık hata ile reddedilir (sessiz kabul yok).
- **SC-004**: BC-dışı kontrat kırılması sıfır: Stock/Discount/File/Personalization tüketicileri ve checkout akışı değişiklik gerektirmez (derleme + kontrat dosyaları değişmemiş).
- **SC-005**: Aspire tüm sistem ayağa kalkar (boş katalogla); hiçbir servis crash'lemez. Canlı arama/ScoutAgent uçtan-uca doğrulaması ürün-doğuş dilimine devredilir (bilinçli).

## Assumptions

- Lokal veri taban çizgisi: Docker reset yapıldı, DB boş — migration/geri-uyum YOK; temiz şema. Prod bu dilimde güncellenmez (deploy ayrı karar).
- BOOK tohum sözlüğü = mevcut `BookTaxonomy` değerleri birebir (yeni değer icat edilmez); tohumlama idempotent (her açılışta kontrol, varsa dokunmaz).
- `author` çok-yazar: BOOK şemasında çoklu-değer serbest-metin facet (eski AuthorIds listesi davranışsal karşılığı).
- Üç-katman arama sözleşmesinin LLM-bölme katmanı (include/exclude çıkarımı) BU dilimde değişmez — ScoutAgent mevcut extract akışıyla sürer; şema-rehberli çıkarım ayrı dilim.
- `Dimensions` (ağırlık/ölçü) Faz 1'de Product'a eklenmez (kargo hesabı yok; lab'da hazır, ihtiyaçta gelir).
- Yüklenmiş eski Excel dosyaları/iş kayıtları: DB zaten boş; dosya-sistemi artığı varsa dokunulmaz (temizlik gerekmiyor).
