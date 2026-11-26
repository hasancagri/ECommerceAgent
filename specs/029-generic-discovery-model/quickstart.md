# Quickstart: Generik Keşif Modeli doğrulama

## Ön koşul

- `~/dev/CatalogDomainLab` repo'su, .NET 10 SDK.

## Çalıştırma

```bash
cd ~/dev/CatalogDomainLab
dotnet build        # 0 hata
dotnet test         # tüm takım yeşil (eski sözlük testleri silinmiş, yeniler eklenmiş)
```

## Doğrulama senaryoları (test adlarıyla izlenir)

1. **Kanonik varyant (US1)**: `VariantCombinationTests` — "16 gb" → "16GB" snap; sözlük-dışı "48GB"
   red; şema-dışı key red; alias "16 GB" → "16GB".
2. **Tip bağlama + facet snap (US2)**: `ProductSchemaTests` — "koşu"→"Koşu"; "yüzme" red;
   çoklu-değer connectivity WiFi+Bluetooth, dup no-op.
3. **Embedding metni (US3)**: `EmbeddingTextTests` — varyant birleşimi tek blok (8GB,16GB,32GB);
   fiyat/stok/Gtin/Sku metinde YOK; Simple'da varyant bölümü atlanır.
4. **Gtin varyantta (US4)**: `ProductVariantTests` + `ProductSchemaTests` — varyant ISBN taşır;
   Grouped ürüne SetGtin red; Simple'da korunur.
5. **Sayaç dürüstlüğü (US5)**: `ProductCoreTests` — 2 satılabilir + 1 tükenen → sayaç 2;
   hepsi tükenik → 0 + aile satılamaz.

## Beklenen sonuç

- Build 0 hata · test 0 kırmızı · `SpecificationAttribute`/`ProductAttribute` dosyaları ve testleri
  repo'da YOK · spec SC-001..005 testlerle karşılanmış.
