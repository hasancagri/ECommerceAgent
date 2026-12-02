# Feature Specification: Generik Ürün Import

**Feature Branch**: `032-generic-product-import`

**Created**: 2026-12-02

**Status**: Draft

**Input**: Trendyol_Katalog_v2.xlsx (63.805 ürün, 7 sektör) kataloğa ürün-doğuş yolu. Tasarım belgesi
ONAYLI: `docs/superpowers/specs/2026-12-02-generic-import-design.md` (yaklaşım kararları orada).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Tip şemaları doğar (Priority: P1)

Operatör (tek kullanıcı) offline sözlük damıtmasını onaylar; sistem açılışta 7 sektörün tip
şemasını (kanonik facet sözlükleri + takma-adlar) idempotent tohumlar.

**Why this priority**: Facet'li ürün doğumu şemasız imkansız (`SetFacetValue` sözlük-dışı RED) —
her şeyin ön koşulu.

**Independent Test**: Onaylı artefakt repo'da + sistem açılır → 7 ProductType şemalı; ikinci açılış
değişiklik üretmez.

**Acceptance Scenarios**:

1. **Given** insan-onaylı şema artefaktı, **When** sistem açılır, **Then** 7 tip tanımlı; kapalı
   sözlük değerleri + alias'lar sorgulanabilir; yüksek-kardinalite key'ler serbest facet.
2. **Given** tohum tamam, **When** sistem yeniden açılır, **Then** mükerrer tip/attribute oluşmaz.

---

### User Story 2 - Ürünler metinle erişilebilir doğar (Priority: P2)

Operatör import'u config'le açıp sistemi başlatır; dosyadaki tek-varyantlı ürünler tip-atanmış,
facet'li, markalı Simple ürün olarak doğar; arama (BM25 + embedding backfill sonrası kNN) hepsine
metinden ulaşır.

**Why this priority**: Kullanıcının asıl hedefi — "sadece metinle tüm ürünlere erişim".

**Independent Test**: Import koşar → katalog sayısı dosyayla tutarlı; ad/yazar/marka/facet
metniyle arama sonuç döner; ikinci koşu duplike üretmez.

**Acceptance Scenarios**:

1. **Given** boş katalog + şemalar, **When** import koşar, **Then** tek-varyantlı satırlar Simple
   ürün olur: ad/Gtin/fiyat/açıklama + tip + kanonik facet'ler + marka (serbest facet).
2. **Given** facet değeri sözlükte eşleşmiyor, **When** satır işlenir, **Then** o facet atlanır ve
   sayılır (koşu-sonu özet); ürün DÜŞMEZ.
3. **Given** Gtin'i boş satır, **When** işlenir, **Then** deterministik sentetik kimlikle doğar
   (yeniden-koşuda aynı kimlik).
4. **Given** import tamamlandı, **When** aynı dosyayla yeniden koşar, **Then** mevcut kimlikler
   atlanır — ürün sayısı değişmez (insert-only).
5. **Given** import config kapalı, **When** sistem açılır, **Then** import HİÇ koşmaz.

---

### User Story 3 - Varyantlı ürünler doğar (Priority: P3)

Çok-varyantlı satırlar Grouped ürün + varyantlar (kombinasyon/fiyat/stok/satıcı-SKU) olarak doğar;
satılabilirlik varyantlardan türer.

**Why this priority**: 6.844 satır (%10.7) varyantlı; 031 modeli tam bunun için kuruldu — ama
metin-erişim hedefi US2 ile zaten sağlanır.

**Acceptance Scenarios**:

1. **Given** `VaryantSayısı>1` satır, **When** işlenir, **Then** Grouped ürün + N varyant doğar;
   kombinasyon şema-kanonik; barkod-anahtar üründe taşınır (idempotensi + kapak eşleşmesi yaşar).
2. **Given** bir varyantın kombinasyonu şemaya oturmuyor, **When** işlenir, **Then** o varyant
   düşer + sayılır; TÜM varyantlar düşerse ürün Simple'a geri çekilir (satır fiyat/stokuyla).

---

### User Story 4 - Yan etkiler akar (Priority: P4)

Doğan ürünler stok/kapak/embedding zincirlerini besler: satılabilirlik canlanır, kapaklar damlar,
embedding backfill yeni ürünleri devralır.

**Why this priority**: Keşif kalitesi — ama import'un kendisinden bağımsız doğrulanabilir.

**Acceptance Scenarios**:

1. **Given** ürün doğumu gerçek/hesaplanmış başlangıç adedi taşıyor, **When** stok tarafı tüketir,
   **Then** adet aynen yazılır (stoksuz → 0); adet kopyası Catalog'a döner, `IsSalable` canlanır.
2. **Given** Grouped ürün doğumu, **When** stok tarafı tüketir, **Then** adet 0 — hayalet stok
   açılmaz (satılabilirlik varyanttan).
3. **Given** kapak kaynağı URL'li doğum, **When** kapak zinciri işler, **Then** görsel iner,
   ürün kapağı dolar (mevcut R2 kapakları atlanır).
4. **Given** import bitti, **When** embedding backfill tick atar, **Then** yeni ürünler embed
   edilir, kNN araması onları döndürür.

---

### Edge Cases

- Bozuk/eksik `Varyantlar` hücresi (ayraç/fiyat eksik) → o varyant düşer + sayılır; satır yaşar.
- Fiyatsız satır (Kitapyurdu "SATIŞ YOK" %48.5) → fiyatsız doğum (001 kuralı), satılamaz ama keşfedilebilir.
- Aynı koşuda aynı Gtin iki kez (dosya-içi dup) → ikincisi atlanır.
- Koşu ortasında çökme → yeniden başlatma kaldığı yeri duplikesiz tamamlar (idempotensi yeter, checkpoint şart değil).
- Negatif/sıfır fiyat ya da parse edilemeyen sayı → alan boş sayılır, satır yaşar + sayılır.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Tip şemaları insan-onaylı, repo'da duran deterministik artefakttan tohumlanır;
  koşu sırasında LLM ÇAĞRILMAZ. Tohum idempotent.
- **FR-002**: Artefakt üretimi offline tek-seferlik iştir: veri taranır, LLM kanonik ad + alias
  grupları önerir, insan onaylar. Yüksek-kardinalite alanlar (yazar/marka benzeri) serbest facet.
- **FR-003**: Import config-gated'dir: kapalıyken hiç koşmaz; açıkken dosyayı baştan sona işler, bitince durur.
- **FR-004**: Her satır sektörüne göre tipe bağlanır (sabit sektör→tip eşlemesi); facet değerleri
  kanonikleştirilir (normalize → alias → kanonik). Eşleşmeyen facet atlanır + raporlanır; ürün düşmez.
- **FR-005**: Kimlik/idempotensi: Simple ürün Gtin'le, Grouped ürün ikincil anahtarıyla (Sku)
  yoklanır; var olan atlanır (insert-only, update yok). Gtin-boş satıra deterministik sentetik kimlik.
- **FR-006**: Çok-varyantlı satır Grouped + varyantlar doğurur (kombinasyon/fiyat/stok/satıcı-SKU);
  şemaya oturmayan varyant düşer + sayılır; tümü düşerse Simple'a geri çekilme.
- **FR-007**: Doğum event'i başlangıç stok adedini additive alanla taşır (gerçek adet varsa o;
  var/yok bayrağından hesaplanmışsa hesaplanan; Grouped → 0). Eski tüketici davranışı null'da korunur.
- **FR-008**: Doğum event'i kapak kaynak URL'ini taşır; kapak zinciri değişmeden akar; Grouped'ın
  barkod-anahtarı kapak eşleşmesinde de bulunur.
- **FR-009**: Koşu sonu özet raporlanır (log): işlenen/atlanan/doğan Simple/Grouped/varyant
  sayıları + facet-eşleşmeyen top-N (key başına). Sessiz veri kaybı yok.
- **FR-010**: Marka serbest facet olarak yazılır (arama facet-metni + embedding metnine girer);
  Brand aggregate bu dilimde kablolanmaz.

### Key Entities

- **Tip şeması artefaktı**: 7 sektörün facet tanımları — key, rol, kapalı/serbest, kanonik
  değerler, alias grupları. İnsan-onaylı, versiyonlu (repo).
- **Import satırı**: dosyadaki bir ürün — kimlik (Gtin/sentetik), künye, Özellikler (ham facet),
  varyant bloğu, stok/kapak sinyalleri.
- **Koşu özeti**: sayaçlar + eşleşmeyen facet dağılımı (kalıcı değil, log).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Import sonrası katalogdaki ürün sayısı = dosyadaki benzersiz-kimlikli satır sayısı
  (63.805 − dosya-içi dup); fark yalnız raporlanan atlamalardan oluşur.
- **SC-002**: İkinci koşu ürün sayısını DEĞİŞTİRMEZ (idempotensi kanıtı).
- **SC-003**: 7 sektörün her birinden örnek ürün ad/marka/facet metniyle aramada bulunur
  (BM25 anında; kNN backfill sonrası).
- **SC-004**: Çok-varyantlı satırların ≥%95'i Grouped+varyant olarak doğar (gerisi raporlu
  Simple-geri-çekilme); stoklu varyantı olan Grouped'lar satılabilir görünür.
- **SC-005**: Facet-eşleşmeyen oranı koşu özetinde görünür; hiçbir satır facet uyuşmazlığı
  yüzünden kaybolmaz (işlenen+atlanan = toplam satır).

## Assumptions

- Kaynak dosya tek ve yerel (`~/Desktop/ECommerce Notları/Trendyol_Katalog_v2.xlsx`); format bu
  dilimde sabit (30 kolon). Yeni kaynak/format sonraki dilim.
- İndirim ithali (OrijinalFiyat farkı → kampanya) ve kategori ağacı import'u kapsam DIŞI (tasarım
  belgesi non-goal).
- REST admin import yüzeyi yok; tek kullanıcı, config-gated worker yeter (004 REST deseni emekli).
- Embedding backfill ve kapak zinciri mevcut haliyle devralır — bu dilim onlara dokunmaz
  (FileConsumers Gtin-veya-Sku eşleme genişlemesi hariç).
- Varyant stok yazarı ŞİMDİLİK Catalog (031 as-built); Stock-varyant kablosu sonraki dilim.
