# Son Gezdiğim Kitaplar Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Login kullanıcının gezdiği kitapları ana sayfa alt şeridinde göster (Kitapyurdu "Son Gezdiğiniz Ürünler" gibi).

**Architecture:** `library` BC'ye ilk REST yüzeyi. Kitap detayı açılınca frontend künye-snapshot'lı `POST /viewed` atar (yaklaşım A — sıfır BC-arası çağrı); `UserBookView` idempotent-upsert read-model olarak saklanır (Id = `{userId:N}:{productId:N}`, `UserPurchase` deseni); ana sayfa `GET /viewed` ile en yeni 20'yi çeker. Login şart, anonim 401.

**Tech Stack:** .NET 10, Marten (Postgres doc store, Newtonsoft), Wolverine (`IMessageBus`), Minimal API, YARP gateway; React + Vite + TypeScript (ECommerceWeb), react-oidc-context.

**Spec:** `docs/superpowers/specs/2026-11-26-son-gezdigim-kitaplar-design.md`

## Global Constraints
- Paket sürümleri yalnız `Directory.Packages.props` (CPM); `.csproj` sürümsüz.
- `IConfiguration`'dan doğrudan okuma YASAK (Options pattern); **istisna:** bootstrap `IdentityOption` okuması (personalization 013 emsali aynen).
- Wolverine `*Consumers`/ad-son-eki-dışı handler taranmaz → gerekirse `opts.Discovery.IncludeType`. (Bu dilimde yeni consumer YOK; command/query handler'ları `Handler` son-ekli → taranır.)
- InvariantGlobalization global → Marten tablo adı ı sorunu yok, `DocumentAlias` gereksiz.
- VSA: feature = tek static class (record + `Response` + `Handler`); endpoint = Minimal API; handler `FeatureResultModel`/`FeatureObjectResultModel<T>` döner (statik fabrika).
- Pure domain (İlke VI) test-first; handler/endpoint/React test-sonra / Aspire canlı doğrulama (Marten/RabbitMQ yolları unit test edilmez).

## Review Focus
- **Aynı kitabı tekrar gezme** → tek satır, `ViewedAt` güncellenir (deterministik Id ile upsert). Task 1 KeyFor testi + Task 2 canlı doğrulama.
- **20'den fazla gezilen** → şerit en yeni 20, eski düşer. Task 2 query LINQ (`OrderByDescending(ViewedAt).Take(20)`), canlı doğrulama.
- **Anonim / token-yok** → 401, hiç kayıt yok; frontend anonimse hiç çağırmaz. Task 3 (endpoint `RequireAuthorization` + `currentUser.Id == Guid.Empty` guard) + Task 6.
- **`CoverUrl` null** (kapaksız kitap) → kayıt+şerit kartı bozulmaz (kapak placeholder). Task 1 model `string?` + Task 7 render.
- **Kayıt isteği başarısız** (detay sayfasında) → sayfa bozulmaz (ateşle-unut, hata yutar). Task 6.

---

### Task 1: `UserBookView` read-model

**Files:**
- Create: `src/services/library/Library.Api/Domains/UserBookView/UserBookView.cs`
- Modify: `src/services/library/Library.Api/Extensions/MartenExtensions.cs` (şema index)
- Test: `tests/Library.Api.Tests/UserBookViewTests.cs`

**Interfaces:**
- Produces: `UserBookView` (plain read-model, `UserPurchase` deseni). `static string KeyFor(Guid userId, Guid productId)`; `static UserBookView Create(Guid userId, Guid productId, string title, string author, string? coverUrl, string isbn, DateTimeOffset viewedAt)`. Get-only public prop'lar: `Id` (string), `UserId`, `ProductId`, `Title`, `Author`, `CoverUrl` (string?), `Isbn`, `ViewedAt` (DateTimeOffset); private parametresiz ctor (Marten).

- [ ] **Step 1: Write the failing tests** (`tests/Library.Api.Tests/UserBookViewTests.cs`)

```csharp
public class UserBookViewTests
{
    [Fact]
    public void KeyFor_SameUserAndProduct_ReturnsStableDeterministicId()
    {
        var u = Guid.NewGuid(); var p = Guid.NewGuid();
        UserBookView.KeyFor(u, p).ShouldBe($"{u:N}:{p:N}");
        UserBookView.KeyFor(u, p).ShouldBe(UserBookView.KeyFor(u, p));  // dedup çapası
    }

    [Fact]
    public void Create_WithSnapshot_SetsAllFieldsAndKeyedId()
    {
        var u = Guid.NewGuid(); var p = Guid.NewGuid();
        var at = DateTimeOffset.UnixEpoch;
        var v = UserBookView.Create(u, p, "1984", "George Orwell", null, "9789750719387", at);
        v.Id.ShouldBe(UserBookView.KeyFor(u, p));
        v.UserId.ShouldBe(u); v.ProductId.ShouldBe(p);
        v.Title.ShouldBe("1984"); v.Author.ShouldBe("George Orwell");
        v.CoverUrl.ShouldBeNull(); v.Isbn.ShouldBe("9789750719387"); v.ViewedAt.ShouldBe(at);
    }
}
```

- [ ] **Step 2: Run tests, verify fail** — `dotnet test tests/Library.Api.Tests/Library.Api.Tests.csproj --filter UserBookViewTests` → FAIL (`UserBookView` yok).
- [ ] **Step 3: Implement `UserBookView`** in the create path above — `UserPurchase.cs` desenini birebir izle (plain class, private ctor, static `KeyFor` + `Create`). Alanları Interfaces bloğundaki imzaya göre.
- [ ] **Step 4: Add Marten index** — `MartenExtensions.cs`'te `opts.Schema.For<UserPurchase>()...` komşusuna: `opts.Schema.For<Library.Api.Domains.UserBookView.UserBookView>().Index(x => x.UserId);`
- [ ] **Step 5: Run tests, verify pass** — aynı filtre → PASS; `dotnet build` → 0 hata.
- [ ] **Step 6: Commit** — `feat(library): UserBookView read-model + Marten index`

---

### Task 2: RecordView command + GetRecentlyViewed query

**Files:**
- Create: `src/services/library/Library.Api/Domains/UserBookView/Features/Commands/RecordView.cs`
- Create: `src/services/library/Library.Api/Domains/UserBookView/Features/Queries/GetRecentlyViewed.cs`

**Interfaces:**
- Consumes: `UserBookView` (Task 1).
- Produces:
  - `RecordView.RecordViewCommand(Guid UserId, Guid ProductId, string Title, string Author, string? CoverUrl, string Isbn)` → `Handler.Handle(... IDocumentSession, CancellationToken) : Task<FeatureResultModel>`.
  - `GetRecentlyViewed.GetRecentlyViewedQuery(Guid UserId)` → `Handler.Handle(... IQuerySession, CancellationToken) : Task<FeatureObjectResultModel<GetRecentlyViewed.RecentlyViewedResponse>>`; `RecentlyViewedResponse { List<Item> Data }`, `record Item(Guid ProductId, string Title, string Author, string? CoverUrl, string Isbn, DateTimeOffset ViewedAt)`.

- [ ] **Step 1: Implement `RecordView`** — `ClearSearchHistory` command desenini izle (static class + record + `Handler`). Gövde: `session.Store(UserBookView.Create(cmd.UserId, cmd.ProductId, cmd.Title, cmd.Author, cmd.CoverUrl, cmd.Isbn, DateTimeOffset.UtcNow)); await session.SaveChangesAsync(ct); return FeatureResultModel.Ok();` (deterministik Id → tekrar gezme aynı satırı günceller).
- [ ] **Step 2: Implement `GetRecentlyViewed`** — `GetSearchHistory` query desenini izle. Gövde: `session.Query<UserBookView>().Where(x => x.UserId == q.UserId).OrderByDescending(x => x.ViewedAt).Take(20).ToListAsync(ct)` → `Item`'a projeksiyon → `FeatureObjectResultModel<...>.Ok(response)`.
- [ ] **Step 3: Build** — `dotnet build` → 0 hata. (Marten yolu unit test edilmez; davranış Task 8 canlı doğrulamada.)
- [ ] **Step 4: Commit** — `feat(library): RecordView + GetRecentlyViewed slices`

---

### Task 3: Library REST auth + endpoint extension + Program wiring

**Files:**
- Create: `src/services/library/Library.Api/Domains/UserBookView/UserBookViewEndpointExtension.cs`
- Modify: `src/services/library/Library.Api/Program.cs`
- Modify: `src/services/library/Library.Api/appsettings.json` (IdentityOption:Address — personalization emsaliyle aynı issuer)

**Interfaces:**
- Consumes: `RecordView`, `GetRecentlyViewed` (Task 2); `ICurrentUser` (Common.Auths).
- Produces: `MapUserBookViewEndpoints(this IEndpointRouteBuilder)` → grup `/api/library/v1/viewed` `.RequireAuthorization()`; `POST ""` (gövde record), `GET ""`.

- [ ] **Step 1: Switch library auth to SPA-compatible inline JWT** — `Program.cs`'te `AddAuthenticationAndAuthorizationExtension(...)` çağrısını personalization `Program.cs:14-31` inline JWT bloğuyla DEĞİŞTİR (`IdentityOption` oku → `AddJwtBearer`, `ValidateAudience=false`, `MapInboundClaims=false`, issuer/imza/süre doğrula) + `AddAuthorization()` + `AddTransient<ICurrentUser, CurrentUser>()`. (SPA access-token audience taşımaz; Common `ValidateAudience=true` reddeder.)
- [ ] **Step 2: Implement endpoint extension** — `SearchHistoryEndpointExtension` desenini izle. `POST ""`: `[FromBody]` record (productId+title+author+coverUrl+isbn), `currentUser.Load(http.User)`, `Id==Guid.Empty→Unauthorized`, `bus.InvokeAsync<FeatureResultModel>(new RecordView.RecordViewCommand(currentUser.Id, ...))`, `IsSuccess?Ok:BadRequest`. `GET ""`: `bus.InvokeAsync<FeatureObjectResultModel<...>>(new GetRecentlyViewedQuery(currentUser.Id))` → `Ok(result.Data)`.
- [ ] **Step 3: Wire in Program.cs** — `app.UseAuthentication()/UseAuthorization()` sonrası, `MapMcp` civarında: `app.MapUserBookViewEndpoints();`
- [ ] **Step 4: Build** — `dotnet build` → 0 hata.
- [ ] **Step 5: Commit** — `feat(library): /viewed REST endpoints + SPA JWT auth`

---

### Task 4: Gateway route

**Files:**
- Modify: `src/others/Gateway/appsettings.json`

- [ ] **Step 1: Add route + cluster** — `Routes`'a `"library": { "ClusterId": "library", "Match": { "Path": "/api/library/{**catch-all}" } }`; `Clusters`'a `"library": { "Destinations": { "library": { "Address": "http://library-api" } } }`. (AppHost'ta servis adı `library-api` olduğunu doğrula; personalization emsaliyle aynı.)
- [ ] **Step 2: Commit** — `feat(gateway): /api/library/** rotası`

---

### Task 5: React library API client

**Files:**
- Create: `ECommerceWeb/src/api/library.ts`

**Interfaces:**
- Produces: `recordView(token, b: { productId: string; title: string; author: string; coverUrl: string | null; isbn: string }): Promise<void>` (POST, hata fırlatır); `getRecentlyViewed(token): Promise<RecentlyViewedItem[]>` (GET); `interface RecentlyViewedItem { productId; title; author; coverUrl: string|null; isbn; viewedAt }`.

- [ ] **Step 1: Implement client** — `src/api/personalization.ts` desenini izle (BASE = `VITE_API_BASE_URL ?? ''`, `ROOT='/api/library/v1/viewed'`, `authHeaders(token)` bearer). `recordView` = POST JSON gövde; `getRecentlyViewed` = GET → `.json()`.
- [ ] **Step 2: Typecheck** — `npx tsc -b` → exit 0.
- [ ] **Step 3: Commit** — `feat(web): library api client (recently viewed)`

---

### Task 6: BookDetail kayıt (ateşle-unut)

**Files:**
- Modify: `ECommerceWeb/src/pages/BookDetail.tsx`

**Interfaces:**
- Consumes: `recordView` (Task 5); `useAuthSession` (`isAuthenticated`, `accessToken`); yüklü kitap DTO'su (id/title/author/cover/isbn mevcut).

- [ ] **Step 1: Record view on load** — kitap başarıyla yüklendiğinde + `isAuthenticated && accessToken` ise `useEffect` içinde `recordView(accessToken, {...}).catch(() => {})` (ateşle-unut; hata sayfayı bozmaz; anonimse HİÇ çağırma). Bağımlılık: kitap kimliği/isbn.
- [ ] **Step 2: Typecheck** — `npx tsc -b` → exit 0.
- [ ] **Step 3: Commit** — `feat(web): BookDetail son-gezilen kaydı`

---

### Task 7: DiscoverWelcome alt şerit

**Files:**
- Modify: `ECommerceWeb/src/pages/DiscoverWelcome.tsx`
- (Opsiyonel) Create: `ECommerceWeb/src/components/RecentlyViewedStrip.tsx`

**Interfaces:**
- Consumes: `getRecentlyViewed` (Task 5); `useAuthSession`.

- [ ] **Step 1: Implement strip** — `PersonalShelf` desenini izle (login-kapılı; anonim/boş/hata → render YOK, sessiz). Authenticated → `getRecentlyViewed`, yatay kapaklı kartlar, başlık "Son Gezdiğim Kitaplar". Kart linki `/kitap/{slugify(title)}-{isbn}` (`slugify` catalog.ts'te). `CoverUrl` null → placeholder (`BookThumb`). Sayfanın **altına** yerleştir.
- [ ] **Step 2: Typecheck** — `npx tsc -b` → exit 0.
- [ ] **Step 3: Commit** — `feat(web): ana sayfa Son Gezdiğim Kitaplar şeridi`

---

### Task 8: Uçtan-uca canlı doğrulama (Aspire + React)

- [ ] **Step 1:** Aspire AppHost + React ayakta (`dotnet run --project src/aspire/AppHost/AppHost.csproj`, `npm run dev`).
- [ ] **Step 2:** Login ol → bir kitap detayı aç → ana sayfaya dön → şeritte o kitap görünmeli. Network: `POST /api/library/v1/viewed` 200, `GET` 200.
- [ ] **Step 3:** Aynı kitabı tekrar aç → şeritte **tek** satır, en başa taşınır (dedup + viewedAt). 20+ farklı kitap gez → şerit 20 ile sınırlı, en eski düşer.
- [ ] **Step 4:** Logout → şerit kaybolur (anonim render yok); anonimken detay aç → `POST` ÇAĞRILMAZ (network boş).
- [ ] **Step 5:** ScoutAgent `/mcp` (get_my_library) hâlâ çalışıyor mu doğrula (auth değişimi kırmadı).
