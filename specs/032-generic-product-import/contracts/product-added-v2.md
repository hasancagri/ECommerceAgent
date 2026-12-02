# Contract: ProductAdded v2

`Shared.IntegrationEvents.ProductAdded` — RabbitMQ fanout; yayıncı Catalog (ImportWorker ile GERİ
geliyor), tüketiciler Stock (`CatalogConsumers`) + File (`CatalogConsumers`).

```csharp
public record ProductAdded(
    string Barcode,              // Simple: Gtin · Grouped: Sku değeri (kapak/kayıt anahtarı)
    Guid ProductId,
    string? CoverSourceUrl = null,  // mevcut (004)
    int InitialStock = 0);          // 032: başlangıç adedi — Stock AYNEN yazar (0 = tükenmiş)
```

## Semantik

- **Adet kararı TÜMÜYLE import'ta** (seed tablosu data-model.md'de: gerçek adet > Hayır→0 >
  Evet→%10 stoksuz/%90 rastgele 20-50 > Grouped→0). Stock tüketicisi karar vermez, rastgele üretmez.
- **021'in `InStock` bool'u KALDIRILDI** (kullanıcı kararı): event'in yayıncısı yok, iki tüketici de
  repo-içi aynı PR'da güncellendi — additive koruma senaryosu mevcut değildi. İki paralel stok
  sinyali (bool + adet) kafa karışıklığıydı.
- Grouped ürün doğumu `InitialStock=0` yollar (ürün-düzeyi stok Grouped'da anlamsız —
  satılabilirlik varyanttan; varyant stokunu Catalog yazar, 031 as-built).
- `Barcode` HER ZAMAN dolu (Grouped'da Sku) — File kapak anahtarı (`CoverKey` allowlist'i `TY-…`yi
  kabul eder) ve Catalog dönüş eşlemesi yaşar.

## Etkilenen tüketici değişiklikleri

- **Stock `CatalogConsumers`:** `SetQuantity(InitialStock)` aynen (rastgele dal silindi). ✅ yapıldı
- **Catalog `FileConsumers` (CoverIngested dönüşü):** ürün eşleme `Gtin == Isbn` → `Gtin == Isbn
  VEYA Sku == Isbn` genişler (Grouped kapakları bulunsun).