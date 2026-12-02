# Generik Ürün Import Dilimi — Tasarım

**Tarih:** 2026-12-02 · **Durum:** Taslak (onay bekliyor)
**Veri:** `~/Desktop/ECommerce Notları/Trendyol_Katalog_v2.xlsx` — 63.805 ürün, 7 sektör, 30 kolon
(Trendyol 41.077 + Kitapyurdu 22.728; kitaplar gerçek ISBN'li, Trendyol Gtin sentetik `TY-{ContentId}`)

## Niyet ve neden

030'da ürün-doğuş yolu bilinçli söküldü — katalog boş. Kullanıcının hedefi: **tüm ürünlere yalnız
metinle erişim** (birincil yol embedding + pgvector kNN; BM25 ekran araması/filtre için durur).
Bu dilim doğuş yolunu generik kurar: 7 sektörlük ProductType şemaları + ürün + varyant + stok +
kapak zinciri + embedding backfill'in beslenmesi.

## Hedefler

1. 7 sektör için ProductType şemaları (facet sözlükleri LLM-üretimli, offline, insan-onaylı artefakt)
2. 63.8k ürün kataloğa doğar: Simple/Grouped ayrımı, şema-kanonik facet'ler, varyantlar (031 bacağı)
3. Stok seed (IsSalable yaşasın), kapak zinciri akar, embedding backfill otomatik devralır
4. Import idempotent — ikinci koşu duplike üretmez

## Non-goal / Anti-goal

- **Non-goal:** REST admin import yüzeyi (worker config-gated, tek kullanıcı); indirim ithali
  (OrijinalFiyat farkı → Campaign, ayrı dilim); update/re-sync semantiği (yalnız insert-skip);
  kategori ağacı import'u (KategoriAğacı verisi durur, gezinme yüzeyi yokken ağaç kurmak erken —
  benim kararım); Country/Warehouse/PriceList uykudaki aggregate'lerin kablolanması.
- **Anti-goal:** Her import koşusunda LLM çağrısı (sözlük deterministik artefakt, koşuda LLM YOK);
  kitap-özel kod geri getirmek (BookTaxonomy sınıfı öldü, 030); sözlük-dışı değerin ürünü düşürmesi.

## Kısıtlar

- Anayasa: İlke II (davranış aggregate'te), İlke VI (saf domain test-first), İlke VII (FLOW.md)
- Mevcut model değişmeden kullanılır: `Product.AssignType`/`SetFacetValue` (sözlük-dışı RED),
  `ProductKind` Simple/Grouped, `ProductVariant`, `AttributeDefinition` (rol + kapalı sözlük +
  alias + `Canonicalize`)
- Kontratlar additive: `ProductAdded`'a alan eklenirse default'lu
- Wolverine keşif tuzağı: `*Handler/*Consumer` son-eki yoksa `IncludeType` kaydı şart

## Yaklaşımlar (değerlendirilen)

**Facet şemaları:** (1) LLM sözlük üretsin — offline, artefakt commit'li ✅ SEÇİLDİ;
(2) elle minimal şema — hızlı ama facet araması zayıf; (3) faz-1 facet'siz — embedding metni
zayıflar. Kullanıcı 1'i seçti; "farklı isim" riski alias + Canonicalize + tek-seferlik-artefakt
ile kapatıldı.

**Mekanizma:** (a) config-gated hosted worker (R2 backfill deseni) ✅ SEÇİLDİ; (b) eski 004 REST
upload + dry-run/onay — admin ekranı yok, tek seferlik yüke ağır. Kullanıcı onayladı.

**Varyant:** (a) 031 bacağı kullan (Grouped + ProductVariant) ✅ SEÇİLDİ; (b) hepsi Simple —
modeli boşa yazılmış bırakır, veri hazırken israf. Kullanıcı onayladı.

## Tasarım

### Faz A — Sözlük üretimi (offline, repo-DIŞI script; enrich_books.py emsali)

1. Script v2 xlsx'i tarar: sektör × Özellikler key → değer frekans dağılımı.
2. LLM (OpenAI) sektör başına şema önerir: her key için kanonik ad, rol (Variant/Facet/Descriptive),
   kapalı-mı-serbest-mi, kapalıysa kanonik değerler + alias grupları (case/yazım varyantları).
3. Kardinalite kuralı: yüksek-kardinaliteli key'ler (Yazar, Çevirmen, Marka benzeri) SERBEST facet —
   sözlüğe zorlanmaz (eski BOOK emsali: author/publisher serbest).
4. Çıktı: `product-type-schemas.json` — insan gözden geçirir, repo'ya commit (Catalog.Api seed verisi).
   Deterministik: import LLM görmez.
5. **Yürütme bu dilimin İÇİNDE:** script'i builder (Claude) koşar (OpenAI key + Desktop xlsx),
   taslak JSON'u kullanıcı ONAYLAR — onay kapısı geçilmeden Faz B/C canlı doğrulanamaz.

### Faz B — ProductTypeSeeder (generik; ölen BookTypeSeeder'ın halefi)

- Açılışta `product-type-schemas.json`'dan 7 tipi idempotent tohumlar (varsa dokunmaz).
- JSON şema biçimi `AttributeDefinition` alanlarına birebir map'lenir.

### Faz C — ImportWorker (Catalog.Api, config-gated hosted service)

- Options: dosya yolu + enabled bayrağı; kapalıysa hiç koşmaz (R2 backfill deseni).
- Satır akışı: xlsx satır → `ImportRow` (saf map) → karar:
  - Gtin boş (503 KY satırı) → sentetik `KY-{sha256(Ad|Marka) kısa}` üret (yeniden-koşuda aynı —
    idempotensi korur).
  - Gtin katalogda VAR → satırı atla (insert-only).
  - `VaryantSayısı>1` → Grouped Product + N × `ProductVariant` (kombinasyon ör. `Beden=S`,
    varyant fiyatı, varyant stok ✓/✗, satıcı SKU). Model gereği Grouped Gtin NULL doğar
    (`CreateGrouped` zorlar, `SetGtin` Grouped'u reddeder — model DEĞİŞMEZ); Trendyol Gtin değeri
    **`Product.Sku`'ya** yazılır. Grouped idempotensi: Sku ile yokla (Simple: Gtin ile).
    `ProductAdded.Barcode` = TY-değeri (kapak anahtarı yaşar); Catalog `FileConsumers` eşlemesi
    `Gtin == Isbn` YA DA `Sku == Isbn` olacak şekilde genişler (tek küçük kod değişikliği).
  - Varyant şema-uyumsuzluğu: `VariantCombination` kanonikleşemezse O VARYANT düşer + sayaç;
    bir satırın TÜM varyantları düşerse ürün **Simple'a geri çekilir** (satır fiyat/stokuyla) +
    sayaç — Grouped-0-varyant kalıcı-satılamaz üretmek yasak (IsSalable=SalableVariantCount>0).
  - Değilse Simple Product.
- Facet yazımı: değer → `Canonicalize` → alias → kanonik → `SetFacetValue`. Eşleşmeyen değer:
  facet atlanır + sayaç (koşu sonu özet log: key başına eşleşmeyen top-N). Ürün DÜŞMEZ.
- Tip ataması: Sektör → ProductType (`kitap`→BOOK benzeri 7 eşleme, sabit tablo).
- Event: `ProductAdded(..., CoverSourceUrl=GörselUrl, InitialStock)` — `InitialStock` additive
  alan (int?, default null; null → mevcut `InStock`-bayrak davranışı korunur, non-null KAZANIR):
  KY satırında gerçek StokMiktarı; Trendyol Simple `Stokta=Evet` → rastgele 30-50 (import anında
  hesaplanır, event'e açık sayı gider — 010 deseni); `Hayır` → 0. **Grouped satır → 0** (ürün-düzeyi
  StockItem Grouped için anlamsız — satılabilirlik varyanttan türür; hayalet stok açılmaz).
- Varyant stoku Catalog yazar (031 as-built): `✓` → rastgele 30-50, `✗` → 0.
- **Marka:** serbest facet `marka` (7 tipte ortak; arama facet-metin eşleşmesi + embedding metni
  beslenir). `Brand` aggregate BU DİLİMDE kablolanmaz (tüketicisi yok) — benim kararım.
- Performans: Marten batch session (ör. 500'lük partiler), tek-tek SaveChanges değil.

### Yan etkiler (mevcut kablolar, değişiklik az)

- **Stock BC:** `ProductAdded` tüketicisi `InitialStock`'u `StockItem.SetQuantity`'ye yazar →
  `StockChanged` fanout → Catalog `StockCount` kopyası → `IsSalable` canlanır.
  (Null gelirse eski davranış korunur.)
- **File BC:** değişiklik yok — `CoverSourceUrl` doluysa indirir (KY 22k R2'de zaten var, atlanır;
  Trendyol ~41k yeni, ~4GB, damla damla).
- **Embedding backfill (025 worker):** değişiklik yok — embedding'siz ürünü bulur, koşar.
  63.8k × OpenAI embedding maliyet notu: küçük ama sıfır değil.

### Test (İlke VI — saf domain test-first)

- `Varyantlar` parser'ı (`S✓[sku]@1599.99; …` → kombinasyon/stok/fiyat/SKU)
- Satır → ImportRow map'i (boş hücre/kayık kolon toleransı)
- Sentetik Gtin üretimi (determinizm)
- Canonicalize + alias çözümü
- Seeder/worker/Marten yolu test edilmez — Aspire'da canlı doğrulama.

## Builder'a kalanlar

- JSON şema dosyasının tam biçimi (AttributeDefinition map'i belli, alan adları builder'ın)
- Worker'ın partileme/ilerleme-log ayrıntısı
- `Varyantlar` parser'ının kenar durumları (eksik fiyat, bozuk ayraç → satır-içi facet atla, say)
- Sektör→ProductType ad eşleme tablosunun adları (`BOOK`, `APPAREL`… serbest)

## Kararlar özeti (kullanıcı)

- Yol 1: sözlükleri LLM üretir, tek-seferlik offline, artefakt commit — ONAY
- Worker mekanizması, 031 varyant bacağı, stok seed, kapak zinciri açık, indirim ertelendi,
  sentetik Gtin — "itiraz yok"
- BM25 kalır; birincil erişim hedefi embedding+kNN — kullanıcı kararı
