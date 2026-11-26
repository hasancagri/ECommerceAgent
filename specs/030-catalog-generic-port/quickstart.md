# Quickstart: EC Catalog Generikleştirme (Faz 1) doğrulama

## Ön koşul

- Lokal Docker temiz (reset yapıldı); `~/dev/ECommerceAgent` + .NET 10.

## Çalıştırma

```bash
cd ~/dev/ECommerceAgent
dotnet build    # 0 hata — Author/Publisher/ImportJob/BookTaxonomy/WorkKey referansı kalmadı
dotnet test     # tüm çözüm yeşil (silinen test dosyaları yok; yeni ProductType/Brand/Category/
                #   FacetValue/EmbeddingText testleri geçer)
dotnet run --project src/aspire/AppHost/AppHost.csproj   # tüm sistem ayağa kalkar
```

## Doğrulama senaryoları

1. **SC-001 temizlik**: `grep -r "BookTaxonomy\|WorkKey\|ImportJob\|Domains.Authors\|Domains.Publishers" src/services/catalog --include="*.cs"` → 0 eşleşme (yorum/tarihçe hariç).
2. **SC-002 BOOK tohumu**: Aspire açılışı sonrası catalogDb'de ProductType "BOOK" belgesi; genre/mood/
   audience/theme sözlükleri eski 98 değeri birebir içerir (DB'den göz kontrolü).
3. **SC-003 facet doğrulama**: `GET /api/catalog/products/search?genre=olmayan-değer` → 400 (şema-temelli).
4. **SC-004 BC-dışı sıfır**: `git diff --stat` yalnız `src/services/catalog/**`, `src/others/Gateway/appsettings.json` (rota silme), `tests/Catalog.Api.Tests/**`, FLOW.md; Shared kontrat dosyaları değişmemiş.
5. **SC-005 boş-katalog ayakta**: tüm servisler açılır, crash yok; arama boş sonuç döner (hata değil);
   ScoutAgent sohbeti açılır ("bulamadım" cevabı meşru). Uçtan-uca dolu-katalog doğrulaması ürün-doğuş
   dilimine devredildi.
