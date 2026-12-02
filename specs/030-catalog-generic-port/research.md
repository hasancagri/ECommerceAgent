# Research: EC Catalog Generikleştirme (Faz 1 Port)

Bilinmez kalmadı (lab + 029 + EC envanter taraması kararları verdi). Kayıt:

- **Decision**: Facet'ler Product belgesi İÇİNDE jsonb liste (`FacetValue(Key,Value)`), ayrı tablo yok.
  **Rationale**: Marten belge modeli; 021 taksonomi kolonları da belge-içiydi; tek-SQL SearchAsync
  deseni sürer. **Alternatives**: ayrı facet tablosu (join) — belge modeline aykırı, RED.
- **Decision**: Facet araması `= ANY`/`?|` jsonb yolu (BM25 `@@@` DIŞI) — 021 token-çarpışma dersi
  generiğe taşınır. **Alternatives**: facet'i BM25 metin grubuna katmak — çarpışma riski, RED.
- **Decision**: BOOK tohumu açılışta idempotent seeder (`BookTypeSeeder`): ProductType yoksa kur,
  varsa dokunma. BookTaxonomy 98 değer + takma-adlar şema sözlük+alias'ına birebir. **Alternatives**:
  elle SQL/REST tohum — tekrarlanabilir değil, RED; durum-güdümlü worker — import silindi, aşırı, RED.
- **Decision**: `search_books`/REST dış imzaları KORUNUR; author/publisher parametreleri içeride
  facet filtresine çevrilir. **Rationale**: ScoutAgent extract + React bu dilimde değişmesin (FR-009/011).
- **Decision**: `SimilarBooks` WorkKey-tekilleştirmesiz, facet (theme+mood) örtüşme + stok-önce sürer.
  **Rationale**: tek-SKU dünyada baskılar ayrı ürün; tekilleştirme Faz 2 varyantla.
- **Decision**: Gateway `catalog-admin` rotası silinir (tek kullanıcısı import uçlarıydı);
  `gateway-admin-api-key` parametresi + filtre sınıfı DURUR (iskelet, İlke V reuse).
- **Decision**: Lab kodu KOPYALANIR (namespace/Result/sabitler EC'ye uyarlanır), paket referansı yok.
  **Rationale**: BC izolasyonu; lab atılabilir kanıt alanı.
