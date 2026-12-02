# Quickstart: Generik Ürün Import — canlı doğrulama

## Ön koşullar

1. `product-type-schemas.json` İNSAN-ONAYLI ve repo'da (Faz A kapısı geçildi).
2. Dosya yerinde: `~/Desktop/ECommerce Notları/Trendyol_Katalog_v2.xlsx`.
3. Catalog user-secrets/appsettings: `Import:Enabled=true`, `Import:FilePath=<tam yol>`.

## Koşu

```bash
dotnet build && dotnet test            # önce yeşil
dotnet run --project src/aspire/AppHost/AppHost.csproj
```

Catalog log'unda: seeder "7 tip" → worker parti ilerlemesi → koşu özeti (sayaçlar + facet-eşleşmeyen top-N).

## Doğrulama (SC eşleme)

- **SC-001/örneklem:** `select count(*) from catalogmanagement.mt_doc_product;` = 63.805
  (özet log'la tutarlı; ŞEMA ADI catalogmanagement — "catalog" DEĞİL, 012 tuzağının aynısı).
  Grouped: `where data->>'Kind'='1'` (enum int saklanır) = 6.829.
- **SC-002 idempotensi:** AppHost'u durdur-başlat (Enabled açık) → sayılar DEĞİŞMEZ; log "atlanan=N".
- **SC-003 arama (7 sektörden birer):**
  `GET /api/catalog/products/search?text=dostoyevski` · `?text=bluetooth%20hoparl%C3%B6r` ·
  `?author=enis%20batur` · `?facets[marka]=...` — hepsi sonuç döner.
- **SC-004 varyant:** Grouped bir ürün `GET /products/{id}` → varyantlar kombinasyonlu; stoklu
  varyantlı Grouped `IsSalable=true`. Özet log: Simple-geri-çekilme ≤ %5.
- **SC-005:** özet log'da işlenen+atlanan = toplam satır; facet-eşleşmeyen dağılımı görünür.
- **Yan zincirler:** Stock `select count(*) from stockmanagement.mt_doc_stockitem;` (ürün başına
  kayıt; Grouped 0 adetli); kapaklar damlıyor (File log; R2'de TY-… anahtarları); embedding
  backfill yeni ürünleri embed ediyor (`select count(*) from catalogmanagement.product_embedding;`
  artar) → Kâşif `semantic_search` yeni sektör ürünü döndürür.

## Kapatma

Doğrulama bitince `Import:Enabled=false` (açılış hızlansın; worker idempotent ama taramasın).
