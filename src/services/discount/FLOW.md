# Discount — Domain Süreci (EventStorming)

**BC ne yapar:** Kitaplara yüzde-indirim kampanyaları tanımlar ve ürünün ETKİN oranı değiştikçe
duyurur. İndirim AYRI kavramdır: liste fiyatını EZMEZ (fiyat Catalog'da değişmez; indirimli fiyat
okuyanda hesaplanır). (003, dönüş — eski Discount 095'te sökülmüştü, tarihçe 079.)

> Duvar dili: 🟦 komut · 🟧 event (⭐ pivotal) · 🟪 policy · 🟨 aggregate · 🟥 hotspot · 🟩 read-model ·
> ⇨/⇦ BC-arası dikiş (hedef/kaynak BC). Satır sonu backtick `(…)` = koda köprü, süreç değil.
> Süreç değişince (yeni/silinen adım-event-policy) bu dosya güncellenir; rename yapan anchor'ı da günceller (guard yok).

## Süreç

1. 🟦 **Kampanya tanımlanır** — 👤 admin tek ürüne oran (%1-%90) + zaman penceresi                `(Campaign.Create)`
   girer; bitiş > başlangıç. _(giriş yüzeyi yok — REST admin sonraki dilim.)_
1b. 🟪 **İthal kampanya** (010) ⇦ Catalog — `ProductDiscountImported(productId,            `(CatalogConsumers,`
   rate)` tüketilir → `Campaign.Create` açık-uçlu (start=now, end=null) → hemen aktif          ` Campaign.Create)`
   olduğundan `ProductDiscountChanged(productId, rate)` YAYILIR ⇨ Catalog (import-özel
   yayın; genel CampaignWindowProcess hâlâ ertelenmiş).
   🟥 Hotspot (closed: 010): açık-uçlu `EndsAt` nullable yapıldı — `Create` endsAt=null'ı
   kabul eder, `IsActiveAt` null-end'i "süresiz aktif" sayar; dolu endsAt davranışı korunur.
2. 🟦 **Kampanya iptal edilir** — pencere bitmeden etkinlik düşer; kayıt silinmez                `(Campaign.Cancel)`
   (durum değişimi — geçmiş raporlama için durur).
3. 🟪 **Etkin oran çözülür** — üründe aynı anda EN FAZLA BİR etkin indirim:                      `(Campaign.IsActiveAt,`
   pencere içi ∧ iptal-değil; çakışanda SON OLUŞTURULAN kazanır (079 kuralı).                    ` CampaignSelection.ResolveActiveRate)`
4. 🟧⭐ Etkin oran değişti ⇨ Catalog _(planned — yürürlük süreci sonraki dilim)_ —
   başlama/bitme/iptal/ezilme anında ProductDiscountChanged (mutlak oran; null =
   indirim yok) yayılır; Catalog üründeki oran kopyasını günceller/temizler.
   Kontrat + tüketici HAZIR; yayını tetikleyecek CampaignWindowProcess ertelendi.

## Domain kuralları (süreci yöneten değişmezler)

- **Oran %1-%90.** Sıfır/negatif/aşırı oran reddedilir `(Campaign.Create)` — tam-bedava/negatif fiyat kazası engeli.
- **Pencere geçerli.** Bitiş > başlangıç; etkinlik = pencere içi ∧ iptal-değil `(Campaign.IsActiveAt)`; zaman DIŞARIDAN verilir (domain saat okumaz).
- **Üründe ≤1 etkin indirim; son-gelen-kazanır.** Karar seçim helper'ında `(CampaignSelection.ResolveActiveRate)` — aggregate diğer kampanyaları bilmez.
- **Fiyat ezilmez.** İndirimli fiyat hiçbir yerde saklanmaz; Catalog kopyası yalnız ORAN taşır, okuyan hesaplar.
- **Satışa-uygunluğa etkisiz.** İndirim IsSalable kriterine girmez (Catalog kuralı).
- **Zengin indirim modeli uykuda (031 — Campaign'in YANINDA).** `Discount` (yüzde/sabit + hedef tipi +
  üst sınır + kupon + kullanım limiti) + son-başlayan-kazanır seçimi domain katmanında durur
  `(Discount.CalculateDiscount, DiscountSelection.SelectWinner)`; yayıncı/kablo YOK — hangi modelin
  yaşayacağına yürürlük-süreci dilimi karar verir (Campaign kablosu bozulmaz).

## Sınır (bu BC'nin dokunmadığı)

Liste fiyatı/künye (Catalog), stok (Stock), sipariş tutarı hesabı (checkout bağlantısı sonraki dilim).
Sepet-indirim UYGULAMASI yok — Campaign yalnız ürün kampanyası; zengin Discount modeli kupon/sipariş
hedeflerini taşır ama henüz hiçbir akışa bağlı değil.