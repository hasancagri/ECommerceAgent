# Stock — Domain Süreci (EventStorming)

**BC ne yapar:** Kitapların kurgusal envanterini tutar (ürün başına tek stok kaydı) ve her adet
değişimini duyurur. Adedin TEK yazarıdır — başka hiçbir BC stok yazamaz. (002, fiziki kitaba dönüş;
eski Stock BC dijital pivotta sökülmüştü, rezervasyon modeli GERİ GELMEDİ.)

> Duvar dili: 🟦 komut · 🟧 event (⭐ pivotal) · 🟪 policy · 🟨 aggregate · 🟥 hotspot · 🟩 read-model ·
> ⇨/⇦ BC-arası dikiş (hedef/kaynak BC). Satır sonu backtick `(…)` = koda köprü, süreç değil.
> Süreç değişince (yeni/silinen adım-event-policy) bu dosya güncellenir; rename yapan anchor'ı da günceller (guard yok).

## Süreç

1. 🟦 **Stok kaydı açılır / adet atanır** — 👤 admin ürüne mutlak adet girer                `(StockItem.Create,`
   (0 geçerli: tükenmiş kitap kayıtla doğabilir); ürün başına TEK kayıt                    ` StockItem.SetQuantity)`
   (DB-seviyesi teklik). _(giriş yüzeyi yok — REST admin sonraki dilim.)_
1b. 🟪 **Ürün doğunca stok seed** (010/021/032) ⇦ Catalog — `ProductAdded` tüketilir →     `(CatalogConsumers,`
   event'in `InitialStock` adedi AYNEN yazılır (0 = tükenmiş; katalogda görünür, satılamaz). ` StockItem.Create)`
   Adet KARARI import'ta (gerçek adet > yok→0 > var→%10 stoksuz/%90 rastgele 20-50;
   Grouped→0 — satılabilirlik varyanttan). 021 `InStock` bool'u + rastgele dal ÖLDÜ.
   → `StockItem.Create(productId, adet)` → `StockChanged` yayılır ⇨ Catalog. Rastgele ALTYAPIDA;
   aggregate deterministik (İlke VI). Ürün başına tek kayıt (idempotent).
2. 🟦 **Satış düşümü** — sipariş akışı eldeki adedi düşer; yetersizse RED                  `(StockItem.Decrease)`
   (aşırı-satış engeli). _(checkout bağlantısı sonraki dilim — bugün çağıranı yok.)_
3. 🟧⭐ **Adet değişti** ⇨ Catalog — her başarılı atama/düşümde MUTLAK değerle              `(StockChanged)`
   yayılır; Catalog üründeki adet kopyasını günceller (IsSalable stok bacağı).
   Mutlak değer → tüketici idempotent (son değer kazanır).

## Domain kuralları (süreci yöneten değişmezler)

- **Adet ≥0.** Negatif atama ve yetersiz düşüm reddedilir; eldeki değer asla negatife inmez `(StockItem.SetQuantity, StockItem.Decrease)`.
- **Ürün başına tek kayıt.** `ProductId` computed unique index — DB-seviyesi guard.
- **Tek yazar Stock.** Adet yalnız bu BC'de yazılır; Catalog'daki `StockCount` event-fed KOPYADIR (bayatlayabilir; para alınan an otoriter düşüm burada).
- **Rezervasyon yok (056 sürer).** Sepete ekleme stok tutmaz; stok gerçeği sipariş anında düşülür.

- **Depo kaydı uykuda (031).** `Warehouse` aggregate'i (adlı fiziki konum) domain katmanında durur
  `(Warehouse.Create)`; StockItem-depo bağı + tüketici sonraki dilim.

## Sınır (bu BC'nin dokunmadığı)

Kitap künyesi/fiyat (Catalog), sipariş yaşam döngüsü (Order), indirim (Discount). Lokasyon-bazlı
envanter/tedarik süreci yok — envanter kurgusal (depo kaydı var, bağ yok).