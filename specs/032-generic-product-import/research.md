# Research: Generik Ürün Import

NEEDS CLARIFICATION kalmadı — kararlar brainstorm + builder-check döngüsünde verildi (onaylı tasarım
belgesi). Burada teknik seçimlerin gerekçeleri konsolide.

## D1 — Import mekanizması: config-gated hosted service

- **Decision:** `ImportWorker` (IHostedService) — `ImportOptions.Enabled=false` default; açıkken
  dosyayı işler, bitince durur.
- **Rationale:** Tek kullanıcı, tek seferlik yük; emsal `RegistryBackfillHostedService` (File BC,
  config-gated) + `EmbeddingBackfillWorker`. REST yüzeyi (004 deseni) admin ekranı olmadan ölü ağırlık.
- **Alternatives:** REST upload + dry-run/onay (004) — söküldü, gereksiz; boot-seeder — 63.8k satır
  her açılışta taranmamalı, bayrakla ayrılır.

## D2 — xlsx okuma: ClosedXML

- **Decision:** ClosedXML ile satır-satır okuma (hücre-referanslı — boş hücre atlama tuzağına karşı).
- **Rationale:** 004 import'unda kanıtlanmış (`ExcelRowMapper` emsali, söküldü ama desen bilinir);
  InvariantGlobalization virgül-parse bug'ı kökten çözülü (010 dersi).
- **Alternatives:** OpenXml ham — gereksiz düşük seviye; CSV'ye çevirme — ikinci artefakt, sapma riski.

## D3 — Kimlik/idempotensi: Gtin (Simple) + Sku (Grouped) ön-yükleme

- **Decision:** Koşu başında mevcut kimlikler TEK sorguyla belleğe alınır (`Gtin` seti + `Sku` seti,
  ~63.8k string ≈ birkaç MB); satır başına DB yoklaması YOK. Sentetik kimlik `KY-{sha256(Ad|Marka)[:16]}`.
- **Rationale:** 63.8k × tek-tek sorgu yavaş; set-lookup O(1). Deterministik hash yeniden-koşuda aynı.
- **Alternatives:** satır-başı sorgu — yavaş; Marten upsert — update semantiği istemiyoruz (insert-only).

## D4 — Varyantlar hücre biçimi (parser girdisi)

- **Decision:** Biçim: `{değer}{✓|✗}[{satıcıSku}]@{fiyat}` + `; ` ayraç (veri analizinde doğrulandı).
  Kombinasyon key'i: satırın sektör-şemasındaki TEK Variant-rollü attribute (ör. giyim `beden`) —
  değer hücreden, key şemadan. Bozuk parça → o varyant düşer + sayılır.
- **Rationale:** Veri tek-eksenli varyant taşıyor (beden); çok-eksen (beden+renk) AYRI satır
  (GrupId kardeşliği) — bu dilimde ayrı ürün kalır (tasarım kararı).
- **Alternatives:** çok-eksen parse — veride yok, YAGNI.

## D5 — Marka facet'i: her tipe serbest `marka` attribute'u

- **Decision:** 7 şemanın hepsine `marka` (Facet rolü, sözlüksüz=serbest, tek-değer) artefaktta eklenir;
  worker `SetFacetValue(type,"marka",Marka)` yazar.
- **Rationale:** Arama facet-metin eşleşmesi + embedding metni otomatik beslenir; Brand aggregate
  tüketicisiz kalır (builder-check #3 kararı).
- **Alternatives:** Brand aggregate + GUID bağ — tüketicisi yok, makine israfı; hiç yazmama — arama kaybı.

## D6 — Faz A script kalıbı

- **Decision:** Repo-dışı Python (`~/dev/book-crawl` yanına): xlsx tara → sektör×key değer-frekans →
  OpenAI'ya kademeli istek (key başına top-N değer + frekans) → öneri JSON → insan onayı → repo'ya
  kopya. Kardinalite eşiği: distinct > ~200 → serbest facet (sözlük üretme).
- **Rationale:** enrich_books.py emsali (offline, tek seferlik, venv). Eşik yazar/çevirmen/marka
  sınıfını otomatik serbest bırakır.
- **Alternatives:** script repo-içi — emsal dışı, çözüm (slnx) kapsam kuralına takılır; elle sözlük —
  7 sektör × onlarca key, pratik değil.

## D7 — InitialStock kontrat evrimi

- **Decision:** `ProductAdded.InitialStock` (int?, default null) additive; Stock tüketicisi:
  non-null → `SetQuantity(aynen)`; null → mevcut `InStock` bayrak davranışı (random 20-50 / 0).
- **Rationale:** Eski tüketici kırılmaz (konvansiyon: additive default'lu); gerçek adet (KY) artık
  İTHAL edilir — 021'deki "%97 boş" gerekçesi v2 dosyasında geçersiz (KY StokMiktarı dolu).
- **Alternatives:** yeni event — gereksiz kontrat çoğalması; bayrağı genişletme — bool'a adet sığmaz.

## D8 — Koşu performansı

- **Decision:** 500 satırlık partilerde tek `IDocumentSession.SaveChangesAsync` + partide biriken
  `PublishAsync` zarfları (outbox'la atomik); ilerleme log'u her partide.
- **Rationale:** 63.8k tek-tek commit ≈ saatler; 500'lük parti dakikalara indirir. Outbox atomikliği
  (090 idiomu) korunur.
- **Alternatives:** tek dev transaction — bellek/kilit riski; bulk-insert API — event zarfı atomikliği kaybolur.
