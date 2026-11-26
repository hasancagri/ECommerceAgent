# Data Model: EC Catalog Generikleştirme (Faz 1)

Kaynak: lab (`~/dev/CatalogDomainLab`) — EC'ye uyarlanır (namespace, `ResultDomain`, `MessageItem`,
`CatalogResourceConstants`, Marten private-setter/ctor kuralları).

## Product (EVRİLİR — `Domains/Products/Product.cs`)

**Kalan**: Name · Gtin (generik barkod; ISBN-anlamı doc'tan çıkar) · Description · Money? Price
(fiyatsız doğum + SetPrice >0 guard AYNEN) · StockCount (StockChanged-fed kopya) · DiscountRate
(ProductDiscountChanged-fed) · ImageUrl (SetImage) · Rating/RatingCount/PurchaseCount · IsActive vb.

**Silinen alanlar**: PageCount · PublishedOn · Language · Binding(+enum) · WorkKey · ToRead/Reading/
Read/Favorite sayaçları · Genre/Moods/AudienceLevel/Themes/EnrichmentConfidence · AuthorIds · PublisherId.

**Yeni**: `Guid? ProductTypeId` · `Guid? BrandId` · `IReadOnlyList<FacetValue> Facets` (private liste)
· `IReadOnlyList<Guid> CategoryIds` (çoklu kategori — lab modeli; eski tek-leaf CategoryId kalkar).

**Yeni davranış** (lab imzaları): `AssignType(ProductType)` · `SetFacetValue(ProductType, key, raw)`
(şema-kanonik; çoklu-değer append-distinct, tek-değer son-kazanır; hata kodları) · `SetBrand(Guid)` ·
`AddCategory/RemoveCategory` (idempotent) · `BuildEmbeddingText(ProductType?)` (variant'sız Faz-1
hali: Tip/Ad/Özellikler/Açıklama; fiyat/stok/Gtin GİRMEZ).

**Silinen davranış**: `SetEnrichment` · WorkKey türetimi · yazar ekleme yolları; `IsSalable` =
`Price>0 ∧ StockCount>0` (yazar-bacağı düşer).

## ProductType + AttributeDefinition (YENİ — `Domains/ProductTypes/`)

Lab birebir: `ProductType.Create/AddAttribute/Find`; `AttributeDefinition.Create(key, role, required,
allowedValues?, allowsMultiple)` + `AddAlias` + `Canonicalize` (sözlük→alias→serbest). Marten belge;
`Name` unique-index.

**BOOK tohumu** (`BookTypeSeeder`, açılışta idempotent): facet'ler = `genre`(tek, kapalı=eski tür
sözlüğü) · `mood`(çoklu, kapalı) · `audience`(tek, kapalı) · `theme`(çoklu, kapalı) · `author`(çoklu,
serbest) · `publisher`(tek, serbest) · `language`(tek, serbest) — eski BookTaxonomy değer+takma-adları
birebir sözlük+alias olur.

## Brand (YENİ — `Domains/Brands/Brand.cs`)

Lab birebir: Name (boş red) + Description + Rename. Publisher'ın generik halefi; Faz-1'de kitap
yayınevi facet'te de yaşar (Brand ataması opsiyonel).

## Category (EVRİLİR → lab modeli — `Domains/Categories/Category.cs`)

Ağaç: Name · Description · `Guid? ParentCategoryId` (null=kök) · DisplayOrder · `SetParent`
(self-parent red). Gezinme yüzeyi YOK.

## FacetValue (YENİ VO — ProductValueObjects.cs)

`record FacetValue { string Key; string Value; }` — kanonik; yalnız `SetFacetValue` yolundan.

## Arama katmanı (EVRİLİR — `Search/`)

- `EmbeddingText.Build` → generik: `Build(name, typeName?, IReadOnlyList<FacetValue>, description)`
  (satır-etiketli; eski Genre/Moods/Themes parametreleri kalkar). Hash/worker aynen.
- `TaxonomyFacetValidator` → `SchemaFacetValidator`: istekteki facet key+value'ları BOOK (ürün tipinin)
  şemasına karşı doğrular; sözlük-dışı → 400.
- `SearchPredicateBuilder`/`ProductSearchQueries`: Genre/Moods/... kolon filtreleri → `Facets` jsonb
  (`Key=K AND Value=V` çifti; çoklu-değer `?|`). `OnlyInStock`/fiyat/sort aynen. Yazar/yayınevi metin
  araması facet değerleri üstünden.
- `SimilarBooksQueries`: theme+mood örtüşme → facet örtüşme; `DISTINCT ON WorkKey` KALKAR; stok-önce sürer.
- `ProductSummary`/DTO'lar: yazar/yayınevi alanları facet'ten doldurulur (dış şekil korunur).

## Silinen tipler

Author · Publisher · ImportJob(+VO+Features+Worker+EndpointExtension) · ExcelRowMapper ·
WorkKeyNormalizer · BookTaxonomy · TaxonomyFacetValidator (halefiyle) · Binding enum.

## Marten kayıtları (MartenExtensions)

Çıkar: Author/Publisher/ImportJob şema kayıtları + Gtin-ISBN unique doc'u (Gtin unique KALIR, generik).
Girer: ProductType(Name unique) · Brand · Category + Product yeni alan indexleri (ProductTypeId, BrandId).

## Hata kodları (CatalogResourceConstants — eklenen)

`ProductTypeNotAssigned` · `FacetAttributeNotInSchema` · `FacetValueNotAllowed` ·
`AttributeDefinitionKeyRequired` · `AttributeDefinitionDuplicate` · `AliasTargetNotInVocabulary` ·
`BrandNameRequired` · `CategorySelfParent`; import/author/publisher kodları temizlenir.
