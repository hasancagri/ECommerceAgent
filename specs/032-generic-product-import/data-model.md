# Data Model: Generik Ürün Import

Mevcut aggregate'ler DEĞİŞMEZ (Product/ProductType/ProductVariant 030-031 as-built). Yeni kalıcı
model YOK — dilim yalnız saf DTO'lar + artefakt taşır.

## ImportRow (saf DTO — xlsx satırı)

| Alan | Kaynak kolon | Not |
|---|---|---|
| Sector | Sektör | sektör→tip eşleme anahtarı |
| Gtin | Gtin | boşsa sentetik `KY-{sha256(Ad\|Marka)[:16]}` |
| Name / Description | Ad / Açıklama | Name boş → satır atlanır + sayılır |
| Brand | Marka | serbest `marka` facet'i |
| Price / OriginalPrice | Fiyat / OrijinalFiyat | Price yok/≤0 → fiyatsız doğum; OriginalPrice bu dilimde KULLANILMAZ (indirim ertelendi) |
| RawFacets | Özellikler | `key=value; …` parse → kanonikleştirme hunisi |
| CategoryText | TrendyolKategori (kitap satırında YaprakKategori=tur) | serbest `kategori` facet'i — YaprakKategori Trendyol'da URL-slug, KULLANILMAZ; Category ağacı YOK |
| VariantCount / VariantsCell | VaryantSayısı / Varyantlar | >1 → Grouped yolu |
| InStockFlag | Stokta | Evet/Hayır |
| StockCount | StokMiktarı (ek kolon) | yalnız KY satırlarında dolu |
| Rating / FavoriteCount / PurchaseCount | Puan / FavoriSayısı / SatınAlmaAdedi | `SetPopularity` |
| CoverUrl | GörselUrl | `ProductAdded.CoverSourceUrl` |

## VariantSpec (parser çıktısı, saf)

`değer✓[satıcıSku]@fiyat` → `(Value, InStock, SellerSku, Price?)`; kombinasyon key'i = sektör
şemasının TEK Variant-rollü attribute'u. Bozuk parça → düşer + sayılır.

## product-type-schemas.json (insan-onaylı artefakt)

Biçim: [contracts/product-type-schemas.md](contracts/product-type-schemas.md). Özet: 7 tip ×
attribute listesi (key, role, closed/free, values[], aliases{}, allowsMultiple).

## Karar tabloları (worker-içi sabit)

- **Sektör→Tip:** kitap→BOOK · giyim→APPAREL · elektronik→ELECTRONICS · ev→HOME · kozmetik→BEAUTY
  · oyuncak→TOYS · market→GROCERY (adlar artefaktla birebir).
- **InitialStock (032 seed tablosu — karar TÜMÜYLE import'ta, Stock aynen yazar):** StokMiktarı>0
  (599 KY) → gerçek adet · Stokta=Hayır → 0 · Stokta=Evet → %10 stoksuz(0) / %90 rastgele 20-50
  (kullanıcı kararı: karışımda stoksuz ürün olsun; Trendyol %99.8 Evet) · Grouped → 0.
  Varyant stoku (Catalog yazar): ✓ → rastgele 20-50, ✗ → 0 (gerçek karışım veride var).
  NOT: `ProductAdded.InStock` bool'u KALDIRILDI — yayıncısız dönemde kontrat sadeleşti, tek alan
  `int InitialStock = 0`.
- **Kimlik yoklama:** Simple → Gtin seti; Grouped → Sku seti (koşu başı tek sorguyla yüklenir).

## Koşu özeti (log, kalıcı değil)

işlenen · atlanan(mevcut) · doğan Simple · doğan Grouped · doğan varyant · Simple-geri-çekilme ·
facet-eşleşmeyen (key başına sayı + top-N örnek değer) · hatalı satır.

## Durum geçişleri

Yok — insert-only; ürün yaşam döngüsüne dokunulmaz.
