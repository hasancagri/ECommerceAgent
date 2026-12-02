# Contracts: Yüzey Koruma Sözleşmesi (Faz 1)

Bu dilim YENİ dış yüzey açmaz; mevcut yüzeylerin dış ŞEKLİ korunur, iç dolgu generikleşir.

## Korunan (dış şekil AYNEN)

- **REST** `GET /api/catalog/products/search` (gateway üzerinden): parametre adları korunur —
  `author`/`publisher` parametreleri içeride facet filtresine çevrilir; `categoryId` ağaç-düğümüne
  bakar; cevap DTO alan adları korunur (yazar/yayınevi string'leri facet'ten dolar).
- **REST** `GET /api/catalog/products/{id}` (GetBook): alan adları korunur; kitap-özel alanlar
  (pageCount vb.) cevaptan DÜŞER — tüketici React detay sayfası sonraki dilimde hizalanır
  (bu dilimde React'a dokunulmaz; alan yokluğu null-toleranslıdır).
- **MCP** `search_books` / `similar_books` / `get_book` / `semantic_search` / `recommend_books`:
  tool adları + parametre şekilleri korunur; iç sorgular facet'e evrilir.
- **Integration events** (Shared kontrat dosyaları DEĞİŞMEZ): `ProductAdded` (yayıncısı import'la
  gitti — kontrat durur) · `StockChanged`/`ProductDiscountChanged`/`CoverIngested` tüketicileri aynen ·
  `UserSearched` yayını aynen.
- **Gateway**: `/api/catalog/**` + `/files/**` rotaları aynen.

## Silinen yüzey

- **REST admin import**: `/api/admin/catalog/imports*` uçları + gateway `catalog-admin` rotası.
  (Tek tüketicisi admin-elle akıştı; kullanıcı kararıyla ImportJobs komple gidiyor.)

## Bilinçli davranış değişimleri (şekil aynı, anlam daralır)

- `search_books` `workKey`-tekilleştirme kalkar (baskılar ayrı sonuç dönebilir — Faz 2'de varyantla geri).
- GetBook cevabında kitap-özel alanlar artık yok/null.
