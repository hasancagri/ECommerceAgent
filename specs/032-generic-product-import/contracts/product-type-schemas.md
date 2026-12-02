# Contract: product-type-schemas.json (tip şeması artefaktı)

İnsan-onaylı, versiyonlu (git) sözlük artefaktı. Üretici: offline LLM script'i (repo-dışı).
Tüketici: `ProductTypeSeeder` (açılışta idempotent) + worker karar tabloları. Koşuda LLM YOK.

```json
{
  "version": "2026-12-02",
  "types": [
    {
      "name": "APPAREL",
      "sector": "giyim",
      "attributes": [
        {
          "key": "beden",
          "role": "Variant",
          "closed": true,
          "allowsMultiple": false,
          "values": ["XS", "S", "M", "L", "XL", "XXL"],
          "aliases": { "X-Small": "XS", "small": "S" }
        },
        {
          "key": "renk",
          "role": "Facet",
          "closed": true,
          "allowsMultiple": false,
          "values": ["Siyah", "Beyaz", "..."],
          "aliases": { "antrasit": "Siyah" }
        },
        { "key": "marka",    "role": "Facet", "closed": false, "allowsMultiple": false },
        { "key": "kategori", "role": "Facet", "closed": false, "allowsMultiple": false }
      ]
    }
  ]
}
```

## Kurallar

- `role` → `AttributeRole` enum adıyla birebir (`Identity|Variant|Facet|Descriptive`).
- `closed:false` → `values` boş/yok (serbest facet; `AttributeDefinition.IsClosedVocab=false`).
- `aliases` hedefi `values` içinde OLMALI (yoksa `AddAlias` Error — seeder fail-fast, açılış durur:
  bozuk artefakt sessiz geçmez).
- Her tipte ZORUNLU ortak key'ler: `marka`, `kategori` (serbest). Variant-rollü attribute tip başına
  en fazla 1 (D4 — tek-eksenli varyant).
- 7 tip adı sabit: BOOK, APPAREL, ELECTRONICS, HOME, BEAUTY, TOYS, GROCERY; `sector` alanı
  worker'ın sektör→tip eşlemesinin kaynağı.
- Seeder idempotensi: tip ADI varsa dokunulmaz (attribute diff/merge YOK bu dilimde — şema değişikliği
  = yeni dilim). Yüksek-kardinalite (distinct > ~200) key'ler script'te serbest'e düşer.
