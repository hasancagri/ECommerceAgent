# Catalog Domain Lab Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** nopCommerce Catalog'un generik keşif-marketplace'ine değer katan kavramlarını, ECommerceAgent'a port-edilebilir **saf DDD domain** olarak (altyapısız) kanıtla.

**Architecture:** Ayrı repo `~/dev/CatalogDomainLab`, tek domain class library + xUnit/Shouldly test projesi. EF/Marten/Wolverine/REST YOK — yalnız zengin aggregate + VO + invariant + Result + test. EC domain tabanı (`AggregateRoot`/`ResultDomain`/`MessageItem`) birebir kopyalanır, böylece iş-2 port = kopyala-yapıştır. Varyant yolu B: `ProductVariant` ayrı AggregateRoot, Grouped `Product` denormalize `SalableVariantCount` taşır (EC StockCount-kopya deseni).

**Tech Stack:** .NET 10 (`Nullable`+`ImplicitUsings` açık), xUnit, Shouldly. Hiçbir dış paket/altyapı yok.

**Spec:** `docs/superpowers/specs/2026-11-26-nop-catalog-domain-lab-design.md`

## Global Constraints

- **Saf domain, sıfır altyapı:** EF/Marten/Wolverine/REST/Aspire eklenmez. Yalnız domain + test.
- **Kitap-agnostik:** hiçbir kitap-DNA'sı (ISBN-anlamlı Gtin, PageCount, Binding, BookTaxonomy, WorkKey, Author, okuma-sayaçları) sandbox'a GİRMEZ.
- **EC konvansiyonları (port hedefi):** aggregate `: AggregateRoot` (Id+denetim tabanı); VO = `record` + private ctor + statik `Create`; davranış/fabrika `ResultDomain`/`ResultDomain<T>` döner (void mutator dahil); invariant aggregate içinde (koleksiyon private, okuma `IReadOnlyList`, mutasyon aggregate metodundan); enum aggregate dosyasında (ayrı dosya yok); aggregate başına VO'lar tek `<Aggregate>/ValueObjects/<Aggregate>ValueObjects.cs`.
- **Hata kodu = sabit:** `MessageItem.Code` serbest metin değil, `CatalogLabResourceConstants` sabiti.
- **Test adı = `Method_Condition_Outcome`** (üç segment, İngilizce PascalCase, `_` ayraç; ilk segment = test edilen metot birebir).
- **Test-first (İlke VI):** her aggregate metodu/VO önce testiyle yazılır.
- **Money tek-para:** `Currency` default `"TRY"`; multi-currency yok.

## Review Focus

- **Grouped product, sıfır satılabilir varyant** → `IsSalable == false` (fiyat/stok Product'ta yok). Task 9 (`Product.Create` Grouped `Price==null`) + Task 10 (`SetSalableVariantCount(0)` → IsSalable false).
- **Negatif/sıfır fiyat** → `Money.Create` null; `SetPrice`/variant guard reddeder. Task 2 (`Create_NegativeAmount_ReturnsNull`) + Task 8/9 SetPrice guard testi.
- **Yanlış tip davranışı** (Simple'a varyant-stok, Grouped'a doğrudan fiyat) → guard. Task 9 (`SetSalableVariantCount` yalnız Grouped; `SetPrice`/`SetStockCount` yalnız Simple) testleri.
- **Category self-parent** (`ParentCategoryId == Id`) → red. Task 6 (`SetParent_SelfReference_ReturnsError`).
- **Tekrarlı üyelik** (aynı kategori/tag/facet değeri iki kez) → idempotent, çift satır yok. Task 10 (`AddCategory_Duplicate_NoDuplicateEntry`).

---

### Task 1: Proje iskeleti + EC domain tabanı

**Files:**
- Create: `~/dev/CatalogDomainLab/CatalogDomainLab.sln`
- Create: `~/dev/CatalogDomainLab/src/CatalogDomainLab.Domain/CatalogDomainLab.Domain.csproj`
- Create: `~/dev/CatalogDomainLab/src/CatalogDomainLab.Domain/Common/AggregateRoot.cs`
- Create: `~/dev/CatalogDomainLab/src/CatalogDomainLab.Domain/Common/MessageItem.cs`
- Create: `~/dev/CatalogDomainLab/src/CatalogDomainLab.Domain/Common/ResultDomain.cs`
- Create: `~/dev/CatalogDomainLab/src/CatalogDomainLab.Domain/Common/GlobalUsings.cs`
- Create: `~/dev/CatalogDomainLab/tests/CatalogDomainLab.Domain.Tests/CatalogDomainLab.Domain.Tests.csproj`
- Create: `~/dev/CatalogDomainLab/tests/CatalogDomainLab.Domain.Tests/GlobalUsings.cs`
- Test: `~/dev/CatalogDomainLab/tests/CatalogDomainLab.Domain.Tests/BaseTypesTests.cs`

**Interfaces:**
- Produces (EC'den birebir aynalanır — port sadakati):
  - `abstract class AggregateRoot` namespace `CatalogDomainLab.Domain.Common`: `Guid Id` (ctor `Guid.NewGuid()`), `DateTime CreatedTime` (ctor `DateTime.UtcNow`), `DateTime? UpdatedTime`, `DateTime? DeletedTime`, `bool IsActive`(ctor true), `bool IsDeleted`(ctor false); protected ctor.
  - `class MessageItem`: `string? Property`, `string? Table`, `string? Code`, `List<string> Params` (ctor boş liste).
  - `class ResultDomain`: static `Ok()`, `Error()`, `Error(MessageItem)`, `Error(List<MessageItem>)`; `bool IsSuccess`, `List<MessageItem>? Messages`. `class ResultDomain<T>`: aynısı + `T? Data`, `Ok(T data)`. (EC `BaseResultModel`'in JSON-attribute'ları ve `LocalizedMessages` DÜŞÜRÜLÜR — altyapı yok; `IsSuccess`+`Messages` doğrudan `ResultDomain`/`ResultDomain<T>` üstünde.)

- [ ] **Step 1: Scaffold** — `dotnet new classlib -n CatalogDomainLab.Domain -o src/CatalogDomainLab.Domain --framework net10.0`; `dotnet new xunit -n CatalogDomainLab.Domain.Tests -o tests/CatalogDomainLab.Domain.Tests --framework net10.0`; `dotnet new sln -n CatalogDomainLab`; her iki projeyi sln'e ekle; Tests → Domain referansı; Tests'e Shouldly ekle. Her iki `.csproj`'a `<Nullable>enable</Nullable>` + `<ImplicitUsings>enable</ImplicitUsings>`. İki `GlobalUsings.cs`: Domain → `global using CatalogDomainLab.Domain.Common;`; Tests → `global using Shouldly; global using Xunit; global using CatalogDomainLab.Domain.Common;`.
- [ ] **Step 2: Write base types** — `AggregateRoot.cs`/`MessageItem.cs`/`ResultDomain.cs`'i yukarıdaki imzayla yaz (EC `src/others/Common` karşılıklarından, JSON/localization kırpılı).
- [ ] **Step 3: Write smoke test** (`BaseTypesTests.cs`)

```csharp
public class BaseTypesTests
{
    [Fact]
    public void Ok_NoArgs_SetsSuccessTrue() => ResultDomain.Ok().IsSuccess.ShouldBeTrue();

    [Fact]
    public void Error_WithMessage_SetsSuccessFalseAndCarriesCode()
    {
        var r = ResultDomain.Error(new MessageItem { Code = "X" });
        r.IsSuccess.ShouldBeFalse();
        r.Messages!.Single().Code.ShouldBe("X");
    }
}
```

- [ ] **Step 4: Build + test** — `dotnet build` → 0 hata; `dotnet test` → PASS.
- [ ] **Step 5: Commit** — `git init` + `chore: scaffold domain lab + EC base types`.

---

### Task 2: Çekirdek VO'lar — Money, Sku, Gtin

**Files:**
- Create: `src/CatalogDomainLab.Domain/Catalog/SharedValueObjects.cs` (lab-geneli paylaşılan VO'lar)
- Create: `src/CatalogDomainLab.Domain/Catalog/CatalogLabResourceConstants.cs`
- Test: `tests/CatalogDomainLab.Domain.Tests/MoneyTests.cs`, `SkuTests.cs`

**Interfaces:**
- Produces:
  - `record Money { decimal Amount; string Currency; }` private ctor; `static Money? Create(decimal amount, string currency = "TRY")` (amount<0 → null); `static Money Zero(string currency = "TRY")`.
  - `record Sku { string Value; }` private ctor; `static Sku? Create(string value)` (boş/whitespace → null; trim).
  - `record Gtin { string Value; }` aynı desen (nullable kullanım çağıranda).
  - `static class CatalogLabResourceConstants` — bu task'ta boş kabuk; sonraki task'lar kod sabiti ekler.

- [ ] **Step 1: Write failing tests** — `MoneyTests`: `Create_PositiveAmount_SetsAmountAndDefaultCurrency`, `Create_NegativeAmount_ReturnsNull`, `Zero_NoArgs_HasZeroAmount`. `SkuTests`: `Create_NonEmpty_TrimsAndSets`, `Create_Whitespace_ReturnsNull`.
- [ ] **Step 2: Run → FAIL** — `dotnet test --filter "MoneyTests|SkuTests"`.
- [ ] **Step 3: Implement** Money/Sku/Gtin `SharedValueObjects.cs`'te (EC Money birebir; Sku/Gtin aynı guard deseni).
- [ ] **Step 4: Run → PASS** + `dotnet build` 0 hata.
- [ ] **Step 5: Commit** — `feat: Money/Sku/Gtin value objects`.

---

### Task 3: Dimensions VO + ölçü birimi enum'ları (R3)

**Files:**
- Modify: `src/CatalogDomainLab.Domain/Catalog/SharedValueObjects.cs`
- Test: `tests/CatalogDomainLab.Domain.Tests/DimensionsTests.cs`

**Interfaces:**
- Consumes: — (yalnız enum).
- Produces:
  - `enum WeightUnit { Gram, Kilogram }`, `enum LengthUnit { Millimeter, Centimeter, Meter }` (SharedValueObjects.cs içinde).
  - `record Dimensions { decimal Weight; WeightUnit WeightUnit; decimal Width; decimal Height; decimal Length; LengthUnit LengthUnit; }` private ctor; `static ResultDomain<Dimensions> Create(decimal weight, WeightUnit wu, decimal width, decimal height, decimal length, LengthUnit lu)` — herhangi biri < 0 → `Error`.

- [ ] **Step 1: Write failing tests** — `Create_AllNonNegative_SetsAllFields`, `Create_NegativeWeight_ReturnsError`, `Create_NegativeLength_ReturnsError`.
- [ ] **Step 2: Run → FAIL**.
- [ ] **Step 3: Implement** Dimensions + enum'lar; guard için `CatalogLabResourceConstants.NegativeDimension` sabiti ekle.
- [ ] **Step 4: Run → PASS** + build.
- [ ] **Step 5: Commit** — `feat: Dimensions VO + measure unit enums`.

---

### Task 4: Brand aggregate

**Files:**
- Create: `src/CatalogDomainLab.Domain/Catalog/Brand/Brand.cs`
- Test: `tests/CatalogDomainLab.Domain.Tests/BrandTests.cs`

**Interfaces:**
- Produces: `class Brand : AggregateRoot` — `string Name` (private set), `string Description` (private set, default ""); `static ResultDomain<Brand> Create(string name, string description = "")` (name boş → Error); `ResultDomain Rename(string name)` (boş → Error).

- [ ] **Step 1: Write failing tests** — `Create_NonEmptyName_SetsName`, `Create_EmptyName_ReturnsError`, `Rename_NonEmpty_UpdatesName`, `Rename_Empty_ReturnsError`.
- [ ] **Step 2: Run → FAIL**.
- [ ] **Step 3: Implement** Brand; kod sabiti `CatalogLabResourceConstants.BrandNameRequired`.
- [ ] **Step 4: Run → PASS** + build.
- [ ] **Step 5: Commit** — `feat: Brand aggregate`.

---

### Task 5: SpecificationAttribute + ProductAttribute (sözlük aggregate'leri)

**Files:**
- Create: `src/CatalogDomainLab.Domain/Catalog/SpecificationAttribute/SpecificationAttribute.cs`
- Create: `src/CatalogDomainLab.Domain/Catalog/ProductAttribute/ProductAttribute.cs`
- Test: `tests/CatalogDomainLab.Domain.Tests/SpecificationAttributeTests.cs`, `ProductAttributeTests.cs`

**Interfaces:**
- Produces:
  - `class SpecificationAttribute : AggregateRoot` — `string Name` (private set), `bool AllowFiltering` (private set), `IReadOnlyList<string> Options` (private `_options`); `static ResultDomain<SpecificationAttribute> Create(string name, bool allowFiltering)` (name boş → Error); `ResultDomain AddOption(string value)` (boş → Error; var olan → Error dup).
  - `class ProductAttribute : AggregateRoot` — `string Name` (private set), `IReadOnlyList<string> Values` (private `_values`); `static ResultDomain<ProductAttribute> Create(string name)`; `ResultDomain AddValue(string value)` (boş/dup → Error).

- [ ] **Step 1: Write failing tests** — her iki: `Create_EmptyName_ReturnsError`, `AddOption/AddValue_New_AppendsToList`, `AddOption/AddValue_Duplicate_ReturnsError`, `AddOption_Empty_ReturnsError`. Spec ayrıca `Create_WithAllowFiltering_SetsFlag`.
- [ ] **Step 2: Run → FAIL**.
- [ ] **Step 3: Implement** ikisini; sabitler `SpecAttributeNameRequired`/`OptionDuplicate`/`AttributeNameRequired`/`ValueDuplicate`.
- [ ] **Step 4: Run → PASS** + build.
- [ ] **Step 5: Commit** — `feat: SpecificationAttribute + ProductAttribute dictionaries`.

---

### Task 6: Category aggregate (ağaç)

**Files:**
- Create: `src/CatalogDomainLab.Domain/Catalog/Category/Category.cs`
- Test: `tests/CatalogDomainLab.Domain.Tests/CategoryTests.cs`

**Interfaces:**
- Produces: `class Category : AggregateRoot` — `string Name` (private set), `string Description` (private set, ""), `Guid? ParentCategoryId` (private set; null = kök), `int DisplayOrder` (private set); `static ResultDomain<Category> Create(string name, Guid? parentCategoryId = null, int displayOrder = 0)` (name boş → Error); `ResultDomain SetParent(Guid? parentCategoryId)` (`parentCategoryId == Id` → Error self-ref; çapraz-düğüm döngü tespiti domain-service/port işi, not düş).

- [ ] **Step 1: Write failing tests** — `Create_NullParent_IsRoot`, `Create_EmptyName_ReturnsError`, `SetParent_ValidId_UpdatesParent`, `SetParent_SelfReference_ReturnsError`.
- [ ] **Step 2: Run → FAIL**.
- [ ] **Step 3: Implement** Category; self-ref sabiti `CategorySelfParent`. Çapraz-düğüm döngü guard'ı için XML-doc remark: "tam döngü tespiti port-zamanı domain-service".
- [ ] **Step 4: Run → PASS** + build.
- [ ] **Step 5: Commit** — `feat: Category aggregate (tree)`.

---

### Task 7: Varyant/facet referans VO'ları (R2)

**Files:**
- Modify: `src/CatalogDomainLab.Domain/Catalog/SharedValueObjects.cs`
- Test: `tests/CatalogDomainLab.Domain.Tests/VariantCombinationTests.cs`

**Interfaces:**
- Produces:
  - `record AttributeValuePair { Guid ProductAttributeId; string Value; }` private ctor; `static AttributeValuePair? Create(Guid attributeId, string value)` (value boş → null).
  - `record VariantCombination { IReadOnlyList<AttributeValuePair> Pairs; }` private ctor; `static ResultDomain<VariantCombination> Create(IEnumerable<AttributeValuePair> pairs)` (boş liste → Error; aynı `ProductAttributeId` iki kez → Error). **Opak ref:** sözlüğe karşı kanonikleştirme YOK (R2 — port-zamanı).
  - `record SpecificationValueRef { Guid SpecificationAttributeId; string OptionValue; }` private ctor; `static SpecificationValueRef? Create(Guid specId, string optionValue)` (boş → null).

- [ ] **Step 1: Write failing tests** — `Create_DistinctPairs_SetsPairs`, `Create_Empty_ReturnsError`, `Create_DuplicateAttributeId_ReturnsError`; `AttributeValuePair`: `Create_EmptyValue_ReturnsNull`.
- [ ] **Step 2: Run → FAIL**.
- [ ] **Step 3: Implement**; sabitler `VariantCombinationEmpty`/`VariantCombinationDuplicateAttribute`.
- [ ] **Step 4: Run → PASS** + build.
- [ ] **Step 5: Commit** — `feat: VariantCombination + SpecificationValueRef VOs`.

---

### Task 8: ProductVariant aggregate (yol B)

**Files:**
- Create: `src/CatalogDomainLab.Domain/Catalog/ProductVariant/ProductVariant.cs`
- Test: `tests/CatalogDomainLab.Domain.Tests/ProductVariantTests.cs`

**Interfaces:**
- Consumes: `Sku`, `Money` (Task 2), `VariantCombination` (Task 7).
- Produces: `class ProductVariant : AggregateRoot` — `Guid ProductId` (private set), `Sku Sku` (private set), `Money? Price` (private set), `int StockCount` (private set), `VariantCombination Combination` (private set); `bool IsSalable => Price is { Amount: > 0 } && StockCount > 0`; `static ResultDomain<ProductVariant> Create(Guid productId, Sku sku, VariantCombination combination, Money? price = null, int stockCount = 0)` (stockCount<0 → Error); `ResultDomain SetPrice(Money price)` (Amount<=0 → Error); `ResultDomain SetStockCount(int count)` (count<0 → Error).

- [ ] **Step 1: Write failing tests** — `Create_ValidWithoutPrice_NotSalable`, `Create_NegativeStock_ReturnsError`, `SetPrice_Positive_MakesSalableWhenStocked`, `SetPrice_Zero_ReturnsError`, `SetStockCount_Negative_ReturnsError`, `IsSalable_PricedAndStocked_ReturnsTrue`.
- [ ] **Step 2: Run → FAIL**.
- [ ] **Step 3: Implement**; sabitler `NegativeStock`/`NonPositivePrice`.
- [ ] **Step 4: Run → PASS** + build.
- [ ] **Step 5: Commit** — `feat: ProductVariant aggregate (variant path B)`.

---

### Task 9: Product aggregate — çekirdek (tip, fiyat, stok, IsSalable)

**Files:**
- Create: `src/CatalogDomainLab.Domain/Catalog/Product/Product.cs`
- Test: `tests/CatalogDomainLab.Domain.Tests/ProductCoreTests.cs`

**Interfaces:**
- Consumes: `Money`, `Sku`, `Gtin` (Task 2), `Dimensions` (Task 3).
- Produces: `class Product : AggregateRoot` (`enum ProductType { Simple, Grouped }` aynı dosyada) — `string Name`, `string ShortDescription`, `string FullDescription`, `Sku? Sku`, `Gtin? Gtin`, `Guid? BrandId`, `ProductType Type`, `Dimensions? Dimensions`, `Money? Price` (Simple), `int StockCount` (Simple), `int SalableVariantCount` (Grouped, R1) — hepsi private set.
  - `static ResultDomain<Product> CreateSimple(string name, Money? price = null, int stockCount = 0)` (name boş → Error; stock<0 → Error).
  - `static ResultDomain<Product> CreateGrouped(string name)` (name boş → Error; `Price` null kalır, `StockCount` 0).
  - `ResultDomain SetPrice(Money price)` — yalnız `Simple` (Grouped → Error `PriceOnGroupedProduct`); Amount<=0 → Error.
  - `ResultDomain SetStockCount(int count)` — yalnız `Simple`; count<0 → Error.
  - `ResultDomain SetSalableVariantCount(int count)` — yalnız `Grouped` (Simple → Error `VariantCountOnSimpleProduct`); count<0 → Error.
  - `ResultDomain SetDimensions(Dimensions dimensions)`.
  - `bool IsSalable` — `Simple` → `Price is { Amount: > 0 } && StockCount > 0`; `Grouped` → `SalableVariantCount > 0`.

- [ ] **Step 1: Write failing tests** — `CreateSimple_PricedAndStocked_IsSalable`, `CreateSimple_NoPrice_NotSalable`, `CreateGrouped_New_NotSalableUntilVariantCount`, `SetSalableVariantCount_Positive_MakesGroupedSalable`, `SetSalableVariantCount_OnSimple_ReturnsError`, `SetPrice_OnGrouped_ReturnsError`, `SetPrice_Zero_ReturnsError`, `SetStockCount_OnGrouped_ReturnsError`.
- [ ] **Step 2: Run → FAIL**.
- [ ] **Step 3: Implement** Product çekirdek; sabitler `ProductNameRequired`/`PriceOnGroupedProduct`/`VariantCountOnSimpleProduct`/`NonPositivePrice`/`NegativeStock`.
- [ ] **Step 4: Run → PASS** + build.
- [ ] **Step 5: Commit** — `feat: Product aggregate core (type/price/stock/IsSalable)`.

---

### Task 10: Product aggregate — ilişkiler (kategori, facet, tag, related/crosssell)

**Files:**
- Modify: `src/CatalogDomainLab.Domain/Catalog/Product/Product.cs`
- Test: `tests/CatalogDomainLab.Domain.Tests/ProductAssociationsTests.cs`

**Interfaces:**
- Consumes: `SpecificationValueRef` (Task 7); `Product` (Task 9).
- Produces (Product'a ek, hepsi private koleksiyon + `IReadOnlyList` okuma, mutasyon idempotent):
  - `IReadOnlyList<Guid> CategoryIds` + `ResultDomain AddCategory(Guid categoryId)` (dup → no-op Ok, çift satır yok) + `ResultDomain RemoveCategory(Guid categoryId)`.
  - `IReadOnlyList<SpecificationValueRef> Facets` + `ResultDomain AddFacetValue(SpecificationValueRef value)` (aynı spec+option dup → no-op Ok).
  - `IReadOnlyList<string> Tags` + `ResultDomain AddTag(string tag)` (boş → Error; dup → no-op Ok).
  - `IReadOnlyList<Guid> RelatedProductIds` + `ResultDomain AddRelated(Guid productId)` (`productId == Id` → Error self; dup → no-op Ok).
  - `IReadOnlyList<Guid> CrossSellProductIds` + `ResultDomain AddCrossSell(Guid productId)` (self → Error; dup → no-op Ok).

- [ ] **Step 1: Write failing tests** — `AddCategory_New_AppendsId`, `AddCategory_Duplicate_NoDuplicateEntry`, `RemoveCategory_Existing_Removes`, `AddFacetValue_Duplicate_NoDuplicateEntry`, `AddTag_Empty_ReturnsError`, `AddRelated_SelfReference_ReturnsError`, `AddCrossSell_Duplicate_NoDuplicateEntry`.
- [ ] **Step 2: Run → FAIL**.
- [ ] **Step 3: Implement** ilişki metotları + koleksiyonlar; sabitler `TagRequired`/`SelfRelation`.
- [ ] **Step 4: Run → PASS** + build; **tüm suite** `dotnet test` yeşil.
- [ ] **Step 5: Commit** — `feat: Product associations (category/facet/tag/related/cross-sell)`.

---

### Task 11: Lab README + model haritası

**Files:**
- Create: `~/dev/CatalogDomainLab/README.md`

- [ ] **Step 1: Write README** — ne olduğu (saf DDD domain lab, nop damıtımı), aggregate listesi (tek-satır), yol B + R1-R4 kararları özeti, "port hedefi = ECommerceAgent Catalog" notu, çalıştırma (`dotnet test`). Spec'e link.
- [ ] **Step 2: Commit** — `docs: lab README + model map`.
