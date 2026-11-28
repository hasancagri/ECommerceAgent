# Catalog — Domain Süreci (EventStorming)

**BC ne yapar (030 — generik keşif modeli):** Her sektörden FİZİKSEL ürünün künyesini tutar
(ad/açıklama/fiyat/marka/facet/kapak) ve değişimi event'le duyurur. Ürün bir **tip şemasına**
(Amazon PTD deseni — `ProductType`/`AttributeDefinition`) bağlanır; keşif ekseni **şema-kanonik
facet'ler** (key→values; kapalı sözlük + takma-ad + çoklu-değer). Kitap-DNA'sı (sayfa/dil/cilt/
taksonomi/WorkKey/Author/Publisher aggregate'leri) 030'da SÖKÜLDÜ — kitap artık BOOK tipinin
facet'leriyle anlatılır. **Ürün-doğuş yolu ŞU AN YOK** (ImportJobs 030'da söküldü; generik
import/oluşturma sonraki dilim) — katalog boş, sistem boşla ayakta.

> Duvar dili: 🟦 komut · 🟧 event (⭐ pivotal) · 🟪 policy · 🟨 aggregate · 🟥 hotspot · 🟩 read-model ·
> ⇨/⇦ BC-arası dikiş. Satır sonu backtick `(…)` = koda köprü. Süreç değişince dosya güncellenir.

## Süreç

1. 🟪 **BOOK tip şeması tohumlanır** (030) — açılışta idempotent: eski BookTaxonomy'nin 98 kapalı      `(BookTypeSeeder,`
   değeri (tür 20 · ton 20 · seviye 9 · konu 49) + tek-hedefli takma-adlar BOOK şemasının              ` BookTypeSeedData)`
   genre/mood/audience/theme facet sözlükleri olur; author/publisher/language serbest-metin facet.
   Şema kullanıcıya GÖSTERİLMEZ — LLM çıkarım rehberi + kanonikleştirici.
2. 🟦 **Ürünü oluştur** → 🟨 **Ürün doğar** — ad/Gtin/fiyat?/açıklama; fiyatsız doğum serbest          `(Product.Create)`
   (katalogda görünür, satılamaz). _(Giriş yüzeyi YOK — generik import/oluşturma sonraki dilim.)_
2b. 🟦 **Tipe bağla + facet ata** (030) — `AssignType` sonra `SetFacetValue(type, key, raw)`:          `(Product.AssignType,`
   değer şemaya KANONİK snap'lenir (takma-ad eşle; sözlük-dışı RED, sessiz kabul yok);                 ` Product.SetFacetValue)`
   çoklu-değer facet kümeye eklenir (dup no-op), tek-değer son-kazanır. Eski SetEnrichment'ın halefi.
2c. 🟪 **Satışa-uygunluk türetilir (030/031)** — Simple: fiyat>0 ∧ stok>0; Grouped: ≥1 satılabilir     `(Product.IsSalable,`
   varyant. Fiyat sonradan atanır/serbest değişir (>0 guard); generik popülerlik dış-kaynak             ` Product.SetPrice,`
   anlık görüntüsü, karara etkisiz.                                                                     ` Product.SetPopularity)`
2d. 🟦 **Varyant tanımla** (031) → 🟨 **Varyant doğar** — Grouped ürünün satılabilir birimi: kendi      `(ProductVariant.Create,`
   Sku/Gtin/fiyat/stok + şemanın Variant-rollü eksenine KANONİK kombinasyon ("16 gb"→"16GB";            ` VariantCombination.Create)`
   şema-dışı/sözlük-dışı RED). Grouped kabuk fiyat/stok/Gtin TAŞIMAZ — barkod varyantta (kitapta
   her format ayrı ISBN). Sayaç serbest-set ya da gerçek varyantlardan yeniden hesap; stok yazarı        `(Product.RecalculateSalableVariantCount)`
   ŞİMDİLİK Catalog (VariantStockChanged kablosu sonraki dilim). _(Giriş yüzeyi YOK — import dilimi.)_
3. 🟧 **Adet değişti** ⇦ Stock — StockChanged tüketilir, adet KOPYASI güncellenir (otorite Stock,      `(StockConsumers,`
   tek yazar; mutlak değer → idempotent). DLQ deseni (retry → error-queue).                             ` Product.SetStockCount)`
3b. 🟧 **Etkin indirim değişti** ⇦ Discount — oran kopyası güncellenir/temizlenir (liste fiyatı        `(DiscountConsumers,`
   EZİLMEZ); IsSalable'a girmez. DLQ aynı.                                                              ` Product.SetDiscountRate)`
3c. 🟧 **Kapak alındı** ⇦ File — `CoverIngested(isbn,url)` tüketilir, Gtin'le ürün bulunur, kapak      `(FileConsumers,`
   dolar (idempotent). _(ProductAdded yayıncısı import'la gitti — zincir ürün-doğuş dilimiyle akar.)_   ` Product.SetImage)`
4. 🟧⭐ **Ürün değişti** — kanonik fat event; `IsDeleted` hep `false`. Tüketicisi ŞU AN yok.           `(ProductChangedEvent)`
5. 🟩 **Birleşik arama (018→030 generik)** — ParadeDB BM25 TEK lexical motor; anonim keşif:            `(ProductSearchQueries.SearchAsync,`
   metin → `@@@` (Ad/Açıklama + TÜM Facet-rollü key'lerin değerleri — "mizahi" mood değerine            ` SearchPredicateBuilder,`
   metinden ulaşır); **facet filtreleri `@@@` DIŞI jsonb** (`data->'Facets'->'<key>'->'$values'`         ` SchemaFacetValidation,`
   `?|` — 021 token-çarpışma dersi); yazar/yayınevi parametreleri facet METNİNE çevrilir (ad→id          ` ProductEndpointExtension)`
   çözümü aggregate'lerle öldü); exclude-yayınevi negatif jsonb; kategori üyeliği `CategoryIds ?|`.
   Sözlük-dışı facet isteği ŞEMAYA karşı doğrulanır → 400. REST `/products/search` + MCP
   `search_books` AYNI yol; tool imzaları korunur (kitap-özel paramlar no-op).
5b. 🟧 **Kullanıcı aradı** ⇨ Personalization — login+dolu sorguda `UserSearched` (fanout);             `(SearchBooks.Tool,`
   ayrık + hata-yutar; anonim yayınlamaz.                                                               ` SemanticSearch.Tool)`

## Embedding omurgası (025 → 030 generik — as-built)

E1. 🟦 **Şema kur** — `vector` eklenti + `product_embedding` (1536) + HNSW; idempotent.                `(ProductSearchSchemaInitializer)`
E2. 🟦 **Embed metni** — SAF generik kompozisyon: Tip adı + Ad + facet'ler (key=value) + Açıklama;     `(EmbeddingText.Build,`
   fiyat/stok/Gtin GİRMEZ (değişken ya da kesin-filtre işi). SHA256 hash değişim-algılama.             ` Product.BuildEmbeddingText)`
E3. 🟦⭐ **Eksikleri doldur** — worker tick: embedding'i olmayan ürün → batch OpenAI embed → upsert;   `(EmbeddingBackfillWorker)`
   resumable; yeni ürün sonraki tick'te kendiliğinden (ayrı consumer yok).
S1. 🟦 **Semantik ara** ⇦ ScoutAgent — betimleyici sorgu embed → kNN + eşik + yapısal pre-filter       `(SemanticSearch.Tool,`
   (stok/indirim/fiyat; sayfa filtresi 030'da düştü). Lexical'le KARIŞMAZ (rol-ayrımı).                 ` SemanticSearchQueries)`
S2. 🟦 **Benzer bul** ⇦ ScoutAgent — çapa vektörüne kNN; 030: kitap-özel hard filtreler                `(SimilarBooks.Tool,`
   (WorkKey baskı-dışlama/seviye/dil) DÜŞTÜ — tek-SKU'da baskılar ayrı ürün (tekilleştirme Faz 2        ` SimilarBooksQueries)`
   varyantla); dışlanan yalnız çapanın kendisi; stok-önce→yakınlık→popülerlik sürer.
S3. 🟦 **Kişisel öneri** ⇦ ScoutAgent feed — taste vektörüne kNN + satılabilir + çeşitlilik;           `(RecommendBooks.Tool,`
   030: WorkKey tekilleştirme ürün-tekilliğine indi. Taste boş → küratörlü (popülerlik).                ` RecommendQueries)`

🟥 Hotspot (closed: 030): facet depolama = Product belgesi İÇİNDE key→values sözlüğü (eski Moods
   jsonb yolunun birebir generiği — ayrı tablo/join yok); kanonikleştirme = kurulum anında tip-
   parametreli (domain-service değil); Author/Publisher = BOOK'un serbest-metin facet'i (aggregate
   ölümü kullanıcı kararı); Newest sıralaması CreatedTime'a (PublishedOn öldü).

## Domain kuralları (süreci yöneten değişmezler)

- **Gtin = kimlik.** Ürün Gtin'iyle doğar/bulunur (unique-index); ISBN-anlamı yok (generik barkod).
- **Keşif ekseni = şema-kanonik facet (030).** Değerler tipin `AttributeDefinition` sözlüğünden;
  yazma anında kanonikleşir (`SetFacetValue` — takma-ad eşle, sözlük-dışı RED), okuma anında facet.
  Serbest string üretimi imkansız (şema kapalı); serbest-METİN facet'ler (author) trim'li geçer.
- **Fiyat opsiyonel, atanırsa >0 (001).** Fiyatsız doğum serbest; "fiyatsız"a dönüş yolu yok.
- **Satışa-uygunluk TEK tanım (030).** Satılabilir = fiyat>0 ∧ stok>0 `(Product.IsSalable)`; kural kopyalanmaz.
- **Ürün var = keşfedilebilir (091).** Taslak/yayın/gizleme yok; görünür ≠ satın alınabilir.
- **Silme yok (016).** `ProductChangedEvent.IsDeleted` hep `false`.
- **Kategori = iç/LLM etiketi (030).** Ağaç (`ParentCategoryId`, self-parent red) var ama kullanıcı
  gezinme yüzeyi AÇILMAZ (kuzey yıldızı: kullanıcı seçmez — yalnız metin/ses).
- **Dış dünyaya yol = event.** `ProductChangedEvent` (değişim) + `ProductAdded` (doğum — yayıncısı
  şu an yok; kontrat durur, ürün-doğuş dilimiyle geri akar).
- **Varyant kombinasyonu şema-kanonik (031).** Key tipin Variant-rollü attribute'u olmalı; değer
  sözlük/alias'tan snap'lenir — "aynı varyantın iki yazımı" filtreyi delemez `(VariantCombination.Create)`.
- **Ticari altyapı uykuda (031).** PriceList/TaxCategory/MediaAsset/Currency aggregate'leri domain
  katmanında durur — yayıncı/yüzey/tüketici YOK; checkout-fiyat kablosu kendi dilimiyle gelir.

## Sınır (bu BC'nin dokunmadığı)

Arama Catalog içi — başka BC'ye senkron çağrı yapmaz. Generik import (Faz 4), reco/zevk-vektörü
üretimi (Personalization), sipariş/ödeme/Simple-stok yazarlığı yok (varyant stoğu İSTİSNA — geçici
Catalog-yazarı, Stock kablosu sonraki dilim).
