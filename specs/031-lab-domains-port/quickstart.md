# Quickstart: 031 Lab Port Doğrulama

Dilim yalnız domain katmanı — doğrulama = build + saf testler + Aspire boş-ayakta kontrolü.

## Önkoşul

Repo kökü, branch `031-lab-domains-port`.

## Doğrulama

```bash
dotnet build                 # tüm çözüm 0 hata
dotnet test                  # eski + yeni testler yeşil
```

Hedefli koşular:

```bash
dotnet test tests/Catalog.Api.Tests/Catalog.Api.Tests.csproj     # varyant + VO + ticari altyapı
dotnet test tests/Discount.Api.Tests/Discount.Api.Tests.csproj   # Discount + seçim
dotnet test tests/Order.Api.Tests/Order.Api.Tests.csproj         # Shipment yaşam döngüsü
dotnet test tests/Customer.Api.Tests/Customer.Api.Tests.csproj   # Country
dotnet test tests/Stock.Api.Tests/Stock.Api.Tests.csproj         # Warehouse
```

## Canlı (opsiyonel — crash-yok kontrolü, SC-002)

```bash
dotnet run --project src/aspire/AppHost/AppHost.csproj
```

Beklenen: tüm servisler açılır; yeni aggregate'ler tüketicisiz, hiçbir yazma yolu tetiklenmez;
Marten şeması startup'ta sorunsuz kurulur. Mevcut arama (`/api/catalog/products/search`) davranışı değişmez.

## Kabul eşlemesi

| SC | Kanıt |
|---|---|
| SC-001 | lab'dan uyarlanan test dosyaları yeşil (`dotnet test`) |
| SC-002 | build 0 hata + Aspire açılış crash'siz |
| SC-003 | research.md K1/K2 eşleme tablosu — kalan yapı yok |
| SC-004 | ProductVariantTests + ProductCoreTests Grouped senaryoları |
