namespace Catalog.Api.Extensions;

// Catalog kalıcılık kurulumu: Marten (Postgres document store) + aggregate şemaları/index'leri +
// Wolverine entegrasyonu. Program.cs orkestrasyon dışı tutulur (yükseklik ayrımı).
public static class MartenExtensions
{
    public static WebApplicationBuilder AddCatalogMarten(this WebApplicationBuilder builder)
    {
        var catalogDb = builder.Configuration.GetConnectionString("catalogDb")!;

        // 011: hibrit arama ham-SQL yürütücüsü (ParadeDB @@@ / <=>) Marten'in LINQ'inden geçmez →
        // kendi NpgsqlDataSource'u (ayrı pool; Marten'inkini bozmaz). Arama şema DDL'i de buradan kurulur.
        builder.Services.AddSingleton(NpgsqlDataSource.Create(catalogDb));

        builder.Services.AddMarten(opts =>
            {
                opts.DatabaseSchemaName = SchemaConstants.CatalogSchemaName;
                opts.Connection(catalogDb);
                opts.UseNewtonsoftForSerialization(
                    nonPublicMembersStorage: NonPublicMembersStorage.NonPublicSetters,
                    configure: s =>
                    {
                        s.ConstructorHandling = Newtonsoft.Json.ConstructorHandling.AllowNonPublicDefaultConstructor;
                    });

                // Gtin (ISBN) ürün kimlik/lookup anahtarıdır (095: Sku söküldü, FamilyCode kalktı).
                opts.Schema.For<Product>().Index(x => x.Gtin);

                // 095: ProductTag aggregate'i SÖKÜLDÜ (model + şema; eski tablo dev full-reset'le gider).

                // 097: ProductPriceChange şeması SÖKÜLDÜ (fiyat doğumda sabit — 058 geçmişi öldü).
                // Eski tablo dev full-reset'le gider (ApplyAllDatabaseChangesOnStartup tablo düşürmez).

                // 021: Category aggregate + şeması SÖKÜLDÜ (kategori ekseni → taksonomi). Eski tablo
                // dev full-reset'le gider (ApplyAllDatabaseChangesOnStartup tablo düşürmez; DB sıfır).
                // 030: Author/Publisher SÖKÜLDÜ (generik port) — yerine tip şeması + marka + kategori.
                opts.Schema.For<Catalog.Api.Domains.ProductTypes.ProductType>()
                    .UniqueIndex(Marten.Schema.UniqueIndexType.Computed, x => x.Name);
                opts.Schema.For<Catalog.Api.Domains.Brands.Brand>();
                opts.Schema.For<Catalog.Api.Domains.Categories.Category>()
                    .Index(x => x.ParentCategoryId!);

                // 091: ISBN=Gtin kimlik — seed satır-satır lookup'ı index'ten döner (19.7k × tarama değil)
                // + çift-ISBN'e DB-seviyesi guard (admin_create_product yarışı dahil). Null Gtin serbest
                // (Postgres unique NULL'ları saymaz).
                opts.Schema.For<Catalog.Api.Domains.Products.Product>()
                    .UniqueIndex(Marten.Schema.UniqueIndexType.Computed, x => x.Gtin!);
                // 030: tip/marka bağları sorgu index'leri.
                opts.Schema.For<Catalog.Api.Domains.Products.Product>()
                    .Index(x => x.ProductTypeId!)
                    .Index(x => x.BrandId!);

                // 030: ImportJobs SÖKÜLDÜ (kullanıcı kararı) — ürün-doğuş yolu sonraki dilim.

                // 031: varyant bacağı — ebeveyn-ürün lookup'ı index'ten (Sku unique DEĞİL: çok-depo/
                // çok-liste senaryosu netleşmeden kilitlenmez, K9). Grouped ürün Gtin'i NULL doğar —
                // yukarıdaki unique index çakışmaz (Postgres unique NULL saymaz).
                opts.Schema.For<Catalog.Api.Domains.ProductVariants.ProductVariant>()
                    .Index(x => x.ProductId);
            })
            .IntegrateWithWolverine()
            .ApplyAllDatabaseChangesOnStartup();

        return builder;
    }
}